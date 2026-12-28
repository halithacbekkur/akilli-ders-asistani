using AkilliAsistan.Core.Entities;
using AkilliAsistan.Core.Exceptions;
using AkilliAsistan.Data.Context;
using AkilliAsistan.Services.DTOs;
using AkilliAsistan.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace AkilliAsistan.Services.Implementations;

public sealed class AttendanceService : IAttendanceService
{
    private readonly AppDbContext _db;

    public AttendanceService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<AttendanceRecordDto>> GetHistoryAsync(
        int userId,
        int? courseId = null,
        CancellationToken cancellationToken = default)
    {
        var query = _db.AttendanceRecords
            .AsNoTracking()
            .Include(a => a.Course)
            .Where(a => a.UserId == userId);

        if (courseId.HasValue)
        {
            query = query.Where(a => a.CourseId == courseId.Value);
        }

        var records = await query
            .OrderByDescending(a => a.SessionDate)
            .ThenByDescending(a => a.Id)
            .ToListAsync(cancellationToken);

        return records.Select(MapDto).ToList();
    }

    public async Task<AttendanceRecordDto> RecordOrUpdateAsync(
        int userId,
        RecordAttendanceRequest request,
        CancellationToken cancellationToken = default)
    {
        var course = await _db.Courses
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == request.CourseId && c.UserId == userId, cancellationToken)
            ?? throw new NotFoundException("Seçilen ders bulunamadı.");

        if (request.ScheduleSlotId.HasValue)
        {
            bool slotBelongsToCourse = await _db.ScheduleSlots
                .AsNoTracking()
                .AnyAsync(s => s.Id == request.ScheduleSlotId.Value && s.CourseId == course.Id, cancellationToken);

            if (!slotBelongsToCourse)
            {
                throw new ValidationException("Seçilen ders oturumu bu derse ait değil.");
            }
        }

        AttendanceRecord? existing = null;
        if (request.ScheduleSlotId.HasValue)
        {
            existing = await _db.AttendanceRecords
                .Include(a => a.Course)
                .FirstOrDefaultAsync(a =>
                    a.UserId == userId &&
                    a.ScheduleSlotId == request.ScheduleSlotId.Value &&
                    a.SessionDate == request.SessionDate,
                    cancellationToken);
        }

        string? normalizedNote = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim();
        if (normalizedNote is not null && normalizedNote.Length > 250)
        {
            throw new ValidationException("Yoklama notu en fazla 250 karakter olabilir.");
        }

        if (existing is not null)
        {
            existing.Status = request.Status;
            existing.Note = normalizedNote;
            await _db.SaveChangesAsync(cancellationToken);
            return MapDto(existing);
        }

        var record = new AttendanceRecord
        {
            UserId = userId,
            CourseId = course.Id,
            ScheduleSlotId = request.ScheduleSlotId,
            SessionDate = request.SessionDate,
            Status = request.Status,
            Note = normalizedNote
        };

        _db.AttendanceRecords.Add(record);
        await _db.SaveChangesAsync(cancellationToken);

        return new AttendanceRecordDto(
            record.Id,
            record.CourseId,
            course.Name,
            record.ScheduleSlotId,
            record.SessionDate,
            record.Status,
            record.Note);
    }

    public async Task DeleteAsync(int userId, int recordId, CancellationToken cancellationToken = default)
    {
        var record = await _db.AttendanceRecords
            .FirstOrDefaultAsync(a => a.Id == recordId && a.UserId == userId, cancellationToken)
            ?? throw new NotFoundException("Silinecek yoklama kaydı bulunamadı.");

        _db.AttendanceRecords.Remove(record);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<PendingAttendanceItemDto>> GetPendingAttendancesAsync(
        int userId,
        DateTime localNow,
        int lookbackDays = 7,
        CancellationToken cancellationToken = default)
    {
        var slots = await _db.ScheduleSlots
            .AsNoTracking()
            .Include(s => s.Course)
            .Where(s => s.Course.UserId == userId)
            .ToListAsync(cancellationToken);

        if (slots.Count == 0)
        {
            return Array.Empty<PendingAttendanceItemDto>();
        }

        var today = DateOnly.FromDateTime(localNow);
        var nowTime = TimeOnly.FromDateTime(localNow);
        var startDate = today.AddDays(-Math.Max(0, lookbackDays - 1));

        var existingRecords = await _db.AttendanceRecords
            .AsNoTracking()
            .Where(a => a.UserId == userId && a.ScheduleSlotId != null && a.SessionDate >= startDate && a.SessionDate <= today)
            .Select(a => new { SlotId = a.ScheduleSlotId!.Value, a.SessionDate })
            .ToListAsync(cancellationToken);

        var recordedSet = existingRecords
            .Select(x => (x.SlotId, x.SessionDate))
            .ToHashSet();

        var pending = new List<PendingAttendanceItemDto>();

        for (var date = today; date >= startDate; date = date.AddDays(-1))
        {
            var isoDay = DayOfWeekMapper.ToIsoDayOfWeek(date.DayOfWeek);
            foreach (var slot in slots.Where(s => s.DayOfWeek == isoDay).OrderBy(s => s.StartTime))
            {
                if (date == today && nowTime < slot.EndTime)
                {
                    continue;
                }

                if (!recordedSet.Contains((slot.Id, date)))
                {
                    pending.Add(new PendingAttendanceItemDto(
                        slot.CourseId,
                        slot.Course.Name,
                        slot.Id,
                        date,
                        slot.StartTime,
                        slot.EndTime,
                        slot.Classroom));
                }
            }
        }

        return pending;
    }

    private static AttendanceRecordDto MapDto(AttendanceRecord r)
        => new(r.Id, r.CourseId, r.Course.Name, r.ScheduleSlotId, r.SessionDate, r.Status, r.Note);
}
