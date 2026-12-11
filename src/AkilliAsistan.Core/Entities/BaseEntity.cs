using AkilliAsistan.Core.Interfaces;

namespace AkilliAsistan.Core.Entities;

/// <summary>
/// Denetim zaman damgalarına sahip tüm domain varlıkları için temel soyut sınıf.
/// </summary>
public abstract class BaseEntity : IEntity
{
    public int Id { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public void MarkUpdated() => UpdatedAt = DateTime.UtcNow;
}
