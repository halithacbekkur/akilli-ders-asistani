using AkilliAsistan.Core.Enums;

namespace AkilliAsistan.Core.Models;

/// <summary>
/// Yapay zekâ tarafından ayrıştırılan ders programı satırı.
/// </summary>
public sealed class ParsedScheduleItem
{
    public string CourseName { get; set; } = string.Empty;
    public string? CourseCode { get; set; }
    public string? Instructor { get; set; }
    public IsoDayOfWeek DayOfWeek { get; set; }
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
    public string? Classroom { get; set; }
}
