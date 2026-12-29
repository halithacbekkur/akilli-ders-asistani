using System.Globalization;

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

    public static string FormatCountdownTurkish(int totalMinutes)
    {
        int safe = Math.Max(1, totalMinutes);
        int hours = safe / 60;
        int minutes = safe % 60;
        if (hours == 0)
        {
            return $"{minutes} dakika";
        }

        if (minutes == 0)
        {
            return $"{hours} saat";
        }

        return $"{hours} saat {minutes} dakika";
    }

    public static (string BadgeText, bool IsOverdue, int DaysDiff) FormatDeadlineBadge(DateTime dueDate, DateTime referenceNow)
    {
        int daysDiff = (dueDate.Date - referenceNow.Date).Days;
        if (daysDiff < 0)
        {
            return ($"{-daysDiff} gün gecikti", true, daysDiff);
        }

        if (daysDiff == 0)
        {
            return ("Bugün", false, 0);
        }

        return ($"{daysDiff} gün kaldı", false, daysDiff);
    }

    public static string FormatAttendanceRatePercent(double ratePercent)
    {
        double clamped = Math.Round(Math.Clamp(ratePercent, 0.0, 100.0), 1);
        return string.Create(CultureInfo.InvariantCulture, $"%{clamped:0.#}");
    }
}
