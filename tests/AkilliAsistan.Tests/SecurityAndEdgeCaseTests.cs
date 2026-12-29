using AkilliAsistan.Core.Enums;
using AkilliAsistan.Core.Exceptions;
using AkilliAsistan.Core.Interfaces;
using AkilliAsistan.Core.Models;
using AkilliAsistan.Services.DTOs;
using AkilliAsistan.Services.Implementations;

namespace AkilliAsistan.Tests;

public sealed class SecurityAndEdgeCaseTests
{
    private sealed class CapturingChannel : INotificationChannel
    {
        public string ChannelName => "TestChannel";
        public List<NotificationMessage> Sent { get; } = new();

        public Task SendAsync(NotificationMessage message, CancellationToken cancellationToken = default)
        {
            Sent.Add(message);
            return Task.CompletedTask;
        }
    }

    [Fact]
    public async Task MultiUserIsolation_UserBCannotReadUpdateOrDeleteUserAData()
    {
        using var db = TestDbHelper.CreateInMemoryContext();
        var auth = new AuthService(db);
        var courses = new CourseService(db, new AbsenceCalculator());
        var schedule = new ScheduleService(db);
        var attendance = new AttendanceService(db);
        var exams = new ExamService(db);
        var assignments = new AssignmentService(db);

        var userA = await auth.RegisterAsync(new RegisterRequest("Öğrenci A", "a@firat.edu.tr", "Sifre12345!"));
        var userB = await auth.RegisterAsync(new RegisterRequest("Öğrenci B", "b@firat.edu.tr", "Sifre12345!"));

        var courseA = await courses.CreateAsync(userA.Id, new CreateCourseRequest("NTP", "YMH219", "Hoca", 30, 14));
        var slotA = await schedule.CreateAsync(userA.Id, new CreateScheduleSlotRequest(
            courseA.Id, IsoDayOfWeek.Monday, new TimeOnly(10, 0), new TimeOnly(12, 0), "A-306", 30));
        var attA = await attendance.RecordOrUpdateAsync(userA.Id, new RecordAttendanceRequest(
            courseA.Id, slotA.Id, new DateOnly(2026, 12, 21), AttendanceStatus.Absent, "Not"));
        var examA = await exams.CreateAsync(userA.Id, new CreateExamRequest(
            courseA.Id, "Final", new DateTime(2026, 12, 30, 10, 0, 0), "Amfi", null));
        var assignA = await assignments.CreateAsync(userA.Id, new CreateAssignmentRequest(
            courseA.Id, "Ödev 1", "Açıklama", new DateTime(2026, 12, 29, 23, 59, 0)));

        // User B list queries return empty
        Assert.Empty(await courses.GetAllForUserAsync(userB.Id));
        Assert.Empty(await schedule.GetWeeklyScheduleAsync(userB.Id));
        Assert.Empty(await attendance.GetHistoryAsync(userB.Id));
        Assert.Empty(await exams.GetAllForUserAsync(userB.Id));
        Assert.Empty(await assignments.GetAllForUserAsync(userB.Id));

        // User B cannot read/update/delete User A's records
        await Assert.ThrowsAsync<NotFoundException>(() => courses.GetByIdAsync(userB.Id, courseA.Id));
        await Assert.ThrowsAsync<NotFoundException>(() => courses.DeleteAsync(userB.Id, courseA.Id));
        await Assert.ThrowsAsync<NotFoundException>(() => schedule.DeleteAsync(userB.Id, slotA.Id));
        await Assert.ThrowsAsync<NotFoundException>(() => attendance.DeleteAsync(userB.Id, attA.Id));
        await Assert.ThrowsAsync<NotFoundException>(() => exams.DeleteAsync(userB.Id, examA.Id));
        await Assert.ThrowsAsync<NotFoundException>(() => assignments.ToggleCompleteAsync(userB.Id, assignA.Id));
        await Assert.ThrowsAsync<NotFoundException>(() => assignments.DeleteAsync(userB.Id, assignA.Id));
    }

    [Fact]
    public async Task MaxLengthAndRangeValidations_ThrowValidationExceptionBeforeDbSave()
    {
        using var db = TestDbHelper.CreateInMemoryContext();
        var auth = new AuthService(db);
        var courses = new CourseService(db, new AbsenceCalculator());
        var schedule = new ScheduleService(db);
        var attendance = new AttendanceService(db);
        var exams = new ExamService(db);
        var assignments = new AssignmentService(db);

        var user = await auth.RegisterAsync(new RegisterRequest("Test", "val@firat.edu.tr", "Sifre12345!"));
        var course = await courses.CreateAsync(user.Id, new CreateCourseRequest("Ders", "D1", null, 30, 14));

        await Assert.ThrowsAsync<ValidationException>(() => auth.UpdateDefaultReminderAsync(user.Id, 241));
        await Assert.ThrowsAsync<ValidationException>(() => auth.UpdateFullNameAsync(user.Id, new string('A', 101)));
        await Assert.ThrowsAsync<ValidationException>(() => courses.CreateAsync(user.Id, new CreateCourseRequest(new string('X', 121), null, null, 30, 14)));
        await Assert.ThrowsAsync<ValidationException>(() => courses.CreateAsync(user.Id, new CreateCourseRequest("Geçerli", new string('C', 31), null, 30, 14)));
        await Assert.ThrowsAsync<ValidationException>(() => courses.CreateAsync(user.Id, new CreateCourseRequest("Geçerli", null, null, 30, 301)));
        await Assert.ThrowsAsync<ValidationException>(() => schedule.CreateAsync(user.Id, new CreateScheduleSlotRequest(
            course.Id, IsoDayOfWeek.Monday, new TimeOnly(9, 0), new TimeOnly(10, 0), new string('R', 81), 30)));
        await Assert.ThrowsAsync<ValidationException>(() => schedule.CreateAsync(user.Id, new CreateScheduleSlotRequest(
            course.Id, IsoDayOfWeek.Monday, new TimeOnly(9, 0), new TimeOnly(10, 0), "A-101", 245)));
        await Assert.ThrowsAsync<ValidationException>(() => attendance.RecordOrUpdateAsync(user.Id, new RecordAttendanceRequest(
            course.Id, null, new DateOnly(2026, 12, 20), AttendanceStatus.Absent, new string('N', 251))));
        await Assert.ThrowsAsync<ValidationException>(() => exams.CreateAsync(user.Id, new CreateExamRequest(
            course.Id, new string('E', 151), DateTime.Now.AddDays(1), null, null)));
        await Assert.ThrowsAsync<ValidationException>(() => assignments.CreateAsync(user.Id, new CreateAssignmentRequest(
            course.Id, "Ödev", new string('D', 501), DateTime.Now.AddDays(1))));
    }

    [Fact]
    public async Task NotificationCoordinator_UpcomingExamWithin24Hours_DispatchesOnceAndDeduplicates()
    {
        using var db = TestDbHelper.CreateInMemoryContext();
        var auth = new AuthService(db);
        var exams = new ExamService(db);
        var channel = new CapturingChannel();
        var coordinator = new NotificationCoordinator(db, new[] { channel });

        var user = await auth.RegisterAsync(new RegisterRequest("Sınav Test", "exam@firat.edu.tr", "Sifre12345!"));
        var now = new DateTime(2026, 12, 28, 14, 0, 0, DateTimeKind.Local);

        // 0 ders programı slotu olsa bile önümüzdeki 24 saatteki sınav bildirilmeli
        await exams.CreateAsync(user.Id, new CreateExamRequest(
            null, "NTP Finali", now.AddHours(18), "A Blok Amfi", null));

        int firstRun = await coordinator.CheckAndDispatchAsync(user.Id, now);
        int secondRun = await coordinator.CheckAndDispatchAsync(user.Id, now.AddMinutes(5));

        Assert.Equal(1, firstRun);
        Assert.Equal(0, secondRun);
        Assert.Single(channel.Sent);
        Assert.Equal(NotificationType.Exam, channel.Sent[0].Type);
        Assert.False(channel.Sent[0].RequiresAttendancePrompt);
    }

    [Fact]
    public async Task NotificationCoordinator_ExamBeyond24Hours_DoesNotDispatch()
    {
        using var db = TestDbHelper.CreateInMemoryContext();
        var auth = new AuthService(db);
        var exams = new ExamService(db);
        var channel = new CapturingChannel();
        var coordinator = new NotificationCoordinator(db, new[] { channel });

        var user = await auth.RegisterAsync(new RegisterRequest("Sınav Uzak", "examfar@firat.edu.tr", "Sifre12345!"));
        var now = new DateTime(2026, 12, 28, 14, 0, 0, DateTimeKind.Local);

        await exams.CreateAsync(user.Id, new CreateExamRequest(
            null, "Uzak Sınav", now.AddDays(3), "B-101", null));

        int sent = await coordinator.CheckAndDispatchAsync(user.Id, now);

        Assert.Equal(0, sent);
        Assert.Empty(channel.Sent);
    }

    [Fact]
    public async Task NotificationCoordinator_MidnightBoundary_DoesNotFalselyTriggerLateSameDay()
    {
        using var db = TestDbHelper.CreateInMemoryContext();
        var auth = new AuthService(db);
        var courses = new CourseService(db, new AbsenceCalculator());
        var schedule = new ScheduleService(db);
        var attendance = new AttendanceService(db);
        var channel = new CapturingChannel();
        var coordinator = new NotificationCoordinator(db, new[] { channel });

        var user = await auth.RegisterAsync(new RegisterRequest("Gece Test", "midnight@firat.edu.tr", "Sifre12345!"));
        var course = await courses.CreateAsync(user.Id, new CreateCourseRequest("Gece Dersi", "G101", null, 30, 14));
        var slot = await schedule.CreateAsync(user.Id, new CreateScheduleSlotRequest(
            course.Id, IsoDayOfWeek.Monday, new TimeOnly(0, 30), new TimeOnly(1, 30), "Online", 60));

        // 2026-12-28 Pazartesi: yoklaması zaten girilmiş 00:30 dersi için aynı akşam 23:35'te PreClass tetiklenmemeli!
        var monday = new DateOnly(2026, 12, 28);
        await attendance.RecordOrUpdateAsync(user.Id, new RecordAttendanceRequest(
            course.Id, slot.Id, monday, AttendanceStatus.Attended, null));

        int dispatched = await coordinator.CheckAndDispatchAsync(user.Id, new DateTime(2026, 12, 28, 23, 35, 0, DateTimeKind.Local));

        Assert.Equal(0, dispatched);
        Assert.Empty(channel.Sent);
    }

    [Theory]
    [InlineData(94, "1 saat 34 dakika")]
    [InlineData(60, "1 saat")]
    [InlineData(45, "45 dakika")]
    [InlineData(0, "1 dakika")]
    public void LessonStatusHelper_FormatCountdownTurkish_ReturnsHumanFriendlyText(int minutes, string expected)
    {
        Assert.Equal(expected, LessonStatusHelper.FormatCountdownTurkish(minutes));
    }

    [Fact]
    public void LessonStatusHelper_FormatDeadlineBadge_DistinguishesOverdueTodayAndUpcoming()
    {
        var today = new DateTime(2026, 12, 29, 9, 0, 0);

        var overdue = LessonStatusHelper.FormatDeadlineBadge(new DateTime(2026, 12, 22, 18, 0, 0), today);
        Assert.True(overdue.IsOverdue);
        Assert.Equal("7 gün gecikti", overdue.BadgeText);
        Assert.Equal(-7, overdue.DaysDiff);

        var sameDay = LessonStatusHelper.FormatDeadlineBadge(new DateTime(2026, 12, 29, 23, 59, 0), today);
        Assert.False(sameDay.IsOverdue);
        Assert.Equal("Bugün", sameDay.BadgeText);

        var upcoming = LessonStatusHelper.FormatDeadlineBadge(new DateTime(2027, 1, 3, 12, 0, 0), today);
        Assert.False(upcoming.IsOverdue);
        Assert.Equal("5 gün kaldı", upcoming.BadgeText);
    }

    [Theory]
    [InlineData(74.6, "%74.6")]
    [InlineData(74.64, "%74.6")]
    [InlineData(100.0, "%100")]
    [InlineData(0.0, "%0")]
    public void LessonStatusHelper_FormatAttendanceRatePercent_UsesConsistentDotDecimalFormat(double rate, string expected)
    {
        Assert.Equal(expected, LessonStatusHelper.FormatAttendanceRatePercent(rate));
    }
}
