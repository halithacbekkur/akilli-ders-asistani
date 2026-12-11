using AkilliAsistan.Core.Enums;

namespace AkilliAsistan.Services.DTOs;

public sealed record CreateScheduleSlotRequest(
    int CourseId,
    IsoDayOfWeek DayOfWeek,
    TimeOnly StartTime,
    TimeOnly EndTime,
    string? Classroom,
    int? ReminderMinutesBefore);

public sealed record UpdateScheduleSlotRequest(
    int Id,
    int CourseId,
    IsoDayOfWeek DayOfWeek,
    TimeOnly StartTime,
    TimeOnly EndTime,
    string? Classroom,
    int? ReminderMinutesBefore);

public sealed record ScheduleSlotDto(
    int Id,
    int CourseId,
    string CourseName,
    string? CourseCode,
    IsoDayOfWeek DayOfWeek,
    TimeOnly StartTime,
    TimeOnly EndTime,
    string? Classroom,
    int? ReminderMinutesBefore,
    int EffectiveReminderMinutes);
