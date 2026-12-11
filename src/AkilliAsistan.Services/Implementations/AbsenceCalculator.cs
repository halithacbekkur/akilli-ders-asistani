using AkilliAsistan.Core.Entities;
using AkilliAsistan.Core.Enums;
using AkilliAsistan.Services.DTOs;
using AkilliAsistan.Services.Interfaces;

namespace AkilliAsistan.Services.Implementations;

/// <summary>
/// Ders devamsızlık haklarını ve risk seviyelerini hesaplar.
/// Her kaçırılan oturum, ders süresi ne olursa olsun 1 devamsızlık sayılır.
/// </summary>
public sealed class AbsenceCalculator : IAbsenceCalculator
{
    public CourseAbsenceStats Calculate(Course course, IEnumerable<AttendanceRecord> records)
    {
        ArgumentNullException.ThrowIfNull(course);
        ArgumentNullException.ThrowIfNull(records);

        int attended = 0;
        int absent = 0;
        int exempt = 0;

        foreach (var record in records)
        {
            switch (record.Status)
            {
                case AttendanceStatus.Attended:
                    attended++;
                    break;
                case AttendanceStatus.Absent:
                    absent++;
                    break;
                case AttendanceStatus.CancelledOrExempt:
                    exempt++;
                    break;
            }
        }

        int maxAllowed = course.GetMaxAllowedAbsences();
        int remaining = maxAllowed - absent;
        double usagePercent = maxAllowed > 0
            ? Math.Round((double)absent / maxAllowed * 100.0, 1)
            : (absent > 0 ? 100.0 : 0.0);

        var riskLevel = DetermineRiskLevel(absent, maxAllowed, remaining);

        return new CourseAbsenceStats(
            maxAllowed,
            attended,
            absent,
            exempt,
            remaining,
            usagePercent,
            riskLevel);
    }

    private static AbsenceRiskLevel DetermineRiskLevel(int absent, int maxAllowed, int remaining)
    {
        if (absent > maxAllowed)
        {
            return AbsenceRiskLevel.Exceeded;
        }

        if (remaining == 0)
        {
            return AbsenceRiskLevel.Critical;
        }

        if (remaining == 1 || (maxAllowed > 0 && (double)absent / maxAllowed >= 0.7))
        {
            return AbsenceRiskLevel.Warning;
        }

        return AbsenceRiskLevel.Safe;
    }
}
