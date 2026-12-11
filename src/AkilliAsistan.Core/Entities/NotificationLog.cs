using AkilliAsistan.Core.Enums;
using AkilliAsistan.Core.Interfaces;

namespace AkilliAsistan.Core.Entities;

/// <summary>
/// Aynı gün ve oturum için yinelenen bildirim gönderimini önleyen bildirim kaydı.
/// </summary>
public class NotificationLog : IEntity
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public int? ScheduleSlotId { get; set; }
    public NotificationType NotificationType { get; set; }
    public DateOnly TargetDate { get; set; }
    public DateTime SentAt { get; set; } = DateTime.UtcNow;

    public User User { get; set; } = null!;
    public ScheduleSlot? ScheduleSlot { get; set; }
}
