using AkilliAsistan.Services.Implementations;

namespace AkilliAsistan.Tests;

public class LessonStatusHelperTests
{
    [Theory]
    [InlineData(12, 0, true, DailyLessonStatus.Completed)]
    [InlineData(12, 0, false, DailyLessonStatus.PendingAttendance)]
    [InlineData(10, 30, false, DailyLessonStatus.InProgress)]
    [InlineData(9, 20, false, DailyLessonStatus.UpcomingSoon)]
    [InlineData(8, 0, false, DailyLessonStatus.Planned)]
    public void Evaluate_ShouldReturnExpectedLessonStatus(
        int hour,
        int minute,
        bool hasAttendance,
        DailyLessonStatus expected)
    {
        var start = new TimeOnly(10, 0);
        var end = new TimeOnly(12, 0);
        var now = new TimeOnly(hour, minute);

        var actual = LessonStatusHelper.Evaluate(start, end, now, reminderMinutes: 60, hasAttendanceRecord: hasAttendance);

        Assert.Equal(expected, actual);
    }
}
