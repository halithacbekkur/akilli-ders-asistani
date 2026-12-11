using AkilliAsistan.Core.Enums;

namespace AkilliAsistan.Services.DTOs;

public sealed record CreateCourseRequest(
    string Name,
    string? Code,
    string? Instructor,
    short MaxAbsencePercent = 30,
    short TotalSessions = 14);

public sealed record UpdateCourseRequest(
    int Id,
    string Name,
    string? Code,
    string? Instructor,
    short MaxAbsencePercent,
    short TotalSessions);

public sealed record CourseAbsenceStats(
    int MaxAllowedAbsences,
    int AttendedCount,
    int AbsentCount,
    int ExemptCount,
    int RemainingAbsences,
    double AbsenceUsagePercent,
    AbsenceRiskLevel RiskLevel);

public sealed record CourseSummaryDto(
    int Id,
    string Name,
    string? Code,
    string? Instructor,
    short MaxAbsencePercent,
    short TotalSessions,
    CourseAbsenceStats Stats);
