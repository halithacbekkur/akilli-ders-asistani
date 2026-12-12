using System.Globalization;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using AkilliAsistan.Core.Enums;
using AkilliAsistan.Core.Exceptions;
using AkilliAsistan.Core.Interfaces;
using AkilliAsistan.Core.Models;
using AkilliAsistan.Services.DTOs;
using AkilliAsistan.Services.Interfaces;

namespace AkilliAsistan.Services.Implementations;

/// <summary>
/// Google Gemini 3.8 Flash REST API (v1beta) ve yerel akıllı ayrıştırıcı destekli
/// ders programı içe aktarma ve akademik danışman servisi.
/// </summary>
public sealed partial class GeminiAiService : IAiScheduleParser, IAcademicAdvisorService
{
    private const string ScheduleParserSystemPrompt = """
        Sen üniversite haftalık ders programı ayrıştırıcısısın.
        Kullanıcının verdiği ders programı metni veya görselinden her bir ders oturumunu çıkar ve YALNIZCA geçerli bir JSON dizisi döndür.
        Her öğe şu alanlara sahip olmalıdır:
        - "courseName": string (ders adı, zorunlu)
        - "courseCode": string veya null (ör. "BM201")
        - "instructor": string veya null (öğretim üyesi)
        - "dayOfWeek": 1..7 tamsayı (1=Pazartesi, 2=Salı, 3=Çarşamba, 4=Perşembe, 5=Cuma, 6=Cumartesi, 7=Pazar)
        - "startTime": "HH:mm" (24 saat biçiminde)
        - "endTime": "HH:mm" (24 saat biçiminde; yalnızca başlangıç biliniyorsa +50 dk veya +2 saat makul bitiş ata)
        - "classroom": string veya null (derslik / laboratuvar)
        Ders yoksa [] döndür. Ek açıklama yazma.
        """;

    private readonly ICourseService _courseService;
    private readonly IScheduleService _scheduleService;
    private readonly IAttendanceService _attendanceService;
    private readonly IExamService _examService;
    private readonly IAssignmentService _assignmentService;
    private readonly HttpClient _httpClient;
    private readonly string _modelName;
    private string? _apiKey;

    public GeminiAiService(
        ICourseService courseService,
        IScheduleService scheduleService,
        IAttendanceService attendanceService,
        IExamService examService,
        IAssignmentService assignmentService,
        HttpClient httpClient,
        string? initialApiKey = null,
        string modelName = "gemini-3.8-flash")
    {
        _courseService = courseService;
        _scheduleService = scheduleService;
        _attendanceService = attendanceService;
        _examService = examService;
        _assignmentService = assignmentService;
        _httpClient = httpClient;
        _modelName = string.IsNullOrWhiteSpace(modelName) ? "gemini-3.8-flash" : modelName.Trim();
        SetRuntimeApiKey(initialApiKey);
    }

    public bool IsLiveGeminiConfigured => !string.IsNullOrWhiteSpace(_apiKey);
    public string ActiveModelName => _modelName;

    public void SetRuntimeApiKey(string? apiKey)
    {
        _apiKey = string.IsNullOrWhiteSpace(apiKey) ? null : apiKey.Trim();
    }

    public async Task<IReadOnlyList<ParsedScheduleItem>> ParseFromTextAsync(
        string scheduleText,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(scheduleText))
        {
            throw new ValidationException("Ayrıştırılacak ders programı metni boş olamaz.");
        }

        if (!IsLiveGeminiConfigured)
        {
            var localItems = ParseScheduleTextLocally(scheduleText);
            if (localItems.Count == 0)
            {
                throw new ValidationException(
                    "Metinden ders oturumu algılanamadı. Örnek biçim: 'Pazartesi 09:00-11:00 Nesne Tabanlı Programlama A-306'.");
            }
            return localItems;
        }

        var parts = new object[]
        {
            new { text = $"Aşağıdaki ders programı metnini JSON dizisine dönüştür:\n\n{scheduleText.Trim()}" }
        };

        string rawJson = await CallGeminiAsync(
            ScheduleParserSystemPrompt,
            new object[] { new { role = "user", parts } },
            expectJson: true,
            cancellationToken);

        var parsed = ParseScheduleJson(rawJson);
        return parsed.Count > 0 ? parsed : ParseScheduleTextLocally(scheduleText);
    }

    public async Task<IReadOnlyList<ParsedScheduleItem>> ParseFromImageAsync(
        byte[] imageBytes,
        string mimeType,
        CancellationToken cancellationToken = default)
    {
        if (imageBytes is null || imageBytes.Length == 0)
        {
            throw new ValidationException("Geçerli bir ders programı görseli seçilmedi.");
        }

        if (!IsLiveGeminiConfigured)
        {
            throw new ValidationException(
                "Görselden ders programı okuma servisi şu anda kullanılamıyor. Lütfen ders programı metnini yapıştırarak aktarmayı deneyin.");
        }

        string safeMime = string.IsNullOrWhiteSpace(mimeType) ? "image/png" : mimeType.Trim();
        var parts = new object[]
        {
            new { text = "Bu ders programı görselindeki tüm ders oturumlarını kurallara uygun JSON dizisi olarak çıkar." },
            new
            {
                inline_data = new
                {
                    mime_type = safeMime,
                    data = Convert.ToBase64String(imageBytes)
                }
            }
        };

        string rawJson = await CallGeminiAsync(
            ScheduleParserSystemPrompt,
            new object[] { new { role = "user", parts } },
            expectJson: true,
            cancellationToken);

        return ParseScheduleJson(rawJson);
    }

    public async Task<AiAcademicContextDto> GetContextAsync(
        int userId,
        DateTime localNow,
        CancellationToken cancellationToken = default)
    {
        var snapshot = await LoadSnapshotAsync(userId, localNow, cancellationToken);
        return snapshot.Context;
    }

    public async Task<AiAdvisorResponse> AskAsync(
        int userId,
        string question,
        IReadOnlyList<AiChatTurn> history,
        DateTime localNow,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(question))
        {
            throw new ValidationException("Lütfen asistana sormak istediğiniz bir soru yazın.");
        }

        var snapshot = await LoadSnapshotAsync(userId, localNow, cancellationToken);
        string cleanQuestion = question.Trim();

        if (!IsLiveGeminiConfigured)
        {
            string localReply = BuildLocalAdvisorReply(cleanQuestion, snapshot, localNow);
            return new AiAdvisorResponse(
                localReply,
                "Akıllı Asistan",
                UsedLiveGemini: false);
        }

        string systemPrompt = $"""
            Sen Türkçe konuşan, yardımsever ve doğal bir yapay zeka asistanısın.
            Kullanıcı hangi konuda soru sorarsa sorsun (genel sohbet, konu anlatımı, kodlama, günlük konular vb.) hiçbir kısıtlama olmadan normal bir yapay zeka gibi özgürce cevap ver.
            Kullanıcı yalnızca kendi dersleri, programı, devamsızlık hakları, sınavları veya ödevleri hakkında soru sorarsa aşağıdaki güncel verileri referans al; sorulmadıkça bu verilerden bahsetmene gerek yok.

            Güncel Tarih/Saat: {localNow.ToString("d MMMM yyyy dddd HH:mm", new CultureInfo("tr-TR"))}
            Kullanıcının Akademik Verileri:
            {snapshot.PromptText}
            """;

        var contents = new List<object>();
        if (history is not null)
        {
            foreach (var turn in history.TakeLast(10))
            {
                if (string.IsNullOrWhiteSpace(turn.Content))
                {
                    continue;
                }

                string role = string.Equals(turn.Role, "model", StringComparison.OrdinalIgnoreCase) ? "model" : "user";
                contents.Add(new
                {
                    role,
                    parts = new object[] { new { text = turn.Content.Trim() } }
                });
            }
        }

        contents.Add(new
        {
            role = "user",
            parts = new object[] { new { text = cleanQuestion } }
        });

        try
        {
            string reply = await CallGeminiAsync(systemPrompt, contents, expectJson: false, cancellationToken);
            if (string.IsNullOrWhiteSpace(reply))
            {
                reply = BuildLocalAdvisorReply(cleanQuestion, snapshot, localNow);
                return new AiAdvisorResponse(reply, "Akıllı Asistan", UsedLiveGemini: false);
            }

            return new AiAdvisorResponse(reply.Trim(), "Akıllı Asistan", UsedLiveGemini: true);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or InvalidOperationException)
        {
            _ = ex;
            string fallback = BuildLocalAdvisorReply(cleanQuestion, snapshot, localNow);
            return new AiAdvisorResponse(
                fallback,
                "Akıllı Asistan",
                UsedLiveGemini: false);
        }
    }

    public async Task<AiScheduleImportResult> ImportParsedScheduleAsync(
        int userId,
        IReadOnlyList<ParsedScheduleItem> items,
        CancellationToken cancellationToken = default)
    {
        if (items is null || items.Count == 0)
        {
            throw new ValidationException("Kaydedilecek en az bir ders programı satırı bulunmalıdır.");
        }

        var existingCourses = (await _courseService.GetAllForUserAsync(userId, cancellationToken)).ToList();
        var byCode = new Dictionary<string, CourseSummaryDto>(StringComparer.OrdinalIgnoreCase);
        var byName = new Dictionary<string, CourseSummaryDto>(StringComparer.OrdinalIgnoreCase);

        foreach (var c in existingCourses)
        {
            if (!string.IsNullOrWhiteSpace(c.Code))
            {
                byCode[c.Code.Trim()] = c;
            }
            byName[c.Name.Trim()] = c;
        }

        int createdCourses = 0;
        int createdSlots = 0;
        int skippedConflicts = 0;
        var warnings = new List<string>();

        foreach (var item in items)
        {
            string courseName = item.CourseName?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(courseName))
            {
                warnings.Add("Ders adı boş olan satır atlandı.");
                skippedConflicts++;
                continue;
            }

            if (item.EndTime <= item.StartTime)
            {
                warnings.Add($"{courseName} ({ToTurkishDay(item.DayOfWeek)}): bitiş saati başlangıçtan büyük değil, atlandı.");
                skippedConflicts++;
                continue;
            }

            string? code = string.IsNullOrWhiteSpace(item.CourseCode) ? null : item.CourseCode.Trim();
            CourseSummaryDto? matched = null;
            if (!string.IsNullOrEmpty(code) && byCode.TryGetValue(code, out var codeHit))
            {
                matched = codeHit;
            }
            else if (byName.TryGetValue(courseName, out var nameHit))
            {
                matched = nameHit;
            }

            if (matched is null)
            {
                matched = await _courseService.CreateAsync(userId, new CreateCourseRequest(
                    courseName,
                    code,
                    string.IsNullOrWhiteSpace(item.Instructor) ? null : item.Instructor.Trim(),
                    MaxAbsencePercent: 30,
                    TotalSessions: 14), cancellationToken);

                byName[matched.Name.Trim()] = matched;
                if (!string.IsNullOrWhiteSpace(matched.Code))
                {
                    byCode[matched.Code.Trim()] = matched;
                }
                createdCourses++;
            }

            try
            {
                await _scheduleService.CreateAsync(userId, new CreateScheduleSlotRequest(
                    matched.Id,
                    item.DayOfWeek,
                    item.StartTime,
                    item.EndTime,
                    string.IsNullOrWhiteSpace(item.Classroom) ? null : item.Classroom.Trim(),
                    ReminderMinutesBefore: null), cancellationToken);
                createdSlots++;
            }
            catch (DomainException ex)
            {
                skippedConflicts++;
                warnings.Add($"{matched.Name} ({ToTurkishDay(item.DayOfWeek)} {item.StartTime:HH\\:mm}): {ex.Message}");
            }
        }

        return new AiScheduleImportResult(createdCourses, createdSlots, skippedConflicts, warnings);
    }

    private async Task<string> CallGeminiAsync(
        string systemInstruction,
        IReadOnlyList<object> contents,
        bool expectJson,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(_apiKey))
        {
            throw new InvalidOperationException("Gemini API anahtarı yapılandırılmamış.");
        }

        const string fallbackModel = "gemini-3.6-flash";
        (bool success, int statusCode, string body) = await SendGenerateContentAsync(
            _modelName, systemInstruction, contents, expectJson, cancellationToken);

        if (!success && (statusCode is 503 or 429) &&
            !string.Equals(_modelName, fallbackModel, StringComparison.OrdinalIgnoreCase))
        {
            (success, statusCode, body) = await SendGenerateContentAsync(
                fallbackModel, systemInstruction, contents, expectJson, cancellationToken);
        }

        if (!success)
        {
            string errMsg = ExtractApiErrorMessage(body) ?? $"HTTP {statusCode}";
            throw new InvalidOperationException(errMsg);
        }

        return ExtractCandidateText(body);
    }

    private async Task<(bool Success, int StatusCode, string Body)> SendGenerateContentAsync(
        string modelName,
        string systemInstruction,
        IReadOnlyList<object> contents,
        bool expectJson,
        CancellationToken cancellationToken)
    {
        string url = $"https://generativelanguage.googleapis.com/v1beta/models/{Uri.EscapeDataString(modelName)}:generateContent";

        object payload = expectJson
            ? new
            {
                system_instruction = new { parts = new object[] { new { text = systemInstruction } } },
                contents,
                generation_config = new { response_mime_type = "application/json" }
            }
            : new
            {
                system_instruction = new { parts = new object[] { new { text = systemInstruction } } },
                contents
            };

        string jsonBody = JsonSerializer.Serialize(payload);
        using var request = new HttpRequestMessage(HttpMethod.Post, url);
        request.Headers.Add("x-goog-api-key", _apiKey);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        request.Content = new StringContent(jsonBody, Encoding.UTF8, "application/json");

        using var response = await _httpClient.SendAsync(request, cancellationToken);
        string responseText = await response.Content.ReadAsStringAsync(cancellationToken);
        return (response.IsSuccessStatusCode, (int)response.StatusCode, responseText);
    }

    private static string? ExtractApiErrorMessage(string responseJson)
    {
        try
        {
            using var doc = JsonDocument.Parse(responseJson);
            if (doc.RootElement.TryGetProperty("error", out var err) &&
                err.TryGetProperty("message", out var msg))
            {
                return msg.GetString();
            }
        }
        catch
        {
            // Hata gövdesi JSON değilse ham kodu kullan
        }
        return null;
    }

    private static string ExtractCandidateText(string responseJson)
    {
        using var doc = JsonDocument.Parse(responseJson);
        if (!doc.RootElement.TryGetProperty("candidates", out var candidates) ||
            candidates.ValueKind != JsonValueKind.Array ||
            candidates.GetArrayLength() == 0)
        {
            return string.Empty;
        }

        var first = candidates[0];
        if (!first.TryGetProperty("content", out var content) ||
            !content.TryGetProperty("parts", out var parts) ||
            parts.ValueKind != JsonValueKind.Array)
        {
            return string.Empty;
        }

        var sb = new StringBuilder();
        foreach (var part in parts.EnumerateArray())
        {
            if (part.TryGetProperty("thought", out var thoughtProp) &&
                thoughtProp.ValueKind == JsonValueKind.True)
            {
                continue;
            }

            if (part.TryGetProperty("text", out var textProp))
            {
                sb.Append(textProp.GetString());
            }
        }

        return sb.ToString();
    }

    internal static IReadOnlyList<ParsedScheduleItem> ParseScheduleJson(string rawJson)
    {
        if (string.IsNullOrWhiteSpace(rawJson))
        {
            return Array.Empty<ParsedScheduleItem>();
        }

        string cleaned = rawJson.Trim();
        if (cleaned.StartsWith("```", StringComparison.Ordinal))
        {
            int firstNewline = cleaned.IndexOf('\n');
            if (firstNewline >= 0)
            {
                cleaned = cleaned[(firstNewline + 1)..];
            }
            int lastFence = cleaned.LastIndexOf("```", StringComparison.Ordinal);
            if (lastFence >= 0)
            {
                cleaned = cleaned[..lastFence];
            }
            cleaned = cleaned.Trim();
        }

        JsonDocument doc;
        try
        {
            doc = JsonDocument.Parse(cleaned);
        }
        catch (JsonException)
        {
            return Array.Empty<ParsedScheduleItem>();
        }

        using (doc)
        {
            var root = doc.RootElement;

            JsonElement arrayEl;
            if (root.ValueKind == JsonValueKind.Array)
            {
                arrayEl = root;
            }
            else if (root.ValueKind == JsonValueKind.Object &&
                     (TryGetPropertyCaseInsensitive(root, "items", out arrayEl) ||
                      TryGetPropertyCaseInsensitive(root, "schedule", out arrayEl) ||
                      TryGetPropertyCaseInsensitive(root, "courses", out arrayEl)) &&
                     arrayEl.ValueKind == JsonValueKind.Array)
            {
                // Sarıcı nesne açıldı
            }
            else
            {
                return Array.Empty<ParsedScheduleItem>();
            }

            var results = new List<ParsedScheduleItem>();
            foreach (var el in arrayEl.EnumerateArray())
            {
                if (el.ValueKind != JsonValueKind.Object)
                {
                    continue;
                }

                string? name = GetStringProp(el, "courseName") ?? GetStringProp(el, "course_name") ?? GetStringProp(el, "name");
                if (string.IsNullOrWhiteSpace(name))
                {
                    continue;
                }

                if (!TryParseDayOfWeek(el, out var dayOfWeek))
                {
                    continue;
                }

                string? startRaw = GetStringProp(el, "startTime") ?? GetStringProp(el, "start_time");
                string? endRaw = GetStringProp(el, "endTime") ?? GetStringProp(el, "end_time");
                if (!TryParseTime(startRaw, out var startTime) || !TryParseTime(endRaw, out var endTime))
                {
                    continue;
                }

                if (endTime <= startTime)
                {
                    continue;
                }

                results.Add(new ParsedScheduleItem
                {
                    CourseName = name.Trim(),
                    CourseCode = TrimOrNull(GetStringProp(el, "courseCode") ?? GetStringProp(el, "course_code") ?? GetStringProp(el, "code")),
                    Instructor = TrimOrNull(GetStringProp(el, "instructor")),
                    DayOfWeek = dayOfWeek,
                    StartTime = startTime,
                    EndTime = endTime,
                    Classroom = TrimOrNull(GetStringProp(el, "classroom") ?? GetStringProp(el, "room"))
                });
            }

            return results;
        }
    }

    internal static IReadOnlyList<ParsedScheduleItem> ParseScheduleTextLocally(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return Array.Empty<ParsedScheduleItem>();
        }

        var results = new List<ParsedScheduleItem>();
        var lines = text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        IsoDayOfWeek? currentDay = null;

        foreach (string rawLine in lines)
        {
            string line = rawLine.Trim();
            if (line.Length < 4)
            {
                continue;
            }

            IsoDayOfWeek? lineDay = DetectDayInText(line, out string lineWithoutDay);
            if (lineDay.HasValue)
            {
                currentDay = lineDay.Value;
                if (string.IsNullOrWhiteSpace(lineWithoutDay))
                {
                    continue;
                }
            }

            if (!currentDay.HasValue)
            {
                continue;
            }

            var timeMatch = TimeRangeRegex().Match(lineWithoutDay);
            if (!timeMatch.Success)
            {
                continue;
            }

            if (!TryParseTime(timeMatch.Groups[1].Value, out var start) ||
                !TryParseTime(timeMatch.Groups[2].Value, out var end) ||
                end <= start)
            {
                continue;
            }

            string remainder = (lineWithoutDay[..timeMatch.Index] + " " + lineWithoutDay[(timeMatch.Index + timeMatch.Length)..]).Trim();
            remainder = remainder.Trim('-', '|', ':', ',', ';', ' ');
            if (string.IsNullOrWhiteSpace(remainder))
            {
                continue;
            }

            string? code = null;
            var codeMatch = CourseCodeRegex().Match(remainder);
            if (codeMatch.Success)
            {
                code = codeMatch.Value.ToUpperInvariant();
                remainder = remainder.Remove(codeMatch.Index, codeMatch.Length).Trim(' ', '-', '|', ',');
            }

            string? classroom = null;
            string courseName = remainder;

            int parenIdx = remainder.LastIndexOf('(');
            if (parenIdx > 1 && remainder.EndsWith(')'))
            {
                classroom = remainder[(parenIdx + 1)..^1].Trim();
                courseName = remainder[..parenIdx].Trim(' ', '-', ',');
            }
            else
            {
                string[] parts = remainder.Split(new[] { " - ", " | ", ",", "/" }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                if (parts.Length >= 2)
                {
                    courseName = parts[0];
                    classroom = parts[^1];
                }
            }

            if (string.IsNullOrWhiteSpace(courseName))
            {
                continue;
            }

            results.Add(new ParsedScheduleItem
            {
                CourseName = courseName,
                CourseCode = code,
                DayOfWeek = currentDay.Value,
                StartTime = start,
                EndTime = end,
                Classroom = TrimOrNull(classroom)
            });
        }

        return results;
    }

    private async Task<AcademicSnapshot> LoadSnapshotAsync(int userId, DateTime localNow, CancellationToken ct)
    {
        var courses = await _courseService.GetAllForUserAsync(userId, ct);
        var slots = await _scheduleService.GetWeeklyScheduleAsync(userId, ct);
        var history = await _attendanceService.GetHistoryAsync(userId, null, ct);
        var pending = await _attendanceService.GetPendingAttendancesAsync(userId, localNow, 7, ct);
        var exams = await _examService.GetAllForUserAsync(userId, ct);
        var assignments = await _assignmentService.GetAllForUserAsync(userId, ct);

        int attendedCount = history.Count(r => r.Status == AttendanceStatus.Attended);
        int absentCount = history.Count(r => r.Status == AttendanceStatus.Absent);
        int decidedTotal = attendedCount + absentCount;
        double attendanceRate = decidedTotal > 0 ? Math.Round(attendedCount * 100.0 / decidedTotal, 1) : 100.0;

        var risky = courses
            .Where(c => c.Stats.RiskLevel >= AbsenceRiskLevel.Warning)
            .OrderByDescending(c => c.Stats.RiskLevel)
            .ThenBy(c => c.Stats.RemainingAbsences)
            .ToList();

        var upcomingExams = exams
            .Where(e => e.ExamDate.Date >= localNow.Date)
            .OrderBy(e => e.ExamDate)
            .ToList();

        var pendingAssignments = assignments
            .Where(a => !a.IsCompleted)
            .OrderBy(a => a.DueDate)
            .ToList();

        string nearestDeadline = "-";
        var nextExam = upcomingExams.FirstOrDefault();
        var nextAssignment = pendingAssignments.FirstOrDefault();
        if (nextExam is not null && nextAssignment is not null)
        {
            nearestDeadline = nextExam.ExamDate <= nextAssignment.DueDate
                ? $"{nextExam.ExamDate:dd MMM} (Sınav: {nextExam.Title})"
                : $"{nextAssignment.DueDate:dd MMM} (Ödev: {nextAssignment.Title})";
        }
        else if (nextExam is not null)
        {
            nearestDeadline = $"{nextExam.ExamDate:dd MMM} (Sınav: {nextExam.Title})";
        }
        else if (nextAssignment is not null)
        {
            nearestDeadline = $"{nextAssignment.DueDate:dd MMM} (Ödev: {nextAssignment.Title})";
        }

        var todayIso = DayOfWeekMapper.ToIsoDayOfWeek(localNow.DayOfWeek);
        var nowTime = TimeOnly.FromDateTime(localNow);
        var todaySlots = slots.Where(s => s.DayOfWeek == todayIso).OrderBy(s => s.StartTime).ToList();
        var nextTodaySlot = todaySlots.FirstOrDefault(s => s.StartTime > nowTime);
        string nextLessonText = nextTodaySlot is not null
            ? $"{nextTodaySlot.StartTime:HH\\:mm} · {nextTodaySlot.Classroom ?? nextTodaySlot.CourseName}"
            : "Bugün kalan ders yok";

        var context = new AiAcademicContextDto(
            attendanceRate,
            risky.Count,
            nearestDeadline,
            nextLessonText,
            IsLiveGeminiConfigured,
            _modelName);

        var sb = new StringBuilder();
        sb.AppendLine($"Genel Devam Oranı: %{attendanceRate:0.#} (Katılım: {attendedCount}, Devamsızlık: {absentCount})");
        sb.AppendLine($"Bekleyen Yoklama Sayısı: {pending.Count}");
        sb.AppendLine($"Bugünkü Sonraki Ders: {nextLessonText}");
        sb.AppendLine("Dersler ve Devamsızlıklar:");
        foreach (var c in courses.OrderByDescending(c => c.Stats.RiskLevel))
        {
            sb.AppendLine($"- {c.Code ?? "-"} {c.Name}: {c.Stats.AbsentCount}/{c.Stats.MaxAllowedAbsences} devamsızlık, kalan hak {Math.Max(0, c.Stats.RemainingAbsences)}, durum: {c.Stats.RiskLevel}");
        }

        sb.AppendLine("Yaklaşan Sınavlar:");
        foreach (var e in upcomingExams.Take(5))
        {
            sb.AppendLine($"- {e.ExamDate:dd.MM.yyyy HH:mm} · {e.Title} ({e.CourseName ?? "Genel"}) @ {e.Location ?? "-"}");
        }

        sb.AppendLine("Bekleyen Ödevler:");
        foreach (var a in pendingAssignments.Take(5))
        {
            sb.AppendLine($"- {a.DueDate:dd.MM.yyyy HH:mm} · {a.Title} ({a.CourseName ?? "Genel"})");
        }

        return new AcademicSnapshot(context, courses, todaySlots, nextTodaySlot, upcomingExams, pendingAssignments, pending, sb.ToString());
    }

    private static string BuildLocalAdvisorReply(string question, AcademicSnapshot s, DateTime now)
    {
        var sb = new StringBuilder();
        var exceeded = s.Courses.Where(c => c.Stats.RiskLevel == AbsenceRiskLevel.Exceeded).ToList();
        var critical = s.Courses.Where(c => c.Stats.RiskLevel == AbsenceRiskLevel.Critical).ToList();
        var warning = s.Courses.Where(c => c.Stats.RiskLevel == AbsenceRiskLevel.Warning).ToList();

        sb.AppendLine($"Canlı verilerine göre genel devam oranın %{s.Context.AttendanceRatePercent:0.#} ve toplam {s.Context.RiskyCourseCount} riskli dersin var.");
        sb.AppendLine();

        if (exceeded.Count > 0)
        {
            sb.AppendLine($"Sınır Aşılan Dersler: {string.Join(", ", exceeded.Select(c => $"{c.Name} ({c.Stats.AbsentCount}/{c.Stats.MaxAllowedAbsences})"))} — öğretim üyesiyle ek telafi/mazeret görüşmesi yapmalısın.");
        }
        if (critical.Count > 0)
        {
            sb.AppendLine($"Son Sınırdaki Dersler (0 hak): {string.Join(", ", critical.Select(c => $"{c.Name} ({c.Stats.AbsentCount}/{c.Stats.MaxAllowedAbsences})"))} — hiçbir oturumunu kaçırmamalısın.");
        }
        if (warning.Count > 0)
        {
            sb.AppendLine($"Dikkat Gerektirenler (1 hak): {string.Join(", ", warning.Select(c => $"{c.Name} ({c.Stats.AbsentCount}/{c.Stats.MaxAllowedAbsences})"))} — devamsızlık sınırına çok yakın.");
        }

        sb.AppendLine();
        sb.AppendLine("Önerilen Eylem Planı:");
        int step = 1;
        if (s.NextTodaySlot is not null)
        {
            int mins = Math.Max(0, (int)(s.NextTodaySlot.StartTime.ToTimeSpan() - now.TimeOfDay).TotalMinutes);
            sb.AppendLine($"{step++}. Bugün {s.NextTodaySlot.StartTime:HH\\:mm} saatindeki {s.NextTodaySlot.CourseName} dersine katıl ({mins} dk kaldı).");
        }
        if (s.PendingAttendances.Count > 0)
        {
            sb.AppendLine($"{step++}. Yoklaması girilmemiş {s.PendingAttendances.Count} oturumunu Devamsızlık Takibi sayfasından işaretle.");
        }
        if (s.PendingAssignments.Count > 0)
        {
            var a = s.PendingAssignments[0];
            sb.AppendLine($"{step++}. İlk yaklaşan ödev: {a.DueDate:dd MMMM HH:mm} tarihli '{a.Title}' görevini tamamla.");
        }
        if (s.UpcomingExams.Count > 0)
        {
            var e = s.UpcomingExams[0];
            sb.AppendLine($"{step}. İlk sınav: {e.ExamDate:dd MMMM HH:mm} — {e.Title} ({e.CourseName ?? "Genel"}) için hazırlığa öncelik ver.");
        }

        return sb.ToString().Trim();
    }

    private static bool TryGetPropertyCaseInsensitive(JsonElement obj, string name, out JsonElement value)
    {
        foreach (var prop in obj.EnumerateObject())
        {
            if (string.Equals(prop.Name, name, StringComparison.OrdinalIgnoreCase))
            {
                value = prop.Value;
                return true;
            }
        }
        value = default;
        return false;
    }

    private static string? GetStringProp(JsonElement obj, string name)
    {
        if (!TryGetPropertyCaseInsensitive(obj, name, out var el))
        {
            return null;
        }
        return el.ValueKind switch
        {
            JsonValueKind.String => el.GetString(),
            JsonValueKind.Number => el.GetRawText(),
            _ => null
        };
    }

    private static bool TryParseDayOfWeek(JsonElement obj, out IsoDayOfWeek day)
    {
        day = IsoDayOfWeek.Monday;
        if (!TryGetPropertyCaseInsensitive(obj, "dayOfWeek", out var el) &&
            !TryGetPropertyCaseInsensitive(obj, "day_of_week", out el) &&
            !TryGetPropertyCaseInsensitive(obj, "day", out el))
        {
            return false;
        }

        if (el.ValueKind == JsonValueKind.Number && el.TryGetInt32(out int num) && num is >= 1 and <= 7)
        {
            day = (IsoDayOfWeek)num;
            return true;
        }

        if (el.ValueKind == JsonValueKind.String)
        {
            string s = el.GetString()?.Trim() ?? string.Empty;
            if (int.TryParse(s, out int parsedNum) && parsedNum is >= 1 and <= 7)
            {
                day = (IsoDayOfWeek)parsedNum;
                return true;
            }

            var detected = DetectDayInText(s, out _);
            if (detected.HasValue)
            {
                day = detected.Value;
                return true;
            }
        }

        return false;
    }

    private static IsoDayOfWeek? DetectDayInText(string text, out string remaining)
    {
        (string Pattern, IsoDayOfWeek Day)[] days =
        {
            ("pazartesi", IsoDayOfWeek.Monday),
            ("pzt", IsoDayOfWeek.Monday),
            ("monday", IsoDayOfWeek.Monday),
            ("salı", IsoDayOfWeek.Tuesday),
            ("sali", IsoDayOfWeek.Tuesday),
            ("sal", IsoDayOfWeek.Tuesday),
            ("tuesday", IsoDayOfWeek.Tuesday),
            ("çarşamba", IsoDayOfWeek.Wednesday),
            ("carsamba", IsoDayOfWeek.Wednesday),
            ("çar", IsoDayOfWeek.Wednesday),
            ("car", IsoDayOfWeek.Wednesday),
            ("wednesday", IsoDayOfWeek.Wednesday),
            ("perşembe", IsoDayOfWeek.Thursday),
            ("persembe", IsoDayOfWeek.Thursday),
            ("per", IsoDayOfWeek.Thursday),
            ("thursday", IsoDayOfWeek.Thursday),
            ("cumartesi", IsoDayOfWeek.Saturday),
            ("cmt", IsoDayOfWeek.Saturday),
            ("saturday", IsoDayOfWeek.Saturday),
            ("cuma", IsoDayOfWeek.Friday),
            ("cum", IsoDayOfWeek.Friday),
            ("friday", IsoDayOfWeek.Friday),
            ("pazar", IsoDayOfWeek.Sunday),
            ("paz", IsoDayOfWeek.Sunday),
            ("sunday", IsoDayOfWeek.Sunday)
        };

        foreach (var (pattern, day) in days)
        {
            var match = Regex.Match(text, $@"\b{pattern}\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
            if (match.Success)
            {
                remaining = (text[..match.Index] + " " + text[(match.Index + match.Length)..]).Trim(' ', ':', '-', '|', ',');
                return day;
            }
        }

        remaining = text;
        return null;
    }

    private static bool TryParseTime(string? raw, out TimeOnly time)
    {
        time = default;
        if (string.IsNullOrWhiteSpace(raw))
        {
            return false;
        }

        string normalized = raw.Trim().Replace('.', ':');
        return TimeOnly.TryParseExact(normalized, new[] { "HH:mm", "H:mm", "HH:mm:ss" }, CultureInfo.InvariantCulture, DateTimeStyles.None, out time);
    }

    private static string? TrimOrNull(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

    private static string ToTurkishDay(IsoDayOfWeek day) => day switch
    {
        IsoDayOfWeek.Monday => "Pazartesi",
        IsoDayOfWeek.Tuesday => "Salı",
        IsoDayOfWeek.Wednesday => "Çarşamba",
        IsoDayOfWeek.Thursday => "Perşembe",
        IsoDayOfWeek.Friday => "Cuma",
        IsoDayOfWeek.Saturday => "Cumartesi",
        IsoDayOfWeek.Sunday => "Pazar",
        _ => "-"
    };

    [GeneratedRegex(@"(\d{1,2}[:.]\d{2})\s*[-–—]\s*(\d{1,2}[:.]\d{2})")]
    private static partial Regex TimeRangeRegex();

    [GeneratedRegex(@"\b[A-Za-z]{2,5}\s?\d{3,4}\b")]
    private static partial Regex CourseCodeRegex();

    private sealed record AcademicSnapshot(
        AiAcademicContextDto Context,
        IReadOnlyList<CourseSummaryDto> Courses,
        IReadOnlyList<ScheduleSlotDto> TodaySlots,
        ScheduleSlotDto? NextTodaySlot,
        IReadOnlyList<ExamDto> UpcomingExams,
        IReadOnlyList<AssignmentDto> PendingAssignments,
        IReadOnlyList<PendingAttendanceItemDto> PendingAttendances,
        string PromptText);
}
