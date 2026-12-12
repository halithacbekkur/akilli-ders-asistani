using System.Net;
using System.Text;
using System.Text.Json;
using AkilliAsistan.Core.Enums;
using AkilliAsistan.Core.Models;
using AkilliAsistan.Services.DTOs;
using AkilliAsistan.Services.Implementations;

namespace AkilliAsistan.Tests;

public class AiServiceTests
{
    private sealed class StubHttpMessageHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, string?, HttpResponseMessage> _responder;

        public HttpRequestMessage? LastRequest { get; private set; }
        public string? LastRequestBody { get; private set; }
        public string? CapturedApiKeyHeader { get; private set; }

        public StubHttpMessageHandler(Func<HttpRequestMessage, string?, HttpResponseMessage> responder)
        {
            _responder = responder;
        }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            LastRequest = request;
            CapturedApiKeyHeader = request.Headers.TryGetValues("x-goog-api-key", out var values)
                ? values.FirstOrDefault()
                : null;
            LastRequestBody = request.Content is not null
                ? await request.Content.ReadAsStringAsync(cancellationToken)
                : null;
            return _responder(request, LastRequestBody);
        }
    }

    private static GeminiAiService CreateService(
        Data.Context.AppDbContext db,
        HttpClient httpClient,
        string? apiKey = null)
    {
        var calc = new AbsenceCalculator();
        var courseSvc = new CourseService(db, calc);
        var scheduleSvc = new ScheduleService(db);
        var attendanceSvc = new AttendanceService(db);
        var examSvc = new ExamService(db);
        var assignmentSvc = new AssignmentService(db);
        return new GeminiAiService(courseSvc, scheduleSvc, attendanceSvc, examSvc, assignmentSvc, httpClient, apiKey);
    }

    [Fact]
    public void ParseScheduleJson_ValidAndMarkdownFencedJson_ShouldParseItems()
    {
        string raw = """
            ```json
            [
              {
                "courseName": "Nesne Tabanlı Programlama",
                "courseCode": "BM201",
                "instructor": "Dr. Ahmet Yılmaz",
                "dayOfWeek": 1,
                "startTime": "09:00",
                "endTime": "11:00",
                "classroom": "A-306"
              },
              {
                "courseName": "Veritabanı Yönetim Sistemleri",
                "courseCode": "BM203",
                "dayOfWeek": "Salı",
                "startTime": "10.00",
                "endTime": "12.00",
                "classroom": "Lab-1"
              }
            ]
            ```
            """;

        var items = GeminiAiService.ParseScheduleJson(raw);

        Assert.Equal(2, items.Count);
        Assert.Equal("Nesne Tabanlı Programlama", items[0].CourseName);
        Assert.Equal("BM201", items[0].CourseCode);
        Assert.Equal(IsoDayOfWeek.Monday, items[0].DayOfWeek);
        Assert.Equal(new TimeOnly(9, 0), items[0].StartTime);
        Assert.Equal(new TimeOnly(11, 0), items[0].EndTime);
        Assert.Equal(IsoDayOfWeek.Tuesday, items[1].DayOfWeek);
        Assert.Equal("Lab-1", items[1].Classroom);
    }

    [Fact]
    public void ParseScheduleJson_InvalidTimesOrMissingCourse_ShouldFilterSafely()
    {
        string raw = """
            [
              { "courseName": "", "dayOfWeek": 1, "startTime": "09:00", "endTime": "11:00" },
              { "courseName": "Lineer Cebir", "dayOfWeek": 2, "startTime": "14:00", "endTime": "12:00" },
              { "courseName": "Ayrık Matematik", "dayOfWeek": 9, "startTime": "09:00", "endTime": "11:00" },
              { "courseName": "Veri Yapıları", "dayOfWeek": 3, "startTime": "13:00", "endTime": "15:00" }
            ]
            """;

        var items = GeminiAiService.ParseScheduleJson(raw);

        Assert.Single(items);
        Assert.Equal("Veri Yapıları", items[0].CourseName);
        Assert.Equal(IsoDayOfWeek.Wednesday, items[0].DayOfWeek);
    }

    [Fact]
    public void ParseScheduleTextLocally_TurkishLines_ShouldExtractSlots()
    {
        string text = """
            Pazartesi 09:00-11:00 BM201 Nesne Tabanlı Programlama (A-306)
            Salı 10:00 - 12:00 Veritabanı Yönetim Sistemleri - Lab-1
            """;

        var items = GeminiAiService.ParseScheduleTextLocally(text);

        Assert.Equal(2, items.Count);
        Assert.Equal(IsoDayOfWeek.Monday, items[0].DayOfWeek);
        Assert.Equal("BM201", items[0].CourseCode);
        Assert.Equal("Nesne Tabanlı Programlama", items[0].CourseName);
        Assert.Equal("A-306", items[0].Classroom);

        Assert.Equal(IsoDayOfWeek.Tuesday, items[1].DayOfWeek);
        Assert.Equal("Veritabanı Yönetim Sistemleri", items[1].CourseName);
        Assert.Equal("Lab-1", items[1].Classroom);
    }

    [Fact]
    public async Task GeminiAiService_WithMockHttp_ShouldUseV1BetaHeaderAndNoDeprecatedSamplingParams()
    {
        await using var db = TestDbHelper.CreateInMemoryContext();

        string responsePayload = JsonSerializer.Serialize(new
        {
            candidates = new[]
            {
                new
                {
                    content = new
                    {
                        parts = new[]
                        {
                            new
                            {
                                text = "[{\"courseName\":\"Lineer Cebir\",\"dayOfWeek\":4,\"startTime\":\"13:30\",\"endTime\":\"15:30\",\"classroom\":\"B-105\"}]"
                            }
                        }
                    }
                }
            }
        });

        var handler = new StubHttpMessageHandler((_, _) => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(responsePayload, Encoding.UTF8, "application/json")
        });

        using var httpClient = new HttpClient(handler);
        var service = CreateService(db, httpClient, apiKey: "fake-test-key");

        byte[] sampleBytes = { 137, 80, 78, 71, 13, 10, 26, 10 };
        var parsed = await service.ParseFromImageAsync(sampleBytes, "image/png");

        Assert.NotNull(handler.LastRequest);
        string requestUrl = handler.LastRequest!.RequestUri!.ToString();
        Assert.Contains("/v1beta/models/gemini-3.8-flash:generateContent", requestUrl);
        Assert.DoesNotContain("fake-test-key", requestUrl);
        Assert.Equal("fake-test-key", handler.CapturedApiKeyHeader);

        Assert.NotNull(handler.LastRequestBody);
        Assert.DoesNotContain("\"temperature\"", handler.LastRequestBody);
        Assert.DoesNotContain("\"top_p\"", handler.LastRequestBody);
        Assert.DoesNotContain("\"top_k\"", handler.LastRequestBody);
        Assert.Contains(Convert.ToBase64String(sampleBytes), handler.LastRequestBody);

        Assert.Single(parsed);
        Assert.Equal("Lineer Cebir", parsed[0].CourseName);
        Assert.Equal(IsoDayOfWeek.Thursday, parsed[0].DayOfWeek);
    }

    [Fact]
    public async Task ImportParsedScheduleAsync_ShouldCreateCoursesAndSkipOverlapsGracefully()
    {
        await using var db = TestDbHelper.CreateInMemoryContext();
        var auth = new AuthService(db);
        var user = await auth.RegisterAsync(new RegisterRequest("Test User", "aiimport@firat.edu.tr", "Test1234!", 60));

        using var httpClient = new HttpClient(new StubHttpMessageHandler((_, _) => new HttpResponseMessage(HttpStatusCode.OK)));
        var service = CreateService(db, httpClient);

        var items = new List<ParsedScheduleItem>
        {
            new()
            {
                CourseName = "Nesne Tabanlı Programlama",
                CourseCode = "BM201",
                DayOfWeek = IsoDayOfWeek.Monday,
                StartTime = new TimeOnly(9, 0),
                EndTime = new TimeOnly(11, 0),
                Classroom = "A-306"
            },
            new()
            {
                CourseName = "Çakışan Ders",
                CourseCode = "BM999",
                DayOfWeek = IsoDayOfWeek.Monday,
                StartTime = new TimeOnly(10, 0),
                EndTime = new TimeOnly(12, 0),
                Classroom = "B-101"
            }
        };

        var result = await service.ImportParsedScheduleAsync(user.Id, items);

        Assert.Equal(2, result.CreatedCoursesCount);
        Assert.Equal(1, result.CreatedSlotsCount);
        Assert.Equal(1, result.SkippedConflictsCount);
        Assert.Single(result.Warnings);
    }

    [Fact]
    public async Task AskAsync_WithoutApiKey_ShouldReturnLiveDataFallbackSummary()
    {
        await using var db = TestDbHelper.CreateInMemoryContext();
        var auth = new AuthService(db);
        var user = await auth.RegisterAsync(new RegisterRequest("Halit", "aiadvisor@firat.edu.tr", "Test1234!", 60));

        var calc = new AbsenceCalculator();
        var courseSvc = new CourseService(db, calc);
        var attSvc = new AttendanceService(db);
        var c = await courseSvc.CreateAsync(user.Id, new CreateCourseRequest("Lineer Cebir", "MAT201", null, 30, 14));
        for (int i = 0; i < 5; i++)
        {
            await attSvc.RecordOrUpdateAsync(user.Id, new RecordAttendanceRequest(
                c.Id,
                null,
                new DateOnly(2026, 11, 1 + i),
                AttendanceStatus.Absent,
                null));
        }

        using var httpClient = new HttpClient(new StubHttpMessageHandler((_, _) => new HttpResponseMessage(HttpStatusCode.OK)));
        var service = CreateService(db, httpClient, apiKey: null);

        var res = await service.AskAsync(user.Id, "En riskli dersim hangisi?", Array.Empty<AiChatTurn>(), new DateTime(2026, 12, 12, 16, 0, 0));

        Assert.False(res.UsedLiveGemini);
        Assert.Contains("Lineer Cebir", res.Reply);
        Assert.Contains("5/4", res.Reply);
    }

    [Fact]
    public async Task AskAsync_FunctionCalling_CreateCourse_ShouldMutateDbAndPreserveThoughtSignature()
    {
        await using var db = TestDbHelper.CreateInMemoryContext();
        var auth = new AuthService(db);
        var user = await auth.RegisterAsync(new RegisterRequest("Halit", "aitool1@firat.edu.tr", "Test1234!", 60));

        int callCount = 0;
        var capturedBodies = new List<string>();
        var handler = new StubHttpMessageHandler((_, body) =>
        {
            callCount++;
            capturedBodies.Add(body ?? string.Empty);

            string payload = callCount == 1
                ? """
                  {
                    "candidates": [{
                      "content": {
                        "role": "model",
                        "parts": [{
                          "thoughtSignature": "SIG_TEST_123",
                          "functionCall": {
                            "name": "create_course",
                            "args": { "name": "Fizik I", "code": "FIZ101", "max_absence_percent": 30, "total_sessions": 14 }
                          }
                        }]
                      }
                    }]
                  }
                  """
                : """
                  {
                    "candidates": [{
                      "content": {
                        "role": "model",
                        "parts": [{ "text": "Fizik I (FIZ101) dersini ekledim." }]
                      }
                    }]
                  }
                  """;

            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(payload, Encoding.UTF8, "application/json")
            };
        });

        using var httpClient = new HttpClient(handler);
        var service = CreateService(db, httpClient, apiKey: "fake-test-key");

        var res = await service.AskAsync(
            user.Id,
            "Fizik I dersini FIZ101 koduyla ekle",
            Array.Empty<AiChatTurn>(),
            new DateTime(2026, 12, 12, 19, 0, 0));

        Assert.Equal(2, callCount);
        Assert.True(res.UsedLiveGemini);
        Assert.True(res.DataMutated);
        Assert.Contains("Fizik I", res.Reply);
        Assert.Contains("SIG_TEST_123", capturedBodies[1]);
        Assert.Contains("\"functionResponse\"", capturedBodies[1]);

        var courseSvc = new CourseService(db, new AbsenceCalculator());
        var courses = await courseSvc.GetAllForUserAsync(user.Id);
        Assert.Single(courses);
        Assert.Equal("Fizik I", courses[0].Name);
        Assert.Equal("FIZ101", courses[0].Code);
    }

    [Fact]
    public async Task AskAsync_FunctionCalling_DeleteCourseWithoutConfirmation_ShouldNotDelete()
    {
        await using var db = TestDbHelper.CreateInMemoryContext();
        var auth = new AuthService(db);
        var user = await auth.RegisterAsync(new RegisterRequest("Halit", "aitool2@firat.edu.tr", "Test1234!", 60));

        var courseSvc = new CourseService(db, new AbsenceCalculator());
        var existing = await courseSvc.CreateAsync(user.Id, new CreateCourseRequest("Kimya", "KIM101", null, 30, 14));

        int callCount = 0;
        var capturedBodies = new List<string>();
        var handler = new StubHttpMessageHandler((_, body) =>
        {
            callCount++;
            capturedBodies.Add(body ?? string.Empty);

            string payload = callCount == 1
                ? $$"""
                  {
                    "candidates": [{
                      "content": {
                        "role": "model",
                        "parts": [{
                          "functionCall": {
                            "name": "delete_course",
                            "args": { "course_id": {{existing.Id}}, "confirmed": false }
                          }
                        }]
                      }
                    }]
                  }
                  """
                : """
                  {
                    "candidates": [{
                      "content": {
                        "role": "model",
                        "parts": [{ "text": "Kimya dersini silmek istediğine emin misin?" }]
                      }
                    }]
                  }
                  """;

            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(payload, Encoding.UTF8, "application/json")
            };
        });

        using var httpClient = new HttpClient(handler);
        var service = CreateService(db, httpClient, apiKey: "fake-test-key");

        var res = await service.AskAsync(
            user.Id,
            "Kimya dersini sil",
            Array.Empty<AiChatTurn>(),
            new DateTime(2026, 12, 12, 19, 0, 0));

        Assert.Equal(2, callCount);
        Assert.False(res.DataMutated);
        Assert.Contains("\"confirmation_required\":true", capturedBodies[1]);

        var remaining = await courseSvc.GetAllForUserAsync(user.Id);
        Assert.Single(remaining);
        Assert.Equal("Kimya", remaining[0].Name);
    }

    [Fact]
    public void ChatHistoryStore_ShouldPersistLoadCapAndFormatTitle()
    {
        string tempDir = Path.Combine(Path.GetTempPath(), "AkilliAsistanTests_" + Guid.NewGuid().ToString("N"));
        try
        {
            var threads = Enumerable.Range(1, 18)
                .Select(i => new SavedChatThread(
                    Guid.NewGuid(),
                    $"Sohbet {i}",
                    new DateTime(2026, 12, 12, 10, i, 0),
                    new List<AiChatTurn>
                    {
                        new("user", $"Soru {i}"),
                        new("model", $"Yanıt {i}")
                    }))
                .ToList();

            ChatHistoryStore.Save(42, threads, tempDir);
            var loaded = ChatHistoryStore.Load(42, tempDir);

            Assert.Equal(15, loaded.Count);
            Assert.Equal("Sohbet 18", loaded[0].Title);
            Assert.Equal("Sohbet 4", loaded[^1].Title);

            string title = ChatHistoryStore.BuildTitleFromHistory(new[]
            {
                new AiChatTurn("user", "Bu dönem devamsızlık hakkım\nen kritik hangisinde?")
            });
            Assert.EndsWith("…", title);
            Assert.DoesNotContain('\n', title);
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, recursive: true);
            }
        }
    }
}
