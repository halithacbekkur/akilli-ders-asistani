using AkilliAsistan.Core.Enums;
using AkilliAsistan.Core.Exceptions;
using AkilliAsistan.Services.DTOs;
using AkilliAsistan.Services.Implementations;
using Microsoft.EntityFrameworkCore;

namespace AkilliAsistan.Tests;

public class ScheduleAndAttendanceTests
{
    [Fact]
    public async Task ScheduleCreate_WhenOverlapping_ShouldThrowValidationException()
    {
        await using var db = TestDbHelper.CreateInMemoryContext();
        var auth = new AuthService(db);
        var user = await auth.RegisterAsync(new RegisterRequest("Öğrenci", "o@firat.edu.tr", "12345678", 60));

        var courseService = new CourseService(db, new AbsenceCalculator());
        var course = await courseService.CreateAsync(user.Id, new CreateCourseRequest("NTP", "YMH219", "Dr. A"));

        var scheduleService = new ScheduleService(db);
        var slot1 = await scheduleService.CreateAsync(user.Id, new CreateScheduleSlotRequest(
            course.Id, IsoDayOfWeek.Monday, new TimeOnly(10, 0), new TimeOnly(12, 0), "A-306", null));

        Assert.Equal(60, slot1.EffectiveReminderMinutes);

        await Assert.ThrowsAsync<ValidationException>(() =>
            scheduleService.CreateAsync(user.Id, new CreateScheduleSlotRequest(
                course.Id, IsoDayOfWeek.Monday, new TimeOnly(11, 0), new TimeOnly(13, 0), "B-101", 30)));
    }

    [Fact]
    public async Task AttendanceRecordOrUpdate_ShouldUpsertAndClearPending()
    {
        await using var db = TestDbHelper.CreateInMemoryContext();
        var auth = new AuthService(db);
        var user = await auth.RegisterAsync(new RegisterRequest("Öğrenci", "o2@firat.edu.tr", "12345678"));

        var courseService = new CourseService(db, new AbsenceCalculator());
        var course = await courseService.CreateAsync(user.Id, new CreateCourseRequest("Veri Tabanı", "YMH201", null));

        var scheduleService = new ScheduleService(db);
        var slot = await scheduleService.CreateAsync(user.Id, new CreateScheduleSlotRequest(
            course.Id, IsoDayOfWeek.Friday, new TimeOnly(9, 0), new TimeOnly(11, 0), "Lab-1", 30));

        var attendanceService = new AttendanceService(db);
        var fridayAfternoon = new DateTime(2026, 12, 11, 14, 0, 0); // 11.12.2026 Cuma
        var fridayDate = DateOnly.FromDateTime(fridayAfternoon);

        var pendingBefore = await attendanceService.GetPendingAttendancesAsync(user.Id, fridayAfternoon, 1);
        Assert.Single(pendingBefore);
        Assert.Equal(slot.Id, pendingBefore[0].ScheduleSlotId);

        await attendanceService.RecordOrUpdateAsync(user.Id, new RecordAttendanceRequest(
            course.Id, slot.Id, fridayDate, AttendanceStatus.Absent, "İlk kayıt"));

        await attendanceService.RecordOrUpdateAsync(user.Id, new RecordAttendanceRequest(
            course.Id, slot.Id, fridayDate, AttendanceStatus.Attended, "Düzeltildi"));

        Assert.Equal(1, await db.AttendanceRecords.CountAsync());
        var saved = await db.AttendanceRecords.SingleAsync();
        Assert.Equal(AttendanceStatus.Attended, saved.Status);

        var pendingAfter = await attendanceService.GetPendingAttendancesAsync(user.Id, fridayAfternoon, 1);
        Assert.Empty(pendingAfter);
    }

    [Fact]
    public async Task CourseService_ShouldIsolateUsers()
    {
        await using var db = TestDbHelper.CreateInMemoryContext();
        var auth = new AuthService(db);
        var user1 = await auth.RegisterAsync(new RegisterRequest("Birinci", "u1@firat.edu.tr", "12345678"));
        var user2 = await auth.RegisterAsync(new RegisterRequest("İkinci", "u2@firat.edu.tr", "12345678"));

        var courseService = new CourseService(db, new AbsenceCalculator());
        var course1 = await courseService.CreateAsync(user1.Id, new CreateCourseRequest("Algoritmalar", null, null));

        await Assert.ThrowsAsync<NotFoundException>(() => courseService.GetByIdAsync(user2.Id, course1.Id));
    }
}
