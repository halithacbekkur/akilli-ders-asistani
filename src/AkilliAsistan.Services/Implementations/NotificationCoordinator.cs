using AkilliAsistan.Core.Entities;
using AkilliAsistan.Core.Enums;
using AkilliAsistan.Core.Interfaces;
using AkilliAsistan.Core.Models;
using AkilliAsistan.Data.Context;
using AkilliAsistan.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace AkilliAsistan.Services.Implementations;

/// <summary>
/// Ders öncesi hatırlatma ve ders sonrası yoklama bildirimlerini kontrol eder,
/// tüm kayıtlı INotificationChannel kanallarına polimorfik olarak dağıtır.
/// </summary>
public sealed class NotificationCoordinator : INotificationCoordinator
{
    private readonly AppDbContext _db;
    private readonly IReadOnlyList<INotificationChannel> _channels;

    public NotificationCoordinator(AppDbContext db, IEnumerable<INotificationChannel> channels)
    {
        _db = db;
        _channels = channels.ToList();
    }

    public async Task<int> CheckAndDispatchAsync(
        int userId,
        DateTime localNow,
        CancellationToken cancellationToken = default)
    {
        if (_channels.Count == 0)
        {
            return 0;
        }

        var today = DateOnly.FromDateTime(localNow);
        var nowTime = TimeOnly.FromDateTime(localNow);
        var isoDay = DayOfWeekMapper.ToIsoDayOfWeek(localNow.DayOfWeek);

        var slots = await _db.ScheduleSlots
            .AsNoTracking()
            .Include(s => s.Course)
                .ThenInclude(c => c.User)
            .Where(s => s.Course.UserId == userId && s.DayOfWeek == isoDay)
            .ToListAsync(cancellationToken);

        int dispatchedCount = 0;

        if (slots.Count > 0)
        {
            var sentToday = await _db.NotificationLogs
                .AsNoTracking()
                .Where(l => l.UserId == userId && l.TargetDate == today && l.ScheduleSlotId != null)
                .Select(l => new { SlotId = l.ScheduleSlotId!.Value, l.NotificationType })
                .ToListAsync(cancellationToken);

            var sentSet = sentToday
                .Select(x => (x.SlotId, x.NotificationType))
                .ToHashSet();

            var attendedToday = await _db.AttendanceRecords
                .AsNoTracking()
                .Where(a => a.UserId == userId && a.SessionDate == today && a.ScheduleSlotId != null)
                .Select(a => a.ScheduleSlotId!.Value)
                .ToListAsync(cancellationToken);

            var attendedSet = attendedToday.ToHashSet();

            foreach (var slot in slots)
            {
                int reminderMinutes = slot.ReminderMinutesBefore ?? slot.Course.User.DefaultReminderMinutes;
                if (reminderMinutes > 0 && !sentSet.Contains((slot.Id, NotificationType.PreClass)))
                {
                    if (IsWithinPreClassWindow(localNow, today, slot.StartTime, reminderMinutes))
                    {
                        string locationText = string.IsNullOrWhiteSpace(slot.Classroom)
                            ? "dersliğinde"
                            : $"{slot.Classroom} sınıfında";
                        string timeText = FormatRemainingText(slot.StartTime, nowTime);

                        var msg = new NotificationMessage(
                            Title: $"Yaklaşan Ders: {slot.Course.Name}",
                            Body: $"{timeText} {slot.Course.Name} dersin var ({locationText}, {slot.StartTime:HH\\:mm}).",
                            Type: NotificationType.PreClass,
                            ScheduleSlotId: slot.Id,
                            TargetDate: today,
                            RequiresAttendancePrompt: false);

                        await DispatchAndLogAsync(userId, msg, cancellationToken);
                        sentSet.Add((slot.Id, NotificationType.PreClass));
                        dispatchedCount++;
                    }
                }

                if (nowTime >= slot.EndTime &&
                    !attendedSet.Contains(slot.Id) &&
                    !sentSet.Contains((slot.Id, NotificationType.PostClass)))
                {
                    var msg = new NotificationMessage(
                        Title: "Yoklama Hatırlatması",
                        Body: $"{slot.Course.Name} dersine gittin mi?",
                        Type: NotificationType.PostClass,
                        ScheduleSlotId: slot.Id,
                        TargetDate: today,
                        RequiresAttendancePrompt: true);

                    await DispatchAndLogAsync(userId, msg, cancellationToken);
                    sentSet.Add((slot.Id, NotificationType.PostClass));
                    dispatchedCount++;
                }
            }
        }

        // Yaklaşan sınav hatırlatmaları (önümüzdeki 24 saat içindeki sınavlar, gün bazında tekil)
        var utcStart = DayOfWeekMapper.EnsureUtc(localNow);
        var utcEnd = DayOfWeekMapper.EnsureUtc(localNow.AddHours(24));

        var upcomingExams = await _db.Exams
            .AsNoTracking()
            .Include(e => e.Course)
            .Where(e => e.UserId == userId && e.ExamDate >= utcStart && e.ExamDate <= utcEnd)
            .OrderBy(e => e.ExamDate)
            .ToListAsync(cancellationToken);

        if (upcomingExams.Count > 0)
        {
            var sentExamDates = await _db.NotificationLogs
                .AsNoTracking()
                .Where(l => l.UserId == userId && l.NotificationType == NotificationType.Exam && l.ScheduleSlotId == null)
                .Select(l => l.TargetDate)
                .ToListAsync(cancellationToken);

            var sentExamDateSet = sentExamDates.ToHashSet();

            foreach (var exam in upcomingExams)
            {
                var examLocal = exam.ExamDate.Kind == DateTimeKind.Utc ? exam.ExamDate.ToLocalTime() : exam.ExamDate;
                var examDay = DateOnly.FromDateTime(examLocal);
                if (sentExamDateSet.Contains(examDay))
                {
                    continue;
                }

                string coursePrefix = exam.Course is null ? string.Empty : $"{exam.Course.Name} — ";
                string place = string.IsNullOrWhiteSpace(exam.Location) ? string.Empty : $", {exam.Location}";
                var msg = new NotificationMessage(
                    Title: $"Yaklaşan Sınav: {exam.Title}",
                    Body: $"{coursePrefix}{exam.Title} sınavın {examLocal:dd.MM.yyyy HH:mm}{place} tarihinde.",
                    Type: NotificationType.Exam,
                    ScheduleSlotId: null,
                    TargetDate: examDay,
                    RequiresAttendancePrompt: false);

                await DispatchAndLogAsync(userId, msg, cancellationToken);
                sentExamDateSet.Add(examDay);
                dispatchedCount++;
            }
        }

        return dispatchedCount;
    }

    private async Task DispatchAndLogAsync(
        int userId,
        NotificationMessage message,
        CancellationToken cancellationToken)
    {
        foreach (var channel in _channels)
        {
            await channel.SendAsync(message, cancellationToken);
        }

        _db.NotificationLogs.Add(new NotificationLog
        {
            UserId = userId,
            ScheduleSlotId = message.ScheduleSlotId,
            NotificationType = message.Type,
            TargetDate = message.TargetDate,
            SentAt = DateTime.UtcNow
        });

        await _db.SaveChangesAsync(cancellationToken);
    }

    private static bool IsWithinPreClassWindow(DateTime localNow, DateOnly today, TimeOnly startTime, int reminderMinutes)
    {
        var startDt = today.ToDateTime(startTime);
        var reminderDt = startDt.AddMinutes(-reminderMinutes);
        return localNow >= reminderDt && localNow < startDt;
    }

    private static string FormatRemainingText(TimeOnly startTime, TimeOnly nowTime)
    {
        int minutes = Math.Max(1, (int)Math.Ceiling((startTime - nowTime).TotalMinutes));
        if (minutes >= 60 && minutes % 60 == 0)
        {
            return $"{minutes / 60} saat sonra";
        }

        return $"{minutes} dakika sonra";
    }
}
