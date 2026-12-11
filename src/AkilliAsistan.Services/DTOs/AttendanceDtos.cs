using AkilliAsistan.Core.Enums;

namespace AkilliAsistan.Services.DTOs;

public sealed record RecordAttendanceRequest(
    int CourseId,
    int? ScheduleSlotId,
    DateOnly SessionDate,
    AttendanceStatus Status,
    string? Note);

public sealed record AttendanceRecordDto(
    int Id,
    int CourseId,
    string CourseName,
    int? ScheduleSlotId,
    DateOnly SessionDate,
    AttendanceStatus Status,
    string? Note);

public sealed record PendingAttendanceItemDto(
    int CourseId,
    string CourseName,
    int ScheduleSlotId,
    DateOnly SessionDate,
    TimeOnly StartTime,
    TimeOnly EndTime,
    string? Classroom);
