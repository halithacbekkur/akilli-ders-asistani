namespace AkilliAsistan.Core.Entities;

/// <summary>
/// Derse bağlı veya genel ödev/görev kaydı.
/// </summary>
public class Assignment : BaseEntity
{
    public int UserId { get; set; }
    public int? CourseId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime DueDate { get; set; }
    public bool IsCompleted { get; set; }

    public User User { get; set; } = null!;
    public Course? Course { get; set; }
}
