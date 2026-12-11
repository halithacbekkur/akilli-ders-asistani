namespace AkilliAsistan.Services.Implementations;

public enum DailyLessonStatus
{
    Completed,
    PendingAttendance,
    InProgress,
    UpcomingSoon,
    Planned
}

/// <summary>
/// Bir ders oturumunun güncel saat ve yoklama kaydına göre durumunu hesaplayan saf fonksiyon.
/// </summary>
public static class LessonStatusHelper
{
    public static DailyLessonStatus Evaluate(
        TimeOnly startTime,
        TimeOnly endTime,
        TimeOnly currentTime,
        int reminderMinutes,
        bool hasAttendanceRecord)
    {
        if (currentTime >= endTime)
        {
            return hasAttendanceRecord ? DailyLessonStatus.Completed : DailyLessonStatus.PendingAttendance;
        }

        if (currentTime >= startTime)
        {
            return DailyLessonStatus.InProgress;
        }

        double minutesUntilStart = (startTime - currentTime).TotalMinutes;
        if (reminderMinutes > 0 && minutesUntilStart <= reminderMinutes)
        {
            return DailyLessonStatus.UpcomingSoon;
        }

        return DailyLessonStatus.Planned;
    }

    public static string ToTurkishLabel(DailyLessonStatus status) => status switch
    {
        DailyLessonStatus.Completed => "Tamamlandı",
        DailyLessonStatus.PendingAttendance => "Yoklama Bekliyor",
        DailyLessonStatus.InProgress => "Devam Ediyor",
        DailyLessonStatus.UpcomingSoon => "Yaklaşıyor",
        DailyLessonStatus.Planned => "Planlandı",
        _ => "-"
    };
}
