using AkilliAsistan.Core.Entities;
using AkilliAsistan.Core.Enums;
using AkilliAsistan.Services.Implementations;

namespace AkilliAsistan.Tests;

public class AbsenceCalculatorTests
{
    private readonly AbsenceCalculator _calculator = new();

    [Fact]
    public void Calculate_ShouldComputeAllowedAndRemainingAbsences_IgnoringExemptAndAttended()
    {
        var course = new Course { Id = 1, Name = "NTP", TotalSessions = 14, MaxAbsencePercent = 30 };
        var records = new[]
        {
            new AttendanceRecord { Status = AttendanceStatus.Attended },
            new AttendanceRecord { Status = AttendanceStatus.Attended },
            new AttendanceRecord { Status = AttendanceStatus.CancelledOrExempt },
            new AttendanceRecord { Status = AttendanceStatus.Absent }
        };

        var stats = _calculator.Calculate(course, records);

        Assert.Equal(4, stats.MaxAllowedAbsences);
        Assert.Equal(2, stats.AttendedCount);
        Assert.Equal(1, stats.AbsentCount);
        Assert.Equal(1, stats.ExemptCount);
        Assert.Equal(3, stats.RemainingAbsences);
        Assert.Equal(AbsenceRiskLevel.Safe, stats.RiskLevel);
    }

    [Theory]
    [InlineData(0, AbsenceRiskLevel.Safe)]
    [InlineData(3, AbsenceRiskLevel.Warning)]
    [InlineData(4, AbsenceRiskLevel.Critical)]
    [InlineData(5, AbsenceRiskLevel.Exceeded)]
    public void Calculate_ShouldAssignExpectedRiskLevel(int absentCount, AbsenceRiskLevel expectedLevel)
    {
        var course = new Course { Id = 1, Name = "NTP", TotalSessions = 14, MaxAbsencePercent = 30 };
        var records = Enumerable.Range(0, absentCount)
            .Select(_ => new AttendanceRecord { Status = AttendanceStatus.Absent });

        var stats = _calculator.Calculate(course, records);

        Assert.Equal(expectedLevel, stats.RiskLevel);
    }

    [Fact]
    public void Calculate_WhenZeroPercentAllowed_ShouldHandleZeroDivisionSafely()
    {
        var course = new Course { Id = 1, Name = "Lab", TotalSessions = 10, MaxAbsencePercent = 0 };

        var zeroStats = _calculator.Calculate(course, Array.Empty<AttendanceRecord>());
        Assert.Equal(0, zeroStats.MaxAllowedAbsences);
        Assert.Equal(0.0, zeroStats.AbsenceUsagePercent);
        Assert.Equal(AbsenceRiskLevel.Critical, zeroStats.RiskLevel);

        var exceededStats = _calculator.Calculate(course, new[] { new AttendanceRecord { Status = AttendanceStatus.Absent } });
        Assert.Equal(AbsenceRiskLevel.Exceeded, exceededStats.RiskLevel);
    }
}
