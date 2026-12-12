namespace AkilliAsistan.Services.DTOs;

public sealed record AiChatTurn(string Role, string Content);

public sealed record AiAdvisorResponse(
    string Reply,
    string EngineLabel,
    bool UsedLiveGemini,
    bool DataMutated = false,
    IReadOnlyList<string>? ExecutedActions = null,
    AiAcademicContextDto? Context = null);

public sealed record AiAcademicContextDto(
    double AttendanceRatePercent,
    int RiskyCourseCount,
    string NearestDeadlineText,
    string NextLessonText,
    bool HasLiveGeminiKey,
    string ModelName);

public sealed record AiScheduleImportResult(
    int CreatedCoursesCount,
    int CreatedSlotsCount,
    int SkippedConflictsCount,
    IReadOnlyList<string> Warnings);
