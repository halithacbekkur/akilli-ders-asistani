using AkilliAsistan.Core.Entities;
using AkilliAsistan.Core.Enums;
using AkilliAsistan.Core.Exceptions;
using AkilliAsistan.Data.Context;
using AkilliAsistan.Services.DTOs;
using AkilliAsistan.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace AkilliAsistan.Services.Implementations;

public sealed class ScheduleService : IScheduleService
{
    private readonly AppDbContext _db;

    public ScheduleService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<ScheduleSlotDto>> GetWeeklyScheduleAsync(
        int userId,
        CancellationToken cancellationToken = default)
    {
        var slots = await _db.ScheduleSlots
            .AsNoTracking()
            .Include(s => s.Course)
                .ThenInclude(c => c.User)
            .Where(s => s.Course.UserId == userId)
            .OrderBy(s => s.DayOfWeek)
            .ThenBy(s => s.StartTime)
            .ToListAsync(cancellationToken);

        return slots.Select(MapDto).ToList();
    }

    public async Task<IReadOnlyList<ScheduleSlotDto>> GetSlotsForDayAsync(
        int userId,
        IsoDayOfWeek dayOfWeek,
        CancellationToken cancellationToken = default)
    {
        var slots = await _db.ScheduleSlots
            .AsNoTracking()
            .Include(s => s.Course)
                .ThenInclude(c => c.User)
            .Where(s => s.Course.UserId == userId && s.DayOfWeek == dayOfWeek)
            .OrderBy(s => s.StartTime)
            .ToListAsync(cancellationToken);

        return slots.Select(MapDto).ToList();
    }

    public async Task<ScheduleSlotDto> CreateAsync(
        int userId,
        CreateScheduleSlotRequest request,
        CancellationToken cancellationToken = default)
    {
        ValidateSlotInput(request.StartTime, request.EndTime, request.Classroom, request.ReminderMinutesBefore);

        var course = await _db.Courses
            .Include(c => c.User)
            .FirstOrDefaultAsync(c => c.Id == request.CourseId && c.UserId == userId, cancellationToken)
            ?? throw new NotFoundException("Seçilen ders bulunamadı.");

        await EnsureNoOverlapAsync(userId, request.DayOfWeek, request.StartTime, request.EndTime, null, cancellationToken);

        var slot = new ScheduleSlot
        {
            CourseId = course.Id,
            DayOfWeek = request.DayOfWeek,
            StartTime = request.StartTime,
            EndTime = request.EndTime,
            Classroom = string.IsNullOrWhiteSpace(request.Classroom) ? null : request.Classroom.Trim(),
            ReminderMinutesBefore = request.ReminderMinutesBefore
        };

        _db.ScheduleSlots.Add(slot);
        await _db.SaveChangesAsync(cancellationToken);

        slot.Course = course;
        return MapDto(slot);
    }

    public async Task<ScheduleSlotDto> UpdateAsync(
        int userId,
        UpdateScheduleSlotRequest request,
        CancellationToken cancellationToken = default)
    {
        ValidateSlotInput(request.StartTime, request.EndTime, request.Classroom, request.ReminderMinutesBefore);

        var slot = await _db.ScheduleSlots
            .Include(s => s.Course)
                .ThenInclude(c => c.User)
            .FirstOrDefaultAsync(s => s.Id == request.Id && s.Course.UserId == userId, cancellationToken)
            ?? throw new NotFoundException("Güncellenecek ders oturumu bulunamadı.");

        if (slot.CourseId != request.CourseId)
        {
            var targetCourse = await _db.Courses
                .Include(c => c.User)
                .FirstOrDefaultAsync(c => c.Id == request.CourseId && c.UserId == userId, cancellationToken)
                ?? throw new NotFoundException("Seçilen ders bulunamadı.");

            slot.CourseId = targetCourse.Id;
            slot.Course = targetCourse;
        }

        await EnsureNoOverlapAsync(userId, request.DayOfWeek, request.StartTime, request.EndTime, slot.Id, cancellationToken);

        slot.DayOfWeek = request.DayOfWeek;
        slot.StartTime = request.StartTime;
        slot.EndTime = request.EndTime;
        slot.Classroom = string.IsNullOrWhiteSpace(request.Classroom) ? null : request.Classroom.Trim();
        slot.ReminderMinutesBefore = request.ReminderMinutesBefore;

        await _db.SaveChangesAsync(cancellationToken);
        return MapDto(slot);
    }

    public async Task DeleteAsync(int userId, int slotId, CancellationToken cancellationToken = default)
    {
        var slot = await _db.ScheduleSlots
            .Include(s => s.Course)
            .FirstOrDefaultAsync(s => s.Id == slotId && s.Course.UserId == userId, cancellationToken)
            ?? throw new NotFoundException("Silinecek ders oturumu bulunamadı.");

        _db.ScheduleSlots.Remove(slot);
        await _db.SaveChangesAsync(cancellationToken);
    }

    private async Task EnsureNoOverlapAsync(
        int userId,
        IsoDayOfWeek dayOfWeek,
        TimeOnly startTime,
        TimeOnly endTime,
        int? excludeSlotId,
        CancellationToken cancellationToken)
    {
        bool hasOverlap = await _db.ScheduleSlots
            .AsNoTracking()
            .AnyAsync(s =>
                s.Course.UserId == userId &&
                s.DayOfWeek == dayOfWeek &&
                (!excludeSlotId.HasValue || s.Id != excludeSlotId.Value) &&
                startTime < s.EndTime &&
                endTime > s.StartTime,
                cancellationToken);

        if (hasOverlap)
        {
            throw new ValidationException("Bu gün ve saat aralığında başka bir ders oturumu ile çakışma var.");
        }
    }

    private static void ValidateSlotInput(TimeOnly startTime, TimeOnly endTime, string? classroom, int? reminderMinutesBefore)
    {
        var errors = new List<string>();
        if (endTime <= startTime)
        {
            errors.Add("Bitiş saati başlangıç saatinden sonra olmalıdır.");
        }

        if (!string.IsNullOrWhiteSpace(classroom) && classroom.Trim().Length > 80)
        {
            errors.Add("Derslik bilgisi en fazla 80 karakter olabilir.");
        }

        if (reminderMinutesBefore.HasValue && (reminderMinutesBefore.Value < 0 || reminderMinutesBefore.Value > 240))
        {
            errors.Add("Hatırlatma süresi 0 ile 240 dakika arasında olmalıdır.");
        }

        if (errors.Count > 0)
        {
            throw new ValidationException(errors);
        }
    }

    internal static ScheduleSlotDto MapDto(ScheduleSlot slot)
    {
        int effectiveReminder = slot.ReminderMinutesBefore ?? slot.Course.User.DefaultReminderMinutes;
        return new ScheduleSlotDto(
            slot.Id,
            slot.CourseId,
            slot.Course.Name,
            slot.Course.Code,
            slot.DayOfWeek,
            slot.StartTime,
            slot.EndTime,
            slot.Classroom,
            slot.ReminderMinutesBefore,
            effectiveReminder);
    }
}
