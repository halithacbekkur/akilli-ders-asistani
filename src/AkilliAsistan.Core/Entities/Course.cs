namespace AkilliAsistan.Core.Entities;

/// <summary>
/// Öğrencinin aldığı ders ve devamsızlık sınır kuralları.
/// </summary>
public class Course : BaseEntity
{
    public int UserId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Code { get; set; }
    public string? Instructor { get; set; }
    public short MaxAbsencePercent { get; set; } = 30;
    public short TotalSessions { get; set; } = 14;

    public User User { get; set; } = null!;
    public ICollection<ScheduleSlot> ScheduleSlots { get; set; } = new List<ScheduleSlot>();
    public ICollection<AttendanceRecord> AttendanceRecords { get; set; } = new List<AttendanceRecord>();
    public ICollection<Exam> Exams { get; set; } = new List<Exam>();
    public ICollection<Assignment> Assignments { get; set; } = new List<Assignment>();

    /// <summary>
    /// Dönem toplam ders sayısı ve devamsızlık yüzdesine göre izin verilen azami devamsızlık sayısını hesaplar.
    /// </summary>
    public int GetMaxAllowedAbsences() => (int)Math.Floor(TotalSessions * (MaxAbsencePercent / 100.0));
}
