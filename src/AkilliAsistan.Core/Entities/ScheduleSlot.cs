using AkilliAsistan.Core.Enums;

namespace AkilliAsistan.Core.Entities;

/// <summary>
/// Haftalık ders programındaki tek bir ders oturumu.
/// </summary>
public class ScheduleSlot : BaseEntity
{
    public int CourseId { get; set; }
    public IsoDayOfWeek DayOfWeek { get; set; }
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
    public string? Classroom { get; set; }
    public int? ReminderMinutesBefore { get; set; }

    public Course Course { get; set; } = null!;
    public ICollection<AttendanceRecord> AttendanceRecords { get; set; } = new List<AttendanceRecord>();
    public ICollection<NotificationLog> NotificationLogs { get; set; } = new List<NotificationLog>();
}
