using AkilliAsistan.Core.Enums;
using AkilliAsistan.Services.DTOs;
using AkilliAsistan.Services.Interfaces;

namespace AkilliAsistan.Services.Implementations;

public sealed class DashboardService : IDashboardService
{
    private readonly IScheduleService _scheduleService;
    private readonly ICourseService _courseService;
    private readonly IAttendanceService _attendanceService;
    private readonly IExamService _examService;
    private readonly IAssignmentService _assignmentService;

    public DashboardService(
        IScheduleService scheduleService,
        ICourseService courseService,
        IAttendanceService attendanceService,
        IExamService examService,
        IAssignmentService assignmentService)
    {
        _scheduleService = scheduleService;
        _courseService = courseService;
        _attendanceService = attendanceService;
        _examService = examService;
        _assignmentService = assignmentService;
    }

    public async Task<DashboardSummaryDto> GetSummaryAsync(
        int userId,
        DateTime localNow,
        CancellationToken cancellationToken = default)
    {
        var todayIso = DayOfWeekMapper.ToIsoDayOfWeek(localNow.DayOfWeek);

        var todaySlots = await _scheduleService.GetSlotsForDayAsync(userId, todayIso, cancellationToken);
        var courses = await _courseService.GetAllForUserAsync(userId, cancellationToken);
        var pendingAttendances = await _attendanceService.GetPendingAttendancesAsync(userId, localNow, 7, cancellationToken);
        var allExams = await _examService.GetAllForUserAsync(userId, cancellationToken);
        var allAssignments = await _assignmentService.GetAllForUserAsync(userId, cancellationToken);

        var riskyCourses = courses
            .Where(c => c.Stats.RiskLevel >= AbsenceRiskLevel.Warning)
            .OrderByDescending(c => c.Stats.RiskLevel)
            .ThenBy(c => c.Stats.RemainingAbsences)
            .ToList();

        var horizon = localNow.AddDays(14);
        var upcomingExams = allExams
            .Where(e => e.ExamDate >= localNow.Date && e.ExamDate <= horizon)
            .OrderBy(e => e.ExamDate)
            .ToList();

        var pendingAssignments = allAssignments
            .Where(a => !a.IsCompleted)
            .OrderBy(a => a.DueDate)
            .ToList();

        return new DashboardSummaryDto(
            todaySlots,
            riskyCourses,
            pendingAttendances,
            upcomingExams,
            pendingAssignments);
    }
}
