using System.Text;
using AkilliAsistan.Core.Enums;
using AkilliAsistan.Core.Exceptions;
using AkilliAsistan.Services.DTOs;
using AkilliAsistan.Services.Implementations;

namespace AkilliAsistan.Tests;

public sealed class AcademicReportPdfServiceTests
{
    [Fact]
    public async Task GeneratePdfBytesAsync_WithFullAcademicData_ReturnsValidPdfDocument()
    {
        using var db = TestDbHelper.CreateInMemoryContext();
        var auth = new AuthService(db);
        var calc = new AbsenceCalculator();
        var courses = new CourseService(db, calc);
        var schedule = new ScheduleService(db);
        var attendance = new AttendanceService(db);
        var exams = new ExamService(db);
        var assignments = new AssignmentService(db);
        var pdfService = new AcademicReportPdfService(auth, courses, schedule, attendance, exams, assignments);

        var user = await auth.RegisterAsync(new RegisterRequest("Halid Hacbekkur", "halid.pdf@firat.edu.tr", "GucluSifre123!"));

        var ntp = await courses.CreateAsync(user.Id, new CreateCourseRequest(
            "Nesne Tabanlı Programlama", "YMH219", "Dr. Öğr. Üyesi V. Cem Baydoğan", 30, 14));
        var vtys = await courses.CreateAsync(user.Id, new CreateCourseRequest(
            "Veritabanı Yönetim Sistemleri", "YMH215", "Dr. Öğr. Üyesi Örnek Hoca", 30, 14));

        var slot1 = await schedule.CreateAsync(user.Id, new CreateScheduleSlotRequest(
            ntp.Id, IsoDayOfWeek.Monday, new TimeOnly(10, 0), new TimeOnly(12, 0), "A Blok 306", 60));
        var slot2 = await schedule.CreateAsync(user.Id, new CreateScheduleSlotRequest(
            vtys.Id, IsoDayOfWeek.Wednesday, new TimeOnly(13, 0), new TimeOnly(15, 0), "Lab 2", 45));

        await attendance.RecordOrUpdateAsync(user.Id, new RecordAttendanceRequest(
            ntp.Id, slot1.Id, new DateOnly(2026, 12, 14), AttendanceStatus.Attended, "Lab uygulaması"));
        await attendance.RecordOrUpdateAsync(user.Id, new RecordAttendanceRequest(
            vtys.Id, slot2.Id, new DateOnly(2026, 12, 16), AttendanceStatus.Absent, "Sağlık izni"));
        await attendance.RecordOrUpdateAsync(user.Id, new RecordAttendanceRequest(
            vtys.Id, null, new DateOnly(2026, 12, 9), AttendanceStatus.Absent, null));
        await attendance.RecordOrUpdateAsync(user.Id, new RecordAttendanceRequest(
            vtys.Id, null, new DateOnly(2026, 12, 2), AttendanceStatus.Absent, null));

        await exams.CreateAsync(user.Id, new CreateExamRequest(
            ntp.Id, "NTP Final Sınavı", new DateTime(2026, 12, 30, 10, 0, 0), "A Blok Amfi 1", "Tüm konular dahil"));
        await assignments.CreateAsync(user.Id, new CreateAssignmentRequest(
            ntp.Id, "Dönem Projesi Teslimi", "Rapor ve Setup paketi", new DateTime(2026, 12, 29, 23, 59, 0)));

        byte[] pdfBytes = await pdfService.GeneratePdfBytesAsync(user.Id, new DateTime(2026, 12, 28, 16, 0, 0));

        Assert.NotNull(pdfBytes);
        Assert.True(pdfBytes.Length > 4000, $"PDF boyutu beklenenden küçük: {pdfBytes.Length} bayt");
        Assert.StartsWith("%PDF-", Encoding.ASCII.GetString(pdfBytes, 0, 5));
        string tail = Encoding.ASCII.GetString(pdfBytes, Math.Max(0, pdfBytes.Length - 64), Math.Min(64, pdfBytes.Length));
        Assert.Contains("%%EOF", tail);
    }

    [Fact]
    public async Task ExportToFileAsync_WritesValidPdfFileToDisk()
    {
        using var db = TestDbHelper.CreateInMemoryContext();
        var auth = new AuthService(db);
        var calc = new AbsenceCalculator();
        var courses = new CourseService(db, calc);
        var schedule = new ScheduleService(db);
        var attendance = new AttendanceService(db);
        var exams = new ExamService(db);
        var assignments = new AssignmentService(db);
        var pdfService = new AcademicReportPdfService(auth, courses, schedule, attendance, exams, assignments);

        var user = await auth.RegisterAsync(new RegisterRequest("Test Öğrenci", "export@firat.edu.tr", "Sifre12345!"));
        await courses.CreateAsync(user.Id, new CreateCourseRequest("Algoritmalar", "YMH211", "Prof. Dr. Örnek", 30, 14));

        string tempPath = Path.Combine(Path.GetTempPath(), $"akilli_asistan_test_{Guid.NewGuid():N}.pdf");
        try
        {
            string savedPath = await pdfService.ExportToFileAsync(user.Id, new DateTime(2026, 12, 28, 16, 0, 0), tempPath);

            Assert.True(File.Exists(savedPath));
            byte[] fileBytes = await File.ReadAllBytesAsync(savedPath);
            Assert.True(fileBytes.Length > 2000);
            Assert.StartsWith("%PDF-", Encoding.ASCII.GetString(fileBytes, 0, 5));
        }
        finally
        {
            if (File.Exists(tempPath))
            {
                File.Delete(tempPath);
            }
        }
    }

    [Fact]
    public async Task ExportToFileAsync_EmptyPath_ThrowsValidationException()
    {
        using var db = TestDbHelper.CreateInMemoryContext();
        var auth = new AuthService(db);
        var calc = new AbsenceCalculator();
        var pdfService = new AcademicReportPdfService(
            auth,
            new CourseService(db, calc),
            new ScheduleService(db),
            new AttendanceService(db),
            new ExamService(db),
            new AssignmentService(db));

        await Assert.ThrowsAsync<ValidationException>(() =>
            pdfService.ExportToFileAsync(1, DateTime.Now, "   "));
    }

    [Fact]
    public async Task GeneratePdfBytesAsync_EmptyUserData_StillProducesValidPdf()
    {
        using var db = TestDbHelper.CreateInMemoryContext();
        var auth = new AuthService(db);
        var calc = new AbsenceCalculator();
        var pdfService = new AcademicReportPdfService(
            auth,
            new CourseService(db, calc),
            new ScheduleService(db),
            new AttendanceService(db),
            new ExamService(db),
            new AssignmentService(db));

        var user = await auth.RegisterAsync(new RegisterRequest("Yeni Öğrenci", "yeni@firat.edu.tr", "Sifre12345!"));

        byte[] pdfBytes = await pdfService.GeneratePdfBytesAsync(user.Id, new DateTime(2026, 12, 28, 16, 0, 0));

        Assert.True(pdfBytes.Length > 2000);
        Assert.StartsWith("%PDF-", Encoding.ASCII.GetString(pdfBytes, 0, 5));
    }
}
