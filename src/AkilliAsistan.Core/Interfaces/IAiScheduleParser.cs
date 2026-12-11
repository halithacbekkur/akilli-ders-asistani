using AkilliAsistan.Core.Models;

namespace AkilliAsistan.Core.Interfaces;

/// <summary>
/// Metin veya görüntüden haftalık ders programı ayrıştıran yapay zekâ sözleşmesi.
/// </summary>
public interface IAiScheduleParser
{
    Task<IReadOnlyList<ParsedScheduleItem>> ParseFromTextAsync(string scheduleText, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ParsedScheduleItem>> ParseFromImageAsync(byte[] imageBytes, string mimeType, CancellationToken cancellationToken = default);
}
