using AkilliAsistan.Core.Enums;
using AkilliAsistan.Core.Interfaces;
using AkilliAsistan.Core.Models;
using AkilliAsistan.Services.DTOs;
using AkilliAsistan.Services.Implementations;

namespace AkilliAsistan.Tests;

public class NotificationCoordinatorTests
{
    private sealed class FakeNotificationChannel : INotificationChannel
    {
        public string ChannelName => "Fake";
        public List<NotificationMessage> SentMessages { get; } = new();

        public Task SendAsync(NotificationMessage message, CancellationToken cancellationToken = default)
        {
            SentMessages.Add(message);
            return Task.CompletedTask;
        }
    }

    [Fact]
    public async Task CheckAndDispatch_ShouldSendPreAndPostClassOncePerDay()
    {
        await using var db = TestDbHelper.CreateInMemoryContext();
        var auth = new AuthService(db);
        var user = await auth.RegisterAsync(new RegisterRequest("Öğrenci", "n@firat.edu.tr", "12345678", 60));

        var courseService = new CourseService(db, new AbsenceCalculator());
        var course = await courseService.CreateAsync(user.Id, new CreateCourseRequest("NTP", "YMH219", null));

        var scheduleService = new ScheduleService(db);
        await scheduleService.CreateAsync(user.Id, new CreateScheduleSlotRequest(
            course.Id, IsoDayOfWeek.Friday, new TimeOnly(10, 0), new TimeOnly(12, 0), "A Blok 306", 60));

        var fakeChannel = new FakeNotificationChannel();
        var coordinator = new NotificationCoordinator(db, new[] { fakeChannel });

        // 11.12.2026 Cuma, 09:15 (ders öncesi 60 dk penceresi)
        var beforeClass = new DateTime(2026, 12, 11, 9, 15, 0);
        int firstCount = await coordinator.CheckAndDispatchAsync(user.Id, beforeClass);
        int secondCount = await coordinator.CheckAndDispatchAsync(user.Id, beforeClass.AddMinutes(5));

        Assert.Equal(1, firstCount);
        Assert.Equal(0, secondCount);
        Assert.Single(fakeChannel.SentMessages);
        Assert.Equal(NotificationType.PreClass, fakeChannel.SentMessages[0].Type);
        Assert.Contains("A Blok 306", fakeChannel.SentMessages[0].Body);

        // Aynı gün 12:05 (ders bitti, yoklama henüz girilmedi)
        var afterClass = new DateTime(2026, 12, 11, 12, 5, 0);
        int postCount = await coordinator.CheckAndDispatchAsync(user.Id, afterClass);
        int postRepeat = await coordinator.CheckAndDispatchAsync(user.Id, afterClass.AddMinutes(10));

        Assert.Equal(1, postCount);
        Assert.Equal(0, postRepeat);
        Assert.Equal(2, fakeChannel.SentMessages.Count);
        Assert.Equal(NotificationType.PostClass, fakeChannel.SentMessages[1].Type);
        Assert.True(fakeChannel.SentMessages[1].RequiresAttendancePrompt);
    }
}
