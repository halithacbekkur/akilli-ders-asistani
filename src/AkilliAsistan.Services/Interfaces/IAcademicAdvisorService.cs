using AkilliAsistan.Core.Models;
using AkilliAsistan.Services.DTOs;

namespace AkilliAsistan.Services.Interfaces;

/// <summary>
/// Canlı öğrenci verilerine bağlı yapay zekâ akademik danışman ve program içe aktarma sözleşmesi.
/// </summary>
public interface IAcademicAdvisorService
{
    bool IsLiveGeminiConfigured { get; }
    string ActiveModelName { get; }
    void SetRuntimeApiKey(string? apiKey);

    Task<AiAcademicContextDto> GetContextAsync(int userId, DateTime localNow, CancellationToken cancellationToken = default);
    Task<AiAdvisorResponse> AskAsync(int userId, string question, IReadOnlyList<AiChatTurn> history, DateTime localNow, CancellationToken cancellationToken = default);
    Task<AiScheduleImportResult> ImportParsedScheduleAsync(int userId, IReadOnlyList<ParsedScheduleItem> items, CancellationToken cancellationToken = default);
}
