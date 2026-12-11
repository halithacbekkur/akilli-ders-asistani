using AkilliAsistan.Core.Enums;

namespace AkilliAsistan.Core.Models;

/// <summary>
/// Bildirim kanalları üzerinden gönderilecek bildirim yükü.
/// </summary>
public sealed record NotificationMessage(
    string Title,
    string Body,
    NotificationType Type,
    int? ScheduleSlotId,
    DateOnly TargetDate,
    bool RequiresAttendancePrompt);
