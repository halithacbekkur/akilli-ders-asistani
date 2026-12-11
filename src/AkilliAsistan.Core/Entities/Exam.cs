namespace AkilliAsistan.Core.Entities;

/// <summary>
/// Derse bağlı veya genel sınav kaydı.
/// </summary>
public class Exam : BaseEntity
{
    public int UserId { get; set; }
    public int? CourseId { get; set; }
    public string Title { get; set; } = string.Empty;
    public DateTime ExamDate { get; set; }
    public string? Location { get; set; }
    public string? Notes { get; set; }

    public User User { get; set; } = null!;
    public Course? Course { get; set; }
}
