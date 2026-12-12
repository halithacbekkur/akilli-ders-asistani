using System.IO;
using AkilliAsistan.Core.Enums;
using AkilliAsistan.Data.Context;
using AkilliAsistan.Services.DTOs;
using AkilliAsistan.Services.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AkilliAsistan.Desktop.Infrastructure;

/// <summary>
/// Neon PostgreSQL üzerinde test ve canlı sunum için tüm modülleri kapsayan örnek öğrenci hesabını oluşturur.
/// </summary>
public static class DemoDataSeeder
{
    public const string DemoEmail = "demo@akilliasistan.edu.tr";
    public const string DemoPassword = "Demo1234!";
    public const string DemoFullName = "Halit Demo";

    public static async Task<string> SeedAsync(IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var sp = scope.ServiceProvider;

        var db = sp.GetRequiredService<AppDbContext>();
        var authService = sp.GetRequiredService<IAuthService>();
        var courseService = sp.GetRequiredService<ICourseService>();
        var scheduleService = sp.GetRequiredService<IScheduleService>();
        var attendanceService = sp.GetRequiredService<IAttendanceService>();
        var examService = sp.GetRequiredService<IExamService>();
        var assignmentService = sp.GetRequiredService<IAssignmentService>();
        var dashboardService = sp.GetRequiredService<IDashboardService>();

        var existingUser = await db.Users.FirstOrDefaultAsync(u => u.Email == DemoEmail);
        if (existingUser is not null)
        {
            db.Users.Remove(existingUser);
            await db.SaveChangesAsync();
        }

        var user = await authService.RegisterAsync(new RegisterRequest(
            DemoFullName,
            DemoEmail,
            DemoPassword,
            DefaultReminderMinutes: 60));

        // 5 ders (%30 / %20 devamsızlık haklarıyla tüm risk seviyelerini göstermek için)
        var ntp = await courseService.CreateAsync(user.Id, new CreateCourseRequest(
            "Nesne Tabanlı Programlama", "BM201", "Dr. Öğr. Üyesi Ahmet Yılmaz", 30, 14));
        var vtys = await courseService.CreateAsync(user.Id, new CreateCourseRequest(
            "Veritabanı Yönetim Sistemleri", "BM203", "Doç. Dr. Mehmet Kaya", 30, 14));
        var lineer = await courseService.CreateAsync(user.Id, new CreateCourseRequest(
            "Lineer Cebir", "MAT201", "Prof. Dr. Ayşe Demir", 30, 14));
        var vya = await courseService.CreateAsync(user.Id, new CreateCourseRequest(
            "Veri Yapıları ve Algoritmalar", "BM205", "Dr. Öğr. Üyesi Zeynep Aydın", 30, 14));
        var ayrik = await courseService.CreateAsync(user.Id, new CreateCourseRequest(
            "Ayrık Matematik", "BM207", "Doç. Dr. Emre Şahin", 20, 14));

        // Pazartesi–Cumartesi çakışmasız 13 haftalık program oturumu
        var slots = new List<ScheduleSlotDto>
        {
            await scheduleService.CreateAsync(user.Id, new CreateScheduleSlotRequest(ntp.Id, IsoDayOfWeek.Monday, new TimeOnly(9, 0), new TimeOnly(11, 0), "A-306", 60)),
            await scheduleService.CreateAsync(user.Id, new CreateScheduleSlotRequest(lineer.Id, IsoDayOfWeek.Monday, new TimeOnly(13, 0), new TimeOnly(15, 0), "B-105", 45)),

            await scheduleService.CreateAsync(user.Id, new CreateScheduleSlotRequest(vtys.Id, IsoDayOfWeek.Tuesday, new TimeOnly(10, 0), new TimeOnly(12, 0), "Lab-1", 60)),
            await scheduleService.CreateAsync(user.Id, new CreateScheduleSlotRequest(ayrik.Id, IsoDayOfWeek.Tuesday, new TimeOnly(14, 0), new TimeOnly(16, 0), "A-202", 30)),

            await scheduleService.CreateAsync(user.Id, new CreateScheduleSlotRequest(vya.Id, IsoDayOfWeek.Wednesday, new TimeOnly(9, 0), new TimeOnly(11, 0), "A-306", 60)),
            await scheduleService.CreateAsync(user.Id, new CreateScheduleSlotRequest(lineer.Id, IsoDayOfWeek.Wednesday, new TimeOnly(13, 30), new TimeOnly(15, 30), "B-105", 45)),

            await scheduleService.CreateAsync(user.Id, new CreateScheduleSlotRequest(ntp.Id, IsoDayOfWeek.Thursday, new TimeOnly(10, 0), new TimeOnly(12, 0), "Lab-2", 30)),
            await scheduleService.CreateAsync(user.Id, new CreateScheduleSlotRequest(vtys.Id, IsoDayOfWeek.Thursday, new TimeOnly(14, 0), new TimeOnly(16, 0), "B-204", 60)),

            await scheduleService.CreateAsync(user.Id, new CreateScheduleSlotRequest(ayrik.Id, IsoDayOfWeek.Friday, new TimeOnly(9, 30), new TimeOnly(11, 30), "A-202", 30)),
            await scheduleService.CreateAsync(user.Id, new CreateScheduleSlotRequest(vya.Id, IsoDayOfWeek.Friday, new TimeOnly(13, 0), new TimeOnly(15, 0), "Lab-3", 60)),

            await scheduleService.CreateAsync(user.Id, new CreateScheduleSlotRequest(ntp.Id, IsoDayOfWeek.Saturday, new TimeOnly(10, 0), new TimeOnly(12, 0), "Lab-2", 30)),
            await scheduleService.CreateAsync(user.Id, new CreateScheduleSlotRequest(vtys.Id, IsoDayOfWeek.Saturday, new TimeOnly(14, 0), new TimeOnly(15, 30), "B-204", 45)),
            await scheduleService.CreateAsync(user.Id, new CreateScheduleSlotRequest(vya.Id, IsoDayOfWeek.Saturday, new TimeOnly(17, 0), new TimeOnly(18, 30), "A-306", 60))
        };

        var now = DateTime.Now;
        var today = DateOnly.FromDateTime(now);
        var nowTime = TimeOnly.FromDateTime(now);
        var startDate = today.AddDays(-27);

        // Son 28 günde tamamlanmış tüm ders oturumlarını topla
        var finishedOccurrences = new List<(DateOnly Date, ScheduleSlotDto Slot)>();
        for (var date = startDate; date <= today; date = date.AddDays(1))
        {
            var isoDay = ToIsoDayOfWeek(date.DayOfWeek);
            foreach (var slot in slots.Where(s => s.DayOfWeek == isoDay).OrderBy(s => s.StartTime))
            {
                if (date == today && slot.EndTime > nowTime)
                {
                    continue;
                }

                finishedOccurrences.Add((date, slot));
            }
        }

        // En güncel 2 tamamlanmış oturumu yoklama bekliyor olarak bırak (Dashboard "Yoklama Bekliyor = 2")
        var toSeed = finishedOccurrences.Count > 2
            ? finishedOccurrences.Take(finishedOccurrences.Count - 2).ToList()
            : new List<(DateOnly Date, ScheduleSlotDto Slot)>();

        var targetAbsences = new Dictionary<int, int>
        {
            [lineer.Id] = 5, // Exceeded (Sınır Aşıldı)
            [ntp.Id] = 4,    // Critical (Son Sınır — 0 hak kaldı)
            [vtys.Id] = 3,   // Warning (Dikkat — 1 hak kaldı)
            [vya.Id] = 1,    // Safe (Güvenli — 3 hak kaldı)
            [ayrik.Id] = 0   // Safe (Güvenli — 2 hak kaldı)
        };

        var seededAbsentCount = targetAbsences.Keys.ToDictionary(id => id, _ => 0);
        bool ntpExemptAdded = false;
        int totalAttendanceRecords = 0;

        foreach (var (date, slot) in toSeed)
        {
            AttendanceStatus status;
            string? note = null;

            if (seededAbsentCount[slot.CourseId] < targetAbsences[slot.CourseId])
            {
                status = AttendanceStatus.Absent;
                seededAbsentCount[slot.CourseId]++;
            }
            else if (slot.CourseId == ntp.Id && !ntpExemptAdded)
            {
                status = AttendanceStatus.CancelledOrExempt;
                note = "Öğretim üyesi mazeretli, telafi yapılacak";
                ntpExemptAdded = true;
            }
            else
            {
                status = AttendanceStatus.Attended;
            }

            await attendanceService.RecordOrUpdateAsync(user.Id, new RecordAttendanceRequest(
                slot.CourseId,
                slot.Id,
                date,
                status,
                note));
            totalAttendanceRecords++;
        }

        // 4 yaklaşan sınav (3 derse bağlı + 1 dersten bağımsız genel sınav)
        await examService.CreateAsync(user.Id, new CreateExamRequest(
            lineer.Id, "2. Ara Sınav", LocalAt(today.AddDays(5), 11, 0), "B-105", "Özdeğer ve özvektörler dâhil"));
        await examService.CreateAsync(user.Id, new CreateExamRequest(
            ntp.Id, "Dönem Projesi Sunumu", LocalAt(today.AddDays(8), 10, 0), "Lab-2", "Canlı demo ve yazılı rapor teslimi"));
        await examService.CreateAsync(user.Id, new CreateExamRequest(
            vtys.Id, "Final Sınavı", LocalAt(today.AddDays(12), 13, 30), "A-306", "Normalizasyon, indeksler ve SQL"));
        await examService.CreateAsync(user.Id, new CreateExamRequest(
            null, "İngilizce Seviye Tespit Sınavı", LocalAt(today.AddDays(16), 9, 30), "Merkezi Derslik", "Dersten bağımsız genel sınav"));

        // 5 ödev / görev (4 bekleyen + 1 tamamlanmış)
        await assignmentService.CreateAsync(user.Id, new CreateAssignmentRequest(
            vtys.Id, "VTYS Föy 8 — İndeks Optimizasyonu", "PostgreSQL B-Tree sorgu analizi çıktısı", LocalAt(today.AddDays(3), 23, 59)));
        await assignmentService.CreateAsync(user.Id, new CreateAssignmentRequest(
            null, "Staj Başvuru Belgelerini Hazırla", "Öğrenci işlerinden onaylı form al", LocalAt(today.AddDays(6), 17, 0)));
        await assignmentService.CreateAsync(user.Id, new CreateAssignmentRequest(
            ntp.Id, "NTP Dönem Projesi Teslimi", "GitHub reposu, rapor ve sunum dosyaları", LocalAt(today.AddDays(7), 23, 59)));
        await assignmentService.CreateAsync(user.Id, new CreateAssignmentRequest(
            vya.Id, "AVL Ağacı C# Uygulaması", "Dengeleme rotasyonları birim testleri", LocalAt(today.AddDays(10), 18, 0)));
        var completedTask = await assignmentService.CreateAsync(user.Id, new CreateAssignmentRequest(
            lineer.Id, "Matris Çalışma Kağıdı", "Tekrar soruları çözüldü", LocalAt(today.AddDays(-2), 23, 59)));
        await assignmentService.ToggleCompleteAsync(user.Id, completedTask.Id);

        // Canlı giriş ve özet doğrulaması
        var loggedIn = await authService.LoginAsync(new LoginRequest(DemoEmail, DemoPassword));
        var coursesWithStats = await courseService.GetAllForUserAsync(loggedIn.Id);
        var summary = await dashboardService.GetSummaryAsync(loggedIn.Id, now);
        string risks = string.Join(", ", coursesWithStats.Select(c => $"{c.Code}:{c.Stats.RiskLevel}"));

        string report =
            $"UserId={loggedIn.Id}; Courses={coursesWithStats.Count}; Slots={slots.Count}; " +
            $"AttendanceRecords={totalAttendanceRecords}; Pending={summary.PendingAttendances.Count}; " +
            $"RiskyCourses={summary.RiskyCourses.Count}; Exams=4; UpcomingExams={summary.UpcomingExams.Count}; " +
            $"PendingAssignments={summary.PendingAssignments.Count}; Risks=[{risks}]";

        string tempFile = Path.Combine(Path.GetTempPath(), "akilli_asistan_seed_result.txt");
        await File.WriteAllTextAsync(tempFile, report);
        return report;
    }

    private static DateTime LocalAt(DateOnly date, int hour, int minute)
        => new(date.Year, date.Month, date.Day, hour, minute, 0, DateTimeKind.Local);

    private static IsoDayOfWeek ToIsoDayOfWeek(DayOfWeek day)
        => day == DayOfWeek.Sunday ? IsoDayOfWeek.Sunday : (IsoDayOfWeek)(int)day;
}
