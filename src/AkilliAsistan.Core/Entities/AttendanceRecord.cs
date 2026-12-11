using AkilliAsistan.Core.Enums;

namespace AkilliAsistan.Core.Entities;

/// <summary>
/// Belirli bir ders oturumu ve tarihe ait yoklama kaydı.
/// </summary>
public class AttendanceRecord : BaseEntity
{
    public int UserId { get; set; }
    public int CourseId { get; set; }
    public int? ScheduleSlotId { get; set; }
    public DateOnly SessionDate { get; set; }
    public AttendanceStatus Status { get; set; }
    public string? Note { get; set; }

    public User User { get; set; } = null!;
    public Course Course { get; set; } = null!;
    public ScheduleSlot? ScheduleSlot { get; set; }
}
