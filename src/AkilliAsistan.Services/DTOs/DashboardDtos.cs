namespace AkilliAsistan.Services.DTOs;

public sealed record DashboardSummaryDto(
    IReadOnlyList<ScheduleSlotDto> TodaySlots,
    IReadOnlyList<CourseSummaryDto> RiskyCourses,
    IReadOnlyList<PendingAttendanceItemDto> PendingAttendances,
    IReadOnlyList<ExamDto> UpcomingExams,
    IReadOnlyList<AssignmentDto> PendingAssignments);
