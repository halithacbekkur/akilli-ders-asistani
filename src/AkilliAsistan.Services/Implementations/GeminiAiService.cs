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
            Emoji kullanma; sade, temiz ve akıcı Türkçe kullan.
            Kullanıcı kendi dersleri, haftalık programı, devamsızlık hakları, sınavları veya ödevleri hakkında soru sorarsa ya da ekleme/güncelleme/silme işlemi isterse aşağıdaki güncel verileri ve tanımlı araçları (function calling) kullan; sorulmadıkça bu verilerden bahsetmene gerek yok.
            Önemli güvenlik kuralı: Ekleme ve güncelleme işlemlerini kullanıcı istediğinde doğrudan araçları çağırarak yap ve sonucu kısa/net özetle. Ancak herhangi bir SİLME işleminde (delete_*) kullanıcı ilgili kaydı silmeyi bu sohbette açıkça onaylamadıysa kesinlikle confirmed=true gönderme; önce hangi kaydın silineceğini belirtip kullanıcıdan onay iste, kullanıcı onayladığında confirmed=true ile sil.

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
            var (reply, dataMutated, actions) = await RunChatWithToolsAsync(
                userId, systemPrompt, contents, localNow, cancellationToken);

            if (string.IsNullOrWhiteSpace(reply))
            {
                if (actions.Count > 0)
                {
                    return new AiAdvisorResponse(
                        $"İşlem tamamlandı: {string.Join("; ", actions)}.",
                        "Akıllı Asistan",
                        UsedLiveGemini: true,
                        DataMutated: dataMutated,
                        ExecutedActions: actions,
                        Context: dataMutated ? null : snapshot.Context);
                }

                reply = BuildLocalAdvisorReply(cleanQuestion, snapshot, localNow);
                return new AiAdvisorResponse(reply, "Akıllı Asistan", UsedLiveGemini: false, Context: snapshot.Context);
            }

            return new AiAdvisorResponse(
                reply.Trim(),
                "Akıllı Asistan",
                UsedLiveGemini: true,
                DataMutated: dataMutated,
                ExecutedActions: actions.Count > 0 ? actions : null,
                Context: dataMutated ? null : snapshot.Context);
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
        string body = await CallGeminiRawAsync(systemInstruction, contents, expectJson, tools: null, cancellationToken);
        return ExtractCandidateText(body);
    }

    private async Task<string> CallGeminiRawAsync(
        string systemInstruction,
        IReadOnlyList<object> contents,
        bool expectJson,
        object? tools,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(_apiKey))
        {
            throw new InvalidOperationException("Gemini API anahtarı yapılandırılmamış.");
        }

        string[] candidateModels = new[] { _modelName, "gemini-flash-lite-latest", "gemini-3.5-flash-lite", "gemini-3.6-flash", "gemini-3.8-flash" }
            .Where(m => !string.IsNullOrWhiteSpace(m))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        int lastStatus = 0;
        string lastBody = string.Empty;

        foreach (string model in candidateModels)
        {
            (bool success, int statusCode, string body) = await SendGenerateContentAsync(
                model, systemInstruction, contents, expectJson, tools, cancellationToken);

            if (success)
            {
                return body;
            }

            lastStatus = statusCode;
            lastBody = body;

            if (statusCode is not (429 or 503 or 404))
            {
                break;
            }
        }

        string errMsg = ExtractApiErrorMessage(lastBody) ?? $"HTTP {lastStatus}";
        throw new InvalidOperationException(errMsg);
    }

    private async Task<(bool Success, int StatusCode, string Body)> SendGenerateContentAsync(
        string modelName,
        string systemInstruction,
        IReadOnlyList<object> contents,
        bool expectJson,
        object? tools,
        CancellationToken cancellationToken)
    {
        string url = $"https://generativelanguage.googleapis.com/v1beta/models/{Uri.EscapeDataString(modelName)}:generateContent";

        var payloadDict = new Dictionary<string, object>
        {
            ["system_instruction"] = new { parts = new object[] { new { text = systemInstruction } } },
            ["contents"] = contents
        };

        if (expectJson)
        {
            payloadDict["generation_config"] = new { response_mime_type = "application/json" };
        }
        else if ((modelName.Contains("gemini-3.8", StringComparison.OrdinalIgnoreCase) ||
                  modelName.Contains("gemini-3.6", StringComparison.OrdinalIgnoreCase) ||
                  modelName.Contains("gemini-4", StringComparison.OrdinalIgnoreCase)) &&
                 !modelName.Contains("lite", StringComparison.OrdinalIgnoreCase))
        {
            payloadDict["generation_config"] = new
            {
                thinking_config = new { thinking_level = "LOW" }
            };
        }

        if (tools is not null)
        {
            payloadDict["tools"] = tools;
        }

        string jsonBody = JsonSerializer.Serialize(payloadDict);
        using var request = new HttpRequestMessage(HttpMethod.Post, url);
        request.Headers.Add("x-goog-api-key", _apiKey);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        request.Content = new StringContent(jsonBody, Encoding.UTF8, "application/json");

        using var response = await _httpClient.SendAsync(request, cancellationToken);
        string responseText = await response.Content.ReadAsStringAsync(cancellationToken);
        return (response.IsSuccessStatusCode, (int)response.StatusCode, responseText);
    }

    private async Task<(string Reply, bool DataMutated, List<string> Actions)> RunChatWithToolsAsync(
        int userId,
        string systemPrompt,
        List<object> contents,
        DateTime localNow,
        CancellationToken cancellationToken)
    {
        object tools = new object[]
        {
            new { function_declarations = BuildToolDeclarations() }
        };

        bool dataMutated = false;
        var executedActions = new List<string>();
        const int maxToolRounds = 5;

        for (int round = 0; round <= maxToolRounds; round++)
        {
            string rawResponse = await CallGeminiRawAsync(
                systemPrompt,
                contents,
                expectJson: false,
                tools: round < maxToolRounds ? tools : null,
                cancellationToken);

            using var doc = JsonDocument.Parse(rawResponse);
            if (!doc.RootElement.TryGetProperty("candidates", out var candidates) ||
                candidates.ValueKind != JsonValueKind.Array ||
                candidates.GetArrayLength() == 0 ||
                !candidates[0].TryGetProperty("content", out var modelContent) ||
                !modelContent.TryGetProperty("parts", out var parts) ||
                parts.ValueKind != JsonValueKind.Array)
            {
                return (string.Empty, dataMutated, executedActions);
            }

            var functionCalls = new List<(string Name, JsonElement Args)>();
            foreach (var part in parts.EnumerateArray())
            {
                if (part.TryGetProperty("functionCall", out var fc) &&
                    fc.TryGetProperty("name", out var nameProp) &&
                    !string.IsNullOrWhiteSpace(nameProp.GetString()))
                {
                    JsonElement args = fc.TryGetProperty("args", out var argsProp)
                        ? argsProp.Clone()
                        : default;
                    functionCalls.Add((nameProp.GetString()!, args));
                }
            }

            if (functionCalls.Count == 0 || round == maxToolRounds)
            {
                string finalText = ExtractCandidateText(rawResponse);
                return (finalText, dataMutated, executedActions);
            }

            // Gemini 3.x requires preserving the exact model content (including thoughtSignature)
            contents.Add(modelContent.Clone());

            var responseParts = new List<object>();
            foreach (var (name, args) in functionCalls)
            {
                var (toolResult, mutated, actionSummary) = await ExecuteToolAsync(
                    userId, name, args, localNow, cancellationToken);

                if (mutated)
                {
                    dataMutated = true;
                }

                if (!string.IsNullOrWhiteSpace(actionSummary))
                {
                    executedActions.Add(actionSummary);
                }

                responseParts.Add(new
                {
                    functionResponse = new
                    {
                        name,
                        response = toolResult
                    }
                });
            }

            contents.Add(new
            {
                role = "user",
                parts = responseParts
            });
        }

        return (string.Empty, dataMutated, executedActions);
    }

    private static object[] BuildToolDeclarations() =>
    [
        new
        {
            name = "create_course",
            description = "Kullanıcının hesabına yeni bir ders ekler.",
            parameters = new
            {
                type = "OBJECT",
                properties = new Dictionary<string, object>
                {
                    ["name"] = new { type = "STRING", description = "Dersin adı (ör. Nesne Tabanlı Programlama)." },
                    ["code"] = new { type = "STRING", description = "Opsiyonel ders kodu (ör. BMT204)." },
                    ["instructor"] = new { type = "STRING", description = "Opsiyonel öğretim üyesi adı." },
                    ["max_absence_percent"] = new { type = "INTEGER", description = "Devamsızlık sınır yüzdesi (varsayılan 30)." },
                    ["total_sessions"] = new { type = "INTEGER", description = "Dönemlik toplam oturum sayısı (varsayılan 14)." }
                },
                required = new[] { "name" }
            }
        },
        new
        {
            name = "update_course",
            description = "Mevcut bir dersin adını, kodunu, hocasını, devamsızlık sınır yüzdesini veya toplam oturum sayısını günceller.",
            parameters = new
            {
                type = "OBJECT",
                properties = new Dictionary<string, object>
                {
                    ["course_id"] = new { type = "INTEGER", description = "Güncellenecek dersin CourseId değeri." },
                    ["name"] = new { type = "STRING", description = "Yeni ders adı (boş bırakılırsa mevcut kalır)." },
                    ["code"] = new { type = "STRING", description = "Yeni ders kodu." },
                    ["instructor"] = new { type = "STRING", description = "Yeni öğretim üyesi." },
                    ["max_absence_percent"] = new { type = "INTEGER", description = "Yeni devamsızlık sınır yüzdesi." },
                    ["total_sessions"] = new { type = "INTEGER", description = "Yeni toplam oturum sayısı." }
                },
                required = new[] { "course_id" }
            }
        },
        new
        {
            name = "delete_course",
            description = "Bir dersi ve bağlı kayıtlarını siler. Kullanıcı bu sohbette açıkça onay vermediyse confirmed=false gönderilmelidir.",
            parameters = new
            {
                type = "OBJECT",
                properties = new Dictionary<string, object>
                {
                    ["course_id"] = new { type = "INTEGER", description = "Silinecek dersin CourseId değeri." },
                    ["confirmed"] = new { type = "BOOLEAN", description = "Kullanıcı silmeyi açıkça onayladıysa true, aksi halde false." }
                },
                required = new[] { "course_id", "confirmed" }
            }
        },
        new
        {
            name = "create_schedule_slot",
            description = "Haftalık ders programına yeni bir ders oturumu ekler.",
            parameters = new
            {
                type = "OBJECT",
                properties = new Dictionary<string, object>
                {
                    ["course_id"] = new { type = "INTEGER", description = "Dersin CourseId değeri." },
                    ["day_of_week"] = new { type = "INTEGER", description = "Haftanın günü: 1=Pazartesi, 2=Salı, 3=Çarşamba, 4=Perşembe, 5=Cuma, 6=Cumartesi, 7=Pazar." },
                    ["start_time"] = new { type = "STRING", description = "Başlangıç saati (HH:mm, ör. 09:00)." },
                    ["end_time"] = new { type = "STRING", description = "Bitiş saati (HH:mm, ör. 11:00)." },
                    ["classroom"] = new { type = "STRING", description = "Opsiyonel derslik/salon (ör. B-204)." },
                    ["reminder_minutes_before"] = new { type = "INTEGER", description = "Opsiyonel dersten kaç dakika önce hatırlatılsın." }
                },
                required = new[] { "course_id", "day_of_week", "start_time", "end_time" }
            }
        },
        new
        {
            name = "delete_schedule_slot",
            description = "Haftalık programdan bir oturumu siler. Kullanıcı açıkça onay vermediyse confirmed=false gönderilmelidir.",
            parameters = new
            {
                type = "OBJECT",
                properties = new Dictionary<string, object>
                {
                    ["slot_id"] = new { type = "INTEGER", description = "Silinecek program oturumunun SlotId değeri." },
                    ["confirmed"] = new { type = "BOOLEAN", description = "Kullanıcı silmeyi açıkça onayladıysa true, aksi halde false." }
                },
                required = new[] { "slot_id", "confirmed" }
            }
        },
        new
        {
            name = "record_attendance",
            description = "Bir ders için yoklama/devamsızlık kaydı oluşturur veya günceller.",
            parameters = new
            {
                type = "OBJECT",
                properties = new Dictionary<string, object>
                {
                    ["course_id"] = new { type = "INTEGER", description = "Dersin CourseId değeri." },
                    ["session_date"] = new { type = "STRING", description = "Oturum tarihi (yyyy-MM-dd, ör. 2026-12-12)." },
                    ["status"] = new { type = "STRING", description = "Yoklama durumu: 'attended' (Katıldı), 'absent' (Katılmadı/Devamsız) veya 'exempt' (İzinli/İptal)." },
                    ["schedule_slot_id"] = new { type = "INTEGER", description = "Opsiyonel ilgili haftalık program SlotId değeri." },
                    ["note"] = new { type = "STRING", description = "Opsiyonel yoklama notu." }
                },
                required = new[] { "course_id", "session_date", "status" }
            }
        },
        new
        {
            name = "delete_attendance",
            description = "Bir yoklama kaydını siler. Kullanıcı açıkça onay vermediyse confirmed=false gönderilmelidir.",
            parameters = new
            {
                type = "OBJECT",
                properties = new Dictionary<string, object>
                {
                    ["record_id"] = new { type = "INTEGER", description = "Silinecek yoklama kaydının RecordId değeri." },
                    ["confirmed"] = new { type = "BOOLEAN", description = "Kullanıcı silmeyi açıkça onayladıysa true, aksi halde false." }
                },
                required = new[] { "record_id", "confirmed" }
            }
        },
        new
        {
            name = "create_exam",
            description = "Yeni bir sınav kaydı ekler.",
            parameters = new
            {
                type = "OBJECT",
                properties = new Dictionary<string, object>
                {
                    ["title"] = new { type = "STRING", description = "Sınav başlığı (ör. Vize, Final)." },
                    ["exam_date"] = new { type = "STRING", description = "Sınav tarihi ve saati (yyyy-MM-dd HH:mm)." },
                    ["course_id"] = new { type = "INTEGER", description = "Opsiyonel ilgili dersin CourseId değeri." },
                    ["location"] = new { type = "STRING", description = "Opsiyonel sınav salonu/derslik." },
                    ["notes"] = new { type = "STRING", description = "Opsiyonel sınav notları." }
                },
                required = new[] { "title", "exam_date" }
            }
        },
        new
        {
            name = "update_exam",
            description = "Mevcut bir sınavı günceller.",
            parameters = new
            {
                type = "OBJECT",
                properties = new Dictionary<string, object>
                {
                    ["exam_id"] = new { type = "INTEGER", description = "Güncellenecek sınavın ExamId değeri." },
                    ["title"] = new { type = "STRING", description = "Yeni sınav başlığı." },
                    ["exam_date"] = new { type = "STRING", description = "Yeni sınav tarih/saati (yyyy-MM-dd HH:mm)." },
                    ["course_id"] = new { type = "INTEGER", description = "Opsiyonel ders CourseId değeri." },
                    ["location"] = new { type = "STRING", description = "Yeni sınav salonu." },
                    ["notes"] = new { type = "STRING", description = "Yeni notlar." }
                },
                required = new[] { "exam_id" }
            }
        },
        new
        {
            name = "delete_exam",
            description = "Bir sınav kaydını siler. Kullanıcı açıkça onay vermediyse confirmed=false gönderilmelidir.",
            parameters = new
            {
                type = "OBJECT",
                properties = new Dictionary<string, object>
                {
                    ["exam_id"] = new { type = "INTEGER", description = "Silinecek sınavın ExamId değeri." },
                    ["confirmed"] = new { type = "BOOLEAN", description = "Kullanıcı silmeyi açıkça onayladıysa true, aksi halde false." }
                },
                required = new[] { "exam_id", "confirmed" }
            }
        },
        new
        {
            name = "create_assignment",
            description = "Yeni bir ödev veya teslim görevi ekler.",
            parameters = new
            {
                type = "OBJECT",
                properties = new Dictionary<string, object>
                {
                    ["title"] = new { type = "STRING", description = "Ödev başlığı." },
                    ["due_date"] = new { type = "STRING", description = "Son teslim tarihi ve saati (yyyy-MM-dd HH:mm)." },
                    ["course_id"] = new { type = "INTEGER", description = "Opsiyonel ilgili dersin CourseId değeri." },
                    ["description"] = new { type = "STRING", description = "Opsiyonel ödev açıklaması." }
                },
                required = new[] { "title", "due_date" }
            }
        },
        new
        {
            name = "toggle_assignment_completed",
            description = "Bir ödevin tamamlandı/bekliyor durumunu değiştirir.",
            parameters = new
            {
                type = "OBJECT",
                properties = new Dictionary<string, object>
                {
                    ["assignment_id"] = new { type = "INTEGER", description = "Ödevin AssignmentId değeri." }
                },
                required = new[] { "assignment_id" }
            }
        },
        new
        {
            name = "delete_assignment",
            description = "Bir ödev kaydını siler. Kullanıcı açıkça onay vermediyse confirmed=false gönderilmelidir.",
            parameters = new
            {
                type = "OBJECT",
                properties = new Dictionary<string, object>
                {
                    ["assignment_id"] = new { type = "INTEGER", description = "Silinecek ödevin AssignmentId değeri." },
                    ["confirmed"] = new { type = "BOOLEAN", description = "Kullanıcı silmeyi açıkça onayladıysa true, aksi halde false." }
                },
                required = new[] { "assignment_id", "confirmed" }
            }
        }
    ];

    private async Task<(object Result, bool Mutated, string? ActionSummary)> ExecuteToolAsync(
        int userId,
        string toolName,
        JsonElement args,
        DateTime localNow,
        CancellationToken ct)
    {
        try
        {
            switch (toolName)
            {
                case "create_course":
                {
                    string name = GetStringArg(args, "name") ?? throw new ValidationException("Ders adı gerekli.");
                    string? code = GetStringArg(args, "code");
                    string? instructor = GetStringArg(args, "instructor");
                    short maxPercent = (short)(GetIntArg(args, "max_absence_percent") ?? 30);
                    short totalSessions = (short)(GetIntArg(args, "total_sessions") ?? 14);
                    var created = await _courseService.CreateAsync(
                        userId, new CreateCourseRequest(name, code, instructor, maxPercent, totalSessions), ct);
                    return (
                        new { ok = true, course_id = created.Id, name = created.Name, code = created.Code, max_allowed_absences = created.Stats.MaxAllowedAbsences },
                        true,
                        $"Ders eklendi: {created.Name}");
                }

                case "update_course":
                {
                    int courseId = GetIntArg(args, "course_id") ?? throw new ValidationException("course_id gerekli.");
                    var existing = await _courseService.GetByIdAsync(userId, courseId, ct);
                    string name = GetStringArg(args, "name") ?? existing.Name;
                    string? code = HasArg(args, "code") ? GetStringArg(args, "code") : existing.Code;
                    string? instructor = HasArg(args, "instructor") ? GetStringArg(args, "instructor") : existing.Instructor;
                    short maxPercent = (short)(GetIntArg(args, "max_absence_percent") ?? existing.MaxAbsencePercent);
                    short totalSessions = (short)(GetIntArg(args, "total_sessions") ?? existing.TotalSessions);
                    var updated = await _courseService.UpdateAsync(
                        userId, new UpdateCourseRequest(courseId, name, code, instructor, maxPercent, totalSessions), ct);
                    return (
                        new { ok = true, course_id = updated.Id, name = updated.Name, max_allowed_absences = updated.Stats.MaxAllowedAbsences },
                        true,
                        $"Ders güncellendi: {updated.Name}");
                }

                case "delete_course":
                {
                    int courseId = GetIntArg(args, "course_id") ?? throw new ValidationException("course_id gerekli.");
                    bool confirmed = GetBoolArg(args, "confirmed");
                    var existing = await _courseService.GetByIdAsync(userId, courseId, ct);
                    if (!confirmed)
                    {
                        return (
                            new
                            {
                                ok = false,
                                confirmation_required = true,
                                message = $"'{existing.Name}' dersini (ve bağlı program/yoklama kayıtlarını) silmek için kullanıcıdan açık onay al. Kullanıcı onayladığında confirmed=true ile tekrar çağır."
                            },
                            false,
                            null);
                    }

                    await _courseService.DeleteAsync(userId, courseId, ct);
                    return (new { ok = true, deleted_course = existing.Name }, true, $"Ders silindi: {existing.Name}");
                }

                case "create_schedule_slot":
                {
                    int courseId = GetIntArg(args, "course_id") ?? throw new ValidationException("course_id gerekli.");
                    int dayInt = GetIntArg(args, "day_of_week") ?? throw new ValidationException("day_of_week (1-7) gerekli.");
                    if (dayInt < 1 || dayInt > 7)
                    {
                        throw new ValidationException("day_of_week 1 (Pazartesi) ile 7 (Pazar) arasında olmalıdır.");
                    }

                    var startTime = ParseTimeOnlyArg(args, "start_time");
                    var endTime = ParseTimeOnlyArg(args, "end_time");
                    string? classroom = GetStringArg(args, "classroom");
                    int? reminder = GetIntArg(args, "reminder_minutes_before");
                    var created = await _scheduleService.CreateAsync(
                        userId,
                        new CreateScheduleSlotRequest(courseId, (IsoDayOfWeek)dayInt, startTime, endTime, classroom, reminder),
                        ct);
                    return (
                        new { ok = true, slot_id = created.Id, course = created.CourseName, day = FormatDayTr(created.DayOfWeek), time = $"{created.StartTime:HH\\:mm}-{created.EndTime:HH\\:mm}", classroom = created.Classroom },
                        true,
                        $"Program eklendi: {created.CourseName} ({FormatDayTr(created.DayOfWeek)} {created.StartTime:HH\\:mm}-{created.EndTime:HH\\:mm})");
                }

                case "delete_schedule_slot":
                {
                    int slotId = GetIntArg(args, "slot_id") ?? throw new ValidationException("slot_id gerekli.");
                    bool confirmed = GetBoolArg(args, "confirmed");
                    if (!confirmed)
                    {
                        return (
                            new
                            {
                                ok = false,
                                confirmation_required = true,
                                message = $"SlotId={slotId} program oturumunu silmek için kullanıcıdan açık onay al. Onayladığında confirmed=true ile tekrar çağır."
                            },
                            false,
                            null);
                    }

                    await _scheduleService.DeleteAsync(userId, slotId, ct);
                    return (new { ok = true, deleted_slot_id = slotId }, true, $"Program oturumu silindi (#{slotId})");
                }

                case "record_attendance":
                {
                    int courseId = GetIntArg(args, "course_id") ?? throw new ValidationException("course_id gerekli.");
                    var sessionDate = ParseDateOnlyArg(args, "session_date", localNow);
                    var status = ParseAttendanceStatusArg(args, "status");
                    int? slotId = GetIntArg(args, "schedule_slot_id");
                    string? note = GetStringArg(args, "note");
                    var rec = await _attendanceService.RecordOrUpdateAsync(
                        userId,
                        new RecordAttendanceRequest(courseId, slotId, sessionDate, status, note),
                        ct);
                    return (
                        new { ok = true, record_id = rec.Id, course = rec.CourseName, date = rec.SessionDate.ToString("yyyy-MM-dd"), status = rec.Status.ToString() },
                        true,
                        $"Yoklama kaydedildi: {rec.CourseName} ({rec.SessionDate:dd.MM.yyyy})");
                }

                case "delete_attendance":
                {
                    int recordId = GetIntArg(args, "record_id") ?? throw new ValidationException("record_id gerekli.");
                    bool confirmed = GetBoolArg(args, "confirmed");
                    if (!confirmed)
                    {
                        return (
                            new
                            {
                                ok = false,
                                confirmation_required = true,
                                message = $"RecordId={recordId} yoklama kaydını silmek için kullanıcıdan açık onay al. Onayladığında confirmed=true ile tekrar çağır."
                            },
                            false,
                            null);
                    }

                    await _attendanceService.DeleteAsync(userId, recordId, ct);
                    return (new { ok = true, deleted_record_id = recordId }, true, $"Yoklama kaydı silindi (#{recordId})");
                }

                case "create_exam":
                {
                    string title = GetStringArg(args, "title") ?? throw new ValidationException("Sınav başlığı gerekli.");
                    var examDate = ParseDateTimeArg(args, "exam_date");
                    int? courseId = GetIntArg(args, "course_id");
                    string? location = GetStringArg(args, "location");
                    string? notes = GetStringArg(args, "notes");
                    var created = await _examService.CreateAsync(
                        userId, new CreateExamRequest(courseId, title, examDate, location, notes), ct);
                    return (
                        new { ok = true, exam_id = created.Id, title = created.Title, date = created.ExamDate.ToString("yyyy-MM-dd HH:mm"), location = created.Location },
                        true,
                        $"Sınav eklendi: {created.Title}");
                }

                case "update_exam":
                {
                    int examId = GetIntArg(args, "exam_id") ?? throw new ValidationException("exam_id gerekli.");
                    var exams = await _examService.GetAllForUserAsync(userId, ct);
                    var existing = exams.FirstOrDefault(e => e.Id == examId)
                        ?? throw new NotFoundException("Güncellenecek sınav bulunamadı.");
                    string title = GetStringArg(args, "title") ?? existing.Title;
                    var examDate = HasArg(args, "exam_date") ? ParseDateTimeArg(args, "exam_date") : existing.ExamDate;
                    int? courseId = HasArg(args, "course_id") ? GetIntArg(args, "course_id") : existing.CourseId;
                    string? location = HasArg(args, "location") ? GetStringArg(args, "location") : existing.Location;
                    string? notes = HasArg(args, "notes") ? GetStringArg(args, "notes") : existing.Notes;
                    var updated = await _examService.UpdateAsync(
                        userId, new UpdateExamRequest(examId, courseId, title, examDate, location, notes), ct);
                    return (
                        new { ok = true, exam_id = updated.Id, title = updated.Title, date = updated.ExamDate.ToString("yyyy-MM-dd HH:mm") },
                        true,
                        $"Sınav güncellendi: {updated.Title}");
                }

                case "delete_exam":
                {
                    int examId = GetIntArg(args, "exam_id") ?? throw new ValidationException("exam_id gerekli.");
                    bool confirmed = GetBoolArg(args, "confirmed");
                    var exams = await _examService.GetAllForUserAsync(userId, ct);
                    var existing = exams.FirstOrDefault(e => e.Id == examId)
                        ?? throw new NotFoundException("Silinecek sınav bulunamadı.");
                    if (!confirmed)
                    {
                        return (
                            new
                            {
                                ok = false,
                                confirmation_required = true,
                                message = $"'{existing.Title}' ({existing.ExamDate:dd.MM.yyyy HH:mm}) sınavını silmek için kullanıcıdan açık onay al. Onayladığında confirmed=true ile tekrar çağır."
                            },
                            false,
                            null);
                    }

                    await _examService.DeleteAsync(userId, examId, ct);
                    return (new { ok = true, deleted_exam = existing.Title }, true, $"Sınav silindi: {existing.Title}");
                }

                case "create_assignment":
                {
                    string title = GetStringArg(args, "title") ?? throw new ValidationException("Ödev başlığı gerekli.");
                    var dueDate = ParseDateTimeArg(args, "due_date");
                    int? courseId = GetIntArg(args, "course_id");
                    string? description = GetStringArg(args, "description");
                    var created = await _assignmentService.CreateAsync(
                        userId, new CreateAssignmentRequest(courseId, title, description, dueDate), ct);
                    return (
                        new { ok = true, assignment_id = created.Id, title = created.Title, due_date = created.DueDate.ToString("yyyy-MM-dd HH:mm") },
                        true,
                        $"Ödev eklendi: {created.Title}");
                }

                case "toggle_assignment_completed":
                {
                    int assignmentId = GetIntArg(args, "assignment_id") ?? throw new ValidationException("assignment_id gerekli.");
                    var updated = await _assignmentService.ToggleCompleteAsync(userId, assignmentId, ct);
                    string stateText = updated.IsCompleted ? "Tamamlandı" : "Bekliyor";
                    return (
                        new { ok = true, assignment_id = updated.Id, title = updated.Title, is_completed = updated.IsCompleted },
                        true,
                        $"Ödev güncellendi: {updated.Title} ({stateText})");
                }

                case "delete_assignment":
                {
                    int assignmentId = GetIntArg(args, "assignment_id") ?? throw new ValidationException("assignment_id gerekli.");
                    bool confirmed = GetBoolArg(args, "confirmed");
                    var assignments = await _assignmentService.GetAllForUserAsync(userId, ct);
                    var existing = assignments.FirstOrDefault(a => a.Id == assignmentId)
                        ?? throw new NotFoundException("Silinecek ödev bulunamadı.");
                    if (!confirmed)
                    {
                        return (
                            new
                            {
                                ok = false,
                                confirmation_required = true,
                                message = $"'{existing.Title}' ödevini silmek için kullanıcıdan açık onay al. Onayladığında confirmed=true ile tekrar çağır."
                            },
                            false,
                            null);
                    }

                    await _assignmentService.DeleteAsync(userId, assignmentId, ct);
                    return (new { ok = true, deleted_assignment = existing.Title }, true, $"Ödev silindi: {existing.Title}");
                }

                default:
                    return (new { ok = false, error = $"Tanımsız araç: {toolName}" }, false, null);
            }
        }
        catch (Exception ex) when (ex is DomainException or FormatException or ArgumentException)
        {
            return (new { ok = false, error = ex.Message }, false, null);
        }
    }

    private static bool HasArg(JsonElement args, string name) =>
        args.ValueKind == JsonValueKind.Object && args.TryGetProperty(name, out var prop) && prop.ValueKind != JsonValueKind.Null;

    private static string? GetStringArg(JsonElement args, string name)
    {
        if (args.ValueKind != JsonValueKind.Object || !args.TryGetProperty(name, out var prop) || prop.ValueKind == JsonValueKind.Null)
        {
            return null;
        }

        string? raw = prop.ValueKind == JsonValueKind.String ? prop.GetString() : prop.ToString();
        return string.IsNullOrWhiteSpace(raw) ? null : raw.Trim();
    }

    private static int? GetIntArg(JsonElement args, string name)
    {
        if (args.ValueKind != JsonValueKind.Object || !args.TryGetProperty(name, out var prop) || prop.ValueKind == JsonValueKind.Null)
        {
            return null;
        }

        if (prop.ValueKind == JsonValueKind.Number && prop.TryGetInt32(out int intVal))
        {
            return intVal;
        }

        if (prop.ValueKind == JsonValueKind.Number && prop.TryGetDouble(out double dblVal))
        {
            return (int)Math.Round(dblVal);
        }

        return int.TryParse(prop.ToString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed)
            ? parsed
            : null;
    }

    private static bool GetBoolArg(JsonElement args, string name)
    {
        if (args.ValueKind != JsonValueKind.Object || !args.TryGetProperty(name, out var prop))
        {
            return false;
        }

        if (prop.ValueKind == JsonValueKind.True) return true;
        if (prop.ValueKind == JsonValueKind.False) return false;
        return bool.TryParse(prop.ToString(), out bool parsed) && parsed;
    }

    private static TimeOnly ParseTimeOnlyArg(JsonElement args, string name)
    {
        string raw = GetStringArg(args, name) ?? throw new ValidationException($"{name} saati gerekli (HH:mm).");
        if (TimeOnly.TryParseExact(raw, ["H:mm", "HH:mm", "H:mm:ss", "HH:mm:ss"], CultureInfo.InvariantCulture, DateTimeStyles.None, out var t))
        {
            return t;
        }

        throw new ValidationException($"Geçersiz saat biçimi ({name}): '{raw}'. Örnek: 09:00");
    }

    private static DateOnly ParseDateOnlyArg(JsonElement args, string name, DateTime localNow)
    {
        string? raw = GetStringArg(args, name);
        if (string.IsNullOrWhiteSpace(raw))
        {
            return DateOnly.FromDateTime(localNow);
        }

        if (DateOnly.TryParseExact(raw, ["yyyy-MM-dd", "dd.MM.yyyy", "dd/MM/yyyy"], CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ||
            DateOnly.TryParse(raw, CultureInfo.InvariantCulture, out d))
        {
            return d;
        }

        throw new ValidationException($"Geçersiz tarih biçimi ({name}): '{raw}'. Örnek: 2026-12-12");
    }

    private static DateTime ParseDateTimeArg(JsonElement args, string name)
    {
        string raw = GetStringArg(args, name) ?? throw new ValidationException($"{name} tarih/saati gerekli.");
        string[] formats =
        [
            "yyyy-MM-dd HH:mm",
            "yyyy-MM-ddTHH:mm",
            "yyyy-MM-dd HH:mm:ss",
            "yyyy-MM-ddTHH:mm:ss",
            "dd.MM.yyyy HH:mm",
            "yyyy-MM-dd"
        ];
        if (DateTime.TryParseExact(raw, formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt) ||
            DateTime.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.None, out dt))
        {
            return dt;
        }

        throw new ValidationException($"Geçersiz tarih/saat biçimi ({name}): '{raw}'. Örnek: 2026-12-20 10:00");
    }

    private static AttendanceStatus ParseAttendanceStatusArg(JsonElement args, string name)
    {
        string raw = (GetStringArg(args, name) ?? string.Empty).Trim().ToLowerInvariant();
        return raw switch
        {
            "attended" or "katildi" or "katıldı" or "var" => AttendanceStatus.Attended,
            "absent" or "katilmadi" or "katılmadı" or "yok" or "devamsiz" or "devamsız" => AttendanceStatus.Absent,
            "exempt" or "cancelled" or "izinli" or "iptal" or "cancelledorexempt" => AttendanceStatus.CancelledOrExempt,
            _ => throw new ValidationException($"Geçersiz yoklama durumu: '{raw}'. 'attended', 'absent' veya 'exempt' kullanın.")
        };
    }

    private static string FormatDayTr(IsoDayOfWeek day) => day switch
    {
        IsoDayOfWeek.Monday => "Pazartesi",
        IsoDayOfWeek.Tuesday => "Salı",
        IsoDayOfWeek.Wednesday => "Çarşamba",
        IsoDayOfWeek.Thursday => "Perşembe",
        IsoDayOfWeek.Friday => "Cuma",
        IsoDayOfWeek.Saturday => "Cumartesi",
        IsoDayOfWeek.Sunday => "Pazar",
        _ => day.ToString()
    };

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

        var tr = new CultureInfo("tr-TR");
        static string ShortTitle(string title)
        {
            string clean = title.Split('—', 2, StringSplitOptions.TrimEntries)[0].Trim();
            return clean.Length > 20 ? clean[..18].TrimEnd() + "…" : clean;
        }

        string nearestDeadline = "-";
        var nextExam = upcomingExams.FirstOrDefault();
        var nextAssignment = pendingAssignments.FirstOrDefault();
        if (nextExam is not null && nextAssignment is not null)
        {
            nearestDeadline = nextExam.ExamDate <= nextAssignment.DueDate
                ? $"{nextExam.ExamDate.ToString("dd MMM", tr)} · {ShortTitle(nextExam.Title)}"
                : $"{nextAssignment.DueDate.ToString("dd MMM", tr)} · {ShortTitle(nextAssignment.Title)}";
        }
        else if (nextExam is not null)
        {
            nearestDeadline = $"{nextExam.ExamDate.ToString("dd MMM", tr)} · {ShortTitle(nextExam.Title)}";
        }
        else if (nextAssignment is not null)
        {
            nearestDeadline = $"{nextAssignment.DueDate.ToString("dd MMM", tr)} · {ShortTitle(nextAssignment.Title)}";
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
            sb.AppendLine($"- [CourseId: {c.Id}] {c.Code ?? "-"} {c.Name} (Hoca: {c.Instructor ?? "-"}, Sınır: %{c.MaxAbsencePercent}/{c.TotalSessions} oturum): {c.Stats.AbsentCount}/{c.Stats.MaxAllowedAbsences} devamsızlık, kalan hak {Math.Max(0, c.Stats.RemainingAbsences)}, durum: {c.Stats.RiskLevel}");
        }

        sb.AppendLine("Haftalık Ders Programı:");
        foreach (var s in slots.OrderBy(x => x.DayOfWeek).ThenBy(x => x.StartTime))
        {
            sb.AppendLine($"- [SlotId: {s.Id}] {FormatDayTr(s.DayOfWeek)} {s.StartTime:HH\\:mm}-{s.EndTime:HH\\:mm} · {s.CourseName} (CourseId: {s.CourseId}) @ {s.Classroom ?? "-"}");
        }

        sb.AppendLine("Son Yoklama Kayıtları:");
        foreach (var r in history.OrderByDescending(x => x.SessionDate).Take(10))
        {
            sb.AppendLine($"- [RecordId: {r.Id}] {r.SessionDate:yyyy-MM-dd} · {r.CourseName} (CourseId: {r.CourseId}) · {r.Status}");
        }

        sb.AppendLine("Sınavlar:");
        foreach (var e in exams.OrderBy(x => x.ExamDate).Take(15))
        {
            sb.AppendLine($"- [ExamId: {e.Id}] {e.ExamDate:yyyy-MM-dd HH:mm} · {e.Title} ({e.CourseName ?? "Genel"}) @ {e.Location ?? "-"}");
        }

        sb.AppendLine("Ödevler:");
        foreach (var a in assignments.OrderBy(x => x.IsCompleted).ThenBy(x => x.DueDate).Take(15))
        {
            sb.AppendLine($"- [AssignmentId: {a.Id}] {a.DueDate:yyyy-MM-dd HH:mm} · {a.Title} ({a.CourseName ?? "Genel"}) · {(a.IsCompleted ? "Tamamlandı" : "Bekliyor")}");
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
        var tr = new CultureInfo("tr-TR");
        if (s.PendingAssignments.Count > 0)
        {
            var a = s.PendingAssignments[0];
            sb.AppendLine($"{step++}. İlk yaklaşan ödev: {a.DueDate.ToString("dd MMMM HH:mm", tr)} tarihli '{a.Title}' görevini tamamla.");
        }
        if (s.UpcomingExams.Count > 0)
        {
            var e = s.UpcomingExams[0];
            sb.AppendLine($"{step}. İlk sınav: {e.ExamDate.ToString("dd MMMM HH:mm", tr)} — {e.Title} ({e.CourseName ?? "Genel"}) için hazırlığa öncelik ver.");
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
