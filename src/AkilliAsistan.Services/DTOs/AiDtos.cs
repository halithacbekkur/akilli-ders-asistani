namespace AkilliAsistan.Services.DTOs;

public sealed record AiChatTurn(string Role, string Content);

public sealed record AiAdvisorResponse(string Reply, string EngineLabel, bool UsedLiveGemini);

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
