using AkilliAsistan.Core.Enums;
using AkilliAsistan.Core.Interfaces;
using AkilliAsistan.Core.Models;
using AkilliAsistan.Data.Context;
using AkilliAsistan.Services.DTOs;
using AkilliAsistan.Services.Implementations;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace AkilliAsistan.Tests;

/// <summary>
/// Gerçek Neon PostgreSQL veritabanı üzerinde 7 tablo, kısıtlamalar ve CASCADE/SET NULL kurallarını doğrulayan canlı uçtan uca test.
/// </summary>
public class NeonLiveIntegrationTests
{
    private sealed class MemoryChannel : INotificationChannel
    {
        public string ChannelName => "IntegrationMemory";
        public List<NotificationMessage> Messages { get; } = new();

        public Task SendAsync(NotificationMessage message, CancellationToken cancellationToken = default)
        {
            Messages.Add(message);
            return Task.CompletedTask;
        }
    }

    [Fact]
    [Trait("Category", "Integration")]
    public async Task EndToEnd_CrudAndConstraints_ShouldWorkOnLiveNeonPostgres()
    {
        var config = new ConfigurationBuilder()
            .AddUserSecrets<NeonLiveIntegrationTests>(optional: true)
            .AddEnvironmentVariables()
            .Build();

        var rawConnection = config.GetConnectionString("DefaultConnection") ?? config["DATABASE_URL"];
        if (string.IsNullOrWhiteSpace(rawConnection))
        {
            // Bağlantı dizesi olmayan ortamlarda (CI vb.) sessizce geç
            return;
        }

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(ConnectionStringHelper.Normalize(rawConnection))
            .Options;

        await using var db = new AppDbContext(options);
        Assert.True(await db.Database.CanConnectAsync());

        string uniqueEmail = $"smoketest-{Guid.NewGuid():N}@firat.edu.tr";
        int? createdUserId = null;

        try
        {
            var auth = new AuthService(db);
            var user = await auth.RegisterAsync(new RegisterRequest("Smoke Test", uniqueEmail, "Test1234!", 45));
            createdUserId = user.Id;

            var loggedIn = await auth.LoginAsync(new LoginRequest(uniqueEmail, "Test1234!"));
            Assert.Equal(user.Id, loggedIn.Id);

            var calc = new AbsenceCalculator();
            var courseService = new CourseService(db, calc);
            var scheduleService = new ScheduleService(db);
            var attendanceService = new AttendanceService(db);
            var examService = new ExamService(db);
            var assignmentService = new AssignmentService(db);
            var dashboardService = new DashboardService(scheduleService, courseService, attendanceService, examService, assignmentService);

            var course = await courseService.CreateAsync(user.Id, new CreateCourseRequest("NTP Test", "YMH219", "Dr. Test", 30, 14));
            var slot = await scheduleService.CreateAsync(user.Id, new CreateScheduleSlotRequest(
                course.Id, IsoDayOfWeek.Friday, new TimeOnly(10, 0), new TimeOnly(12, 0), "A-306", 60));

            var testDate = new DateOnly(2026, 12, 11);
            var rec = await attendanceService.RecordOrUpdateAsync(user.Id, new RecordAttendanceRequest(
                course.Id, slot.Id, testDate, AttendanceStatus.Absent, "Neon test"));
            Assert.Equal(AttendanceStatus.Absent, rec.Status);

            var exam = await examService.CreateAsync(user.Id, new CreateExamRequest(
                course.Id, "NTP Final", new DateTime(2026, 12, 18, 10, 0, 0, DateTimeKind.Local), "Amfi-1", null));
            var assignment = await assignmentService.CreateAsync(user.Id, new CreateAssignmentRequest(
                null, "Genel Görev", "Dersten bağımsız", new DateTime(2026, 12, 15, 23, 59, 0, DateTimeKind.Local)));

            var channel = new MemoryChannel();
            var coordinator = new NotificationCoordinator(db, new[] { channel });
            int sent = await coordinator.CheckAndDispatchAsync(user.Id, new DateTime(2026, 12, 11, 9, 20, 0));
            Assert.Equal(1, sent);

            var summary = await dashboardService.GetSummaryAsync(user.Id, new DateTime(2026, 12, 11, 14, 0, 0));
            Assert.Single(summary.TodaySlots);
            Assert.Single(summary.UpcomingExams);
            Assert.Single(summary.PendingAssignments);

            // ON DELETE SET NULL doğrulaması: slot silinince geçmiş yoklama kaybolmamalı, schedule_slot_id NULL olmalı
            await scheduleService.DeleteAsync(user.Id, slot.Id);
            var preserved = await db.AttendanceRecords.AsNoTracking().FirstOrDefaultAsync(a => a.Id == rec.Id);
            Assert.NotNull(preserved);
            Assert.Null(preserved!.ScheduleSlotId);
            Assert.Equal(course.Id, preserved.CourseId);
        }
        finally
        {
            if (createdUserId.HasValue)
            {
                // ON DELETE CASCADE ile test kullanıcısının tüm kayıtlarını Neon'dan tertemiz sil
                var userEntity = await db.Users.FirstOrDefaultAsync(u => u.Id == createdUserId.Value);
                if (userEntity is not null)
                {
                    db.Users.Remove(userEntity);
                    await db.SaveChangesAsync();
                }
            }
        }
    }
}
