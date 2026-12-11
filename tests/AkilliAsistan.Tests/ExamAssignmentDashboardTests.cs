using AkilliAsistan.Core.Enums;
using AkilliAsistan.Core.Exceptions;
using AkilliAsistan.Data.Context;
using AkilliAsistan.Services.DTOs;
using AkilliAsistan.Services.Implementations;

namespace AkilliAsistan.Tests;

public class ExamAssignmentDashboardTests
{
    [Fact]
    public void ConnectionStringHelper_ShouldNormalizeNeonUriAndStandardString()
    {
        string uri = "postgresql://user1:pass%40123@ep-test.eu-central-1.aws.neon.tech/neondb?sslmode=require&channel_binding=require";
        string normalized = ConnectionStringHelper.Normalize(uri);

        Assert.Contains("Host=ep-test.eu-central-1.aws.neon.tech", normalized);
        Assert.Contains("Database=neondb", normalized);
        Assert.Contains("Username=user1", normalized);
        Assert.Contains("Password=pass@123", normalized);

        string standard = "Host=localhost;Database=test;Username=postgres;Password=123";
        Assert.Equal(standard, ConnectionStringHelper.Normalize(standard));
    }

    [Fact]
    public async Task ExamAndAssignmentServices_ShouldSupportNullableCourseAndToggle()
    {
        await using var db = TestDbHelper.CreateInMemoryContext();
        var auth = new AuthService(db);
        var user = await auth.RegisterAsync(new RegisterRequest("Test Öğrenci", "ea@firat.edu.tr", "12345678"));

        var examService = new ExamService(db);
        var generalExam = await examService.CreateAsync(user.Id, new CreateExamRequest(
            CourseId: null,
            Title: "YDS Deneme",
            ExamDate: DateTime.Now.AddDays(5),
            Location: "Merkez Bina",
            Notes: "Kalem götür"));

        Assert.Null(generalExam.CourseId);
        Assert.Null(generalExam.CourseName);

        var updatedExam = await examService.UpdateAsync(user.Id, new UpdateExamRequest(
            generalExam.Id, null, "YDS Final", DateTime.Now.AddDays(6), "Salon 1", null));
        Assert.Equal("YDS Final", updatedExam.Title);

        var assignmentService = new AssignmentService(db);
        var task = await assignmentService.CreateAsync(user.Id, new CreateAssignmentRequest(
            CourseId: null,
            Title: "Rapor Taslağı",
            Description: "İlk 4 bölüm",
            DueDate: DateTime.Now.AddDays(3)));

        Assert.False(task.IsCompleted);
        var toggled = await assignmentService.ToggleCompleteAsync(user.Id, task.Id);
        Assert.True(toggled.IsCompleted);

        await examService.DeleteAsync(user.Id, generalExam.Id);
        await assignmentService.DeleteAsync(user.Id, task.Id);
        Assert.Empty(await examService.GetAllForUserAsync(user.Id));
        Assert.Empty(await assignmentService.GetAllForUserAsync(user.Id));
    }

    [Fact]
    public async Task CourseService_ShouldValidateAndUpdateAndDelete()
    {
        await using var db = TestDbHelper.CreateInMemoryContext();
        var auth = new AuthService(db);
        var user = await auth.RegisterAsync(new RegisterRequest("Öğrenci", "c@firat.edu.tr", "12345678"));
        var courseService = new CourseService(db, new AbsenceCalculator());

        await Assert.ThrowsAsync<ValidationException>(() =>
            courseService.CreateAsync(user.Id, new CreateCourseRequest("", null, null, 30, 14)));
        await Assert.ThrowsAsync<ValidationException>(() =>
            courseService.CreateAsync(user.Id, new CreateCourseRequest("NTP", null, null, 120, 14)));

        var created = await courseService.CreateAsync(user.Id, new CreateCourseRequest("NTP", "YMH219", "Dr. A", 30, 14));
        var updated = await courseService.UpdateAsync(user.Id, new UpdateCourseRequest(created.Id, "NTP II", "YMH220", "Dr. B", 25, 16));

        Assert.Equal("NTP II", updated.Name);
        Assert.Equal(4, updated.Stats.MaxAllowedAbsences);

        await courseService.DeleteAsync(user.Id, created.Id);
        Assert.Empty(await courseService.GetAllForUserAsync(user.Id));
    }

    [Fact]
    public async Task DashboardService_ShouldAggregateAllModulesConsistently()
    {
        await using var db = TestDbHelper.CreateInMemoryContext();
        var auth = new AuthService(db);
        var user = await auth.RegisterAsync(new RegisterRequest("Halit", "dash@firat.edu.tr", "12345678", 60));

        var calc = new AbsenceCalculator();
        var courseService = new CourseService(db, calc);
        var scheduleService = new ScheduleService(db);
        var attendanceService = new AttendanceService(db);
        var examService = new ExamService(db);
        var assignmentService = new AssignmentService(db);
        var dashboardService = new DashboardService(scheduleService, courseService, attendanceService, examService, assignmentService);

        var course = await courseService.CreateAsync(user.Id, new CreateCourseRequest("İşletim Sistemleri", "YMH301", "Dr. X", 30, 10));
        await scheduleService.CreateAsync(user.Id, new CreateScheduleSlotRequest(
            course.Id, IsoDayOfWeek.Friday, new TimeOnly(9, 0), new TimeOnly(11, 0), "A-306", 30));

        // 3 devamsızlık -> MaxAllowed = 3, Remaining = 0 -> Critical (riskli ders)
        for (int i = 1; i <= 3; i++)
        {
            await attendanceService.RecordOrUpdateAsync(user.Id, new RecordAttendanceRequest(
                course.Id, null, new DateOnly(2026, 11, i), AttendanceStatus.Absent, null));
        }

        var friday = new DateTime(2026, 12, 11, 14, 0, 0);
        await examService.CreateAsync(user.Id, new CreateExamRequest(course.Id, "Final", friday.AddDays(5), "Amfi-1", null));
        await assignmentService.CreateAsync(user.Id, new CreateAssignmentRequest(course.Id, "Ödev 1", null, friday.AddDays(2)));

        var summary = await dashboardService.GetSummaryAsync(user.Id, friday);

        Assert.Single(summary.TodaySlots);
        Assert.Single(summary.RiskyCourses);
        Assert.Equal(AbsenceRiskLevel.Critical, summary.RiskyCourses[0].Stats.RiskLevel);
        Assert.Single(summary.PendingAttendances);
        Assert.Single(summary.UpcomingExams);
        Assert.Single(summary.PendingAssignments);
    }
}
