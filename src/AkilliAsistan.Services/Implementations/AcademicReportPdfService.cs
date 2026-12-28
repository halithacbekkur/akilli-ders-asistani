using System.Globalization;
using AkilliAsistan.Core.Enums;
using AkilliAsistan.Core.Exceptions;
using AkilliAsistan.Services.DTOs;
using AkilliAsistan.Services.Interfaces;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace AkilliAsistan.Services.Implementations;

/// <summary>
/// QuestPDF tabanlı, Türkçe karakter destekli kurumsal A4 Akademik Durum Raporu üreticisi.
/// </summary>
public sealed class AcademicReportPdfService : IAcademicReportPdfService
{
    private static readonly CultureInfo TrCulture = new("tr-TR");

    private const string BrandPrimary = "#0D5C63";
    private const string BrandAccent = "#0F766E";
    private const string BrandSoft = "#F0FDFA";
    private const string SurfaceLight = "#F8FAFC";
    private const string BorderColor = "#CBD5E1";
    private const string TextPrimary = "#0F172A";
    private const string TextMuted = "#475569";

    private readonly IAuthService _authService;
    private readonly ICourseService _courseService;
    private readonly IScheduleService _scheduleService;
    private readonly IAttendanceService _attendanceService;
    private readonly IExamService _examService;
    private readonly IAssignmentService _assignmentService;

    static AcademicReportPdfService()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public AcademicReportPdfService(
        IAuthService authService,
        ICourseService courseService,
        IScheduleService scheduleService,
        IAttendanceService attendanceService,
        IExamService examService,
        IAssignmentService assignmentService)
    {
        _authService = authService;
        _courseService = courseService;
        _scheduleService = scheduleService;
        _attendanceService = attendanceService;
        _examService = examService;
        _assignmentService = assignmentService;
    }

    public async Task<byte[]> GeneratePdfBytesAsync(int userId, DateTime localNow, CancellationToken cancellationToken = default)
    {
        var profile = await _authService.GetProfileAsync(userId, cancellationToken);
        var courses = await _courseService.GetAllForUserAsync(userId, cancellationToken);
        var schedule = await _scheduleService.GetWeeklyScheduleAsync(userId, cancellationToken);
        var history = await _attendanceService.GetHistoryAsync(userId, null, cancellationToken);
        var pendingAttendances = await _attendanceService.GetPendingAttendancesAsync(userId, localNow, 14, cancellationToken);
        var exams = await _examService.GetAllForUserAsync(userId, cancellationToken);
        var assignments = await _assignmentService.GetAllForUserAsync(userId, cancellationToken);

        int totalAttended = courses.Sum(c => c.Stats.AttendedCount);
        int totalAbsent = courses.Sum(c => c.Stats.AbsentCount);
        double attendanceRate = (totalAttended + totalAbsent) > 0
            ? Math.Round(totalAttended * 100.0 / (totalAttended + totalAbsent), 1)
            : 100.0;
        int riskyCount = courses.Count(c => c.Stats.RiskLevel >= AbsenceRiskLevel.Warning);
        int upcomingExamsCount = exams.Count(e => e.ExamDate.ToLocalTime() >= localNow.Date);
        int pendingAssignmentsCount = assignments.Count(a => !a.IsCompleted);

        var orderedCourses = courses
            .OrderByDescending(c => c.Stats.RiskLevel)
            .ThenBy(c => c.Stats.RemainingAbsences)
            .ThenBy(c => c.Name)
            .ToList();

        var orderedSchedule = schedule
            .OrderBy(s => s.DayOfWeek)
            .ThenBy(s => s.StartTime)
            .ToList();

        var orderedExams = exams
            .OrderBy(e => e.ExamDate)
            .ToList();

        var orderedAssignments = assignments
            .OrderBy(a => a.IsCompleted)
            .ThenBy(a => a.DueDate)
            .ToList();

        var recentHistory = history
            .OrderByDescending(h => h.SessionDate)
            .ThenByDescending(h => h.Id)
            .Take(12)
            .ToList();

        var document = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(1.4f, Unit.Centimetre);
                page.PageColor(Colors.White);
                page.DefaultTextStyle(x => x.FontFamily("Lato").FontSize(9.5f).FontColor(TextPrimary));

                page.Header().Column(headerCol =>
                {
                    headerCol.Item().Background(BrandPrimary).Padding(14).Row(row =>
                    {
                        row.RelativeItem(3).Column(left =>
                        {
                            left.Item().Text("AKILLI DERS VE DEVAMSIZLIK ASİSTANI")
                                .FontSize(13.5f).Bold().FontColor(Colors.White);
                            left.Item().PaddingTop(2).Text("Akademik Durum, Devamsızlık Riski ve Haftalık Program Raporu")
                                .FontSize(9f).FontColor("#CCFBF1");
                        });

                        row.RelativeItem(2).AlignRight().Column(right =>
                        {
                            right.Item().AlignRight().Text(profile.FullName)
                                .FontSize(10.5f).SemiBold().FontColor(Colors.White);
                            right.Item().AlignRight().Text(profile.Email)
                                .FontSize(8.5f).FontColor("#CCFBF1");
                            right.Item().AlignRight().PaddingTop(2)
                                .Text($"Rapor Tarihi: {localNow.ToString("dd MMMM yyyy, HH:mm", TrCulture)}")
                                .FontSize(8f).FontColor("#E2E8F0");
                        });
                    });

                    headerCol.Item().Height(6);
                });

                page.Content().PaddingVertical(6).Column(col =>
                {
                    col.Spacing(12);

                    // KPI Özet Şeridi
                    col.Item().Row(row =>
                    {
                        row.Spacing(8);
                        BuildKpiCard(row.RelativeItem(), "Toplam Ders", orderedCourses.Count.ToString(), $"{orderedSchedule.Count} haftalık oturum", BrandPrimary, BrandSoft);
                        BuildKpiCard(row.RelativeItem(), "Devam Oranı", $"%{attendanceRate:0.#}", $"{totalAttended} katılım · {totalAbsent} devamsızlık", "#047857", "#ECFDF5");
                        BuildKpiCard(row.RelativeItem(), "Riskli Ders", riskyCount.ToString(), riskyCount > 0 ? "Dikkat gerektiren ders var" : "Tüm dersler güvenli", riskyCount > 0 ? "#B91C1C" : "#047857", riskyCount > 0 ? "#FEF2F2" : "#ECFDF5");
                        BuildKpiCard(row.RelativeItem(), "Sınav & Ödev", $"{upcomingExamsCount} / {pendingAssignmentsCount}", "Yaklaşan sınav / Bekleyen ödev", "#1D4ED8", "#EFF6FF");
                    });

                    // 1. Dersler ve Devamsızlık Risk Analizi
                    col.Item().Column(sec =>
                    {
                        BuildSectionTitle(sec, "1. Dersler ve Devamsızlık Risk Analizi");
                        if (orderedCourses.Count == 0)
                        {
                            BuildEmptyNote(sec, "Henüz kayıtlı ders bulunmamaktadır.");
                        }
                        else
                        {
                            sec.Item().Table(table =>
                            {
                                table.ColumnsDefinition(columns =>
                                {
                                    columns.RelativeColumn(3.0f);
                                    columns.RelativeColumn(2.0f);
                                    columns.RelativeColumn(0.9f);
                                    columns.RelativeColumn(1.1f);
                                    columns.RelativeColumn(1.2f);
                                    columns.RelativeColumn(1.0f);
                                    columns.RelativeColumn(1.4f);
                                });

                                table.Header(header =>
                                {
                                    BuildHeaderCell(header.Cell(), "Ders");
                                    BuildHeaderCell(header.Cell(), "Öğretim Üyesi");
                                    BuildHeaderCell(header.Cell(), "Katılım", center: true);
                                    BuildHeaderCell(header.Cell(), "Devamsız", center: true);
                                    BuildHeaderCell(header.Cell(), "Sınır / Hak", center: true);
                                    BuildHeaderCell(header.Cell(), "Kalan", center: true);
                                    BuildHeaderCell(header.Cell(), "Risk Durumu", center: true);
                                });

                                bool alternate = false;
                                foreach (var c in orderedCourses)
                                {
                                    string bg = alternate ? SurfaceLight : "#FFFFFF";
                                    alternate = !alternate;

                                    string courseDisplay = string.IsNullOrWhiteSpace(c.Code)
                                        ? c.Name
                                        : $"{c.Code} — {c.Name}";

                                    BuildBodyCell(table.Cell(), courseDisplay, bg, bold: true);
                                    BuildBodyCell(table.Cell(), string.IsNullOrWhiteSpace(c.Instructor) ? "-" : c.Instructor, bg);
                                    BuildBodyCell(table.Cell(), c.Stats.AttendedCount.ToString(), bg, center: true);
                                    BuildBodyCell(table.Cell(), c.Stats.AbsentCount.ToString(), bg, center: true, bold: c.Stats.AbsentCount > 0);
                                    BuildBodyCell(table.Cell(), $"%{c.MaxAbsencePercent} ({c.Stats.MaxAllowedAbsences})", bg, center: true);
                                    BuildBodyCell(table.Cell(), c.Stats.RemainingAbsences.ToString(), bg, center: true, bold: true);

                                    var (riskLabel, riskFg, riskBg) = GetRiskVisuals(c.Stats.RiskLevel);
                                    table.Cell().Background(bg).BorderBottom(0.5f).BorderColor(BorderColor).Padding(4).AlignCenter().AlignMiddle()
                                        .Background(riskBg).PaddingHorizontal(6).PaddingVertical(2)
                                        .Text(riskLabel).FontSize(8f).SemiBold().FontColor(riskFg);
                                }
                            });
                        }
                    });

                    // 2. Haftalık Ders Programı
                    col.Item().Column(sec =>
                    {
                        BuildSectionTitle(sec, "2. Haftalık Ders Programı");
                        if (orderedSchedule.Count == 0)
                        {
                            BuildEmptyNote(sec, "Henüz haftalık ders programı oturumu tanımlanmamıştır.");
                        }
                        else
                        {
                            sec.Item().Table(table =>
                            {
                                table.ColumnsDefinition(columns =>
                                {
                                    columns.RelativeColumn(1.4f);
                                    columns.RelativeColumn(1.5f);
                                    columns.RelativeColumn(3.2f);
                                    columns.RelativeColumn(1.8f);
                                    columns.RelativeColumn(1.3f);
                                });

                                table.Header(header =>
                                {
                                    BuildHeaderCell(header.Cell(), "Gün");
                                    BuildHeaderCell(header.Cell(), "Saat");
                                    BuildHeaderCell(header.Cell(), "Ders");
                                    BuildHeaderCell(header.Cell(), "Derslik");
                                    BuildHeaderCell(header.Cell(), "Hatırlatma", center: true);
                                });

                                bool alternate = false;
                                foreach (var s in orderedSchedule)
                                {
                                    string bg = alternate ? SurfaceLight : "#FFFFFF";
                                    alternate = !alternate;

                                    string courseDisplay = string.IsNullOrWhiteSpace(s.CourseCode)
                                        ? s.CourseName
                                        : $"{s.CourseCode} · {s.CourseName}";

                                    BuildBodyCell(table.Cell(), GetDayName(s.DayOfWeek), bg, bold: true);
                                    BuildBodyCell(table.Cell(), $"{s.StartTime:HH\\:mm} – {s.EndTime:HH\\:mm}", bg);
                                    BuildBodyCell(table.Cell(), courseDisplay, bg);
                                    BuildBodyCell(table.Cell(), string.IsNullOrWhiteSpace(s.Classroom) ? "-" : s.Classroom, bg);
                                    BuildBodyCell(table.Cell(), $"{s.EffectiveReminderMinutes} dk önce", bg, center: true);
                                }
                            });
                        }
                    });

                    // 3. Sınavlar ve Ödevler Özeti
                    col.Item().Column(sec =>
                    {
                        BuildSectionTitle(sec, "3. Sınav Takvimi ve Ödev Özeti");

                        sec.Item().PaddingBottom(4).Text("Sınavlar").FontSize(9.5f).SemiBold().FontColor(BrandAccent);
                        if (orderedExams.Count == 0)
                        {
                            BuildEmptyNote(sec, "Kayıtlı sınav bulunmamaktadır.");
                        }
                        else
                        {
                            sec.Item().Table(table =>
                            {
                                table.ColumnsDefinition(columns =>
                                {
                                    columns.RelativeColumn(1.8f);
                                    columns.RelativeColumn(2.2f);
                                    columns.RelativeColumn(2.4f);
                                    columns.RelativeColumn(1.6f);
                                    columns.RelativeColumn(1.2f);
                                });

                                table.Header(header =>
                                {
                                    BuildHeaderCell(header.Cell(), "Tarih & Saat");
                                    BuildHeaderCell(header.Cell(), "Ders");
                                    BuildHeaderCell(header.Cell(), "Sınav");
                                    BuildHeaderCell(header.Cell(), "Yer");
                                    BuildHeaderCell(header.Cell(), "Durum", center: true);
                                });

                                bool alternate = false;
                                foreach (var ex in orderedExams)
                                {
                                    string bg = alternate ? SurfaceLight : "#FFFFFF";
                                    alternate = !alternate;
                                    var localExamDate = ex.ExamDate.Kind == DateTimeKind.Utc ? ex.ExamDate.ToLocalTime() : ex.ExamDate;
                                    int daysLeft = (localExamDate.Date - localNow.Date).Days;
                                    string statusText = daysLeft < 0 ? "Tamamlandı" : (daysLeft == 0 ? "Bugün" : $"{daysLeft} gün kaldı");

                                    BuildBodyCell(table.Cell(), localExamDate.ToString("dd.MM.yyyy HH:mm", TrCulture), bg);
                                    BuildBodyCell(table.Cell(), string.IsNullOrWhiteSpace(ex.CourseName) ? "Genel" : ex.CourseName, bg);
                                    BuildBodyCell(table.Cell(), ex.Title, bg, bold: true);
                                    BuildBodyCell(table.Cell(), string.IsNullOrWhiteSpace(ex.Location) ? "-" : ex.Location, bg);
                                    BuildBodyCell(table.Cell(), statusText, bg, center: true);
                                }
                            });
                        }

                        sec.Item().PaddingTop(8).PaddingBottom(4).Text("Ödevler ve Görevler").FontSize(9.5f).SemiBold().FontColor(BrandAccent);
                        if (orderedAssignments.Count == 0)
                        {
                            BuildEmptyNote(sec, "Kayıtlı ödev veya görev bulunmamaktadır.");
                        }
                        else
                        {
                            sec.Item().Table(table =>
                            {
                                table.ColumnsDefinition(columns =>
                                {
                                    columns.RelativeColumn(1.8f);
                                    columns.RelativeColumn(2.2f);
                                    columns.RelativeColumn(3.2f);
                                    columns.RelativeColumn(1.5f);
                                });

                                table.Header(header =>
                                {
                                    BuildHeaderCell(header.Cell(), "Son Teslim");
                                    BuildHeaderCell(header.Cell(), "Ders");
                                    BuildHeaderCell(header.Cell(), "Ödev / Görev");
                                    BuildHeaderCell(header.Cell(), "Durum", center: true);
                                });

                                bool alternate = false;
                                foreach (var a in orderedAssignments)
                                {
                                    string bg = alternate ? SurfaceLight : "#FFFFFF";
                                    alternate = !alternate;
                                    var localDue = a.DueDate.Kind == DateTimeKind.Utc ? a.DueDate.ToLocalTime() : a.DueDate;

                                    BuildBodyCell(table.Cell(), localDue.ToString("dd.MM.yyyy HH:mm", TrCulture), bg);
                                    BuildBodyCell(table.Cell(), string.IsNullOrWhiteSpace(a.CourseName) ? "Genel" : a.CourseName, bg);
                                    BuildBodyCell(table.Cell(), a.Title, bg, bold: true);

                                    string badgeText = a.IsCompleted ? "Tamamlandı" : "Bekliyor";
                                    string badgeFg = a.IsCompleted ? "#047857" : "#B45309";
                                    string badgeBg = a.IsCompleted ? "#ECFDF5" : "#FFFBEB";

                                    table.Cell().Background(bg).BorderBottom(0.5f).BorderColor(BorderColor).Padding(4).AlignCenter().AlignMiddle()
                                        .Background(badgeBg).PaddingHorizontal(6).PaddingVertical(2)
                                        .Text(badgeText).FontSize(8f).SemiBold().FontColor(badgeFg);
                                }
                            });
                        }
                    });

                    // 4. Son Yoklama Kayıtları ve Bekleyen Yoklamalar
                    col.Item().Column(sec =>
                    {
                        BuildSectionTitle(sec, "4. Yoklama Özeti ve Son Kayıtlar");

                        if (pendingAttendances.Count > 0)
                        {
                            sec.Item().PaddingBottom(6).Background("#FFFBEB").Border(0.75f).BorderColor("#F59E0B").Padding(8)
                                .Text($"Girilmemiş Yoklama Uyarısı: Son 14 gün içinde yoklaması henüz işaretlenmemiş {pendingAttendances.Count} ders oturumu bulunmaktadır.")
                                .FontSize(8.5f).SemiBold().FontColor("#92400E");
                        }

                        if (recentHistory.Count == 0)
                        {
                            BuildEmptyNote(sec, "Henüz yoklama geçmişi kaydı bulunmamaktadır.");
                        }
                        else
                        {
                            sec.Item().Table(table =>
                            {
                                table.ColumnsDefinition(columns =>
                                {
                                    columns.RelativeColumn(1.4f);
                                    columns.RelativeColumn(3.0f);
                                    columns.RelativeColumn(1.6f);
                                    columns.RelativeColumn(3.0f);
                                });

                                table.Header(header =>
                                {
                                    BuildHeaderCell(header.Cell(), "Tarih");
                                    BuildHeaderCell(header.Cell(), "Ders");
                                    BuildHeaderCell(header.Cell(), "Yoklama", center: true);
                                    BuildHeaderCell(header.Cell(), "Not");
                                });

                                bool alternate = false;
                                foreach (var h in recentHistory)
                                {
                                    string bg = alternate ? SurfaceLight : "#FFFFFF";
                                    alternate = !alternate;

                                    var (statusText, statusFg, statusBg) = GetAttendanceVisuals(h.Status);

                                    BuildBodyCell(table.Cell(), h.SessionDate.ToString("dd.MM.yyyy", TrCulture), bg);
                                    BuildBodyCell(table.Cell(), h.CourseName, bg, bold: true);
                                    table.Cell().Background(bg).BorderBottom(0.5f).BorderColor(BorderColor).Padding(4).AlignCenter().AlignMiddle()
                                        .Background(statusBg).PaddingHorizontal(6).PaddingVertical(2)
                                        .Text(statusText).FontSize(8f).SemiBold().FontColor(statusFg);
                                    BuildBodyCell(table.Cell(), string.IsNullOrWhiteSpace(h.Note) ? "-" : h.Note, bg);
                                }
                            });
                        }
                    });
                });

                page.Footer().BorderTop(0.75f).BorderColor(BorderColor).PaddingTop(6).Row(row =>
                {
                    row.RelativeItem().Text("Akıllı Ders ve Devamsızlık Asistanı · Fırat Üniversitesi YMH219 Dönem Projesi")
                        .FontSize(8f).FontColor(TextMuted);
                    row.ConstantItem(100).AlignRight().Text(x =>
                    {
                        x.Span("Sayfa ").FontSize(8f).FontColor(TextMuted);
                        x.CurrentPageNumber().FontSize(8f).SemiBold().FontColor(TextPrimary);
                        x.Span(" / ").FontSize(8f).FontColor(TextMuted);
                        x.TotalPages().FontSize(8f).SemiBold().FontColor(TextPrimary);
                    });
                });
            });
        });

        return document.GeneratePdf();
    }

    public async Task<string> ExportToFileAsync(int userId, DateTime localNow, string outputFilePath, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(outputFilePath))
        {
            throw new ValidationException("PDF çıktı dosya yolu boş olamaz.");
        }

        string fullPath = Path.GetFullPath(outputFilePath.Trim());
        string? directory = Path.GetDirectoryName(fullPath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        byte[] pdfBytes = await GeneratePdfBytesAsync(userId, localNow, cancellationToken);
        await File.WriteAllBytesAsync(fullPath, pdfBytes, cancellationToken);
        return fullPath;
    }

    private static void BuildKpiCard(IContainer container, string label, string value, string subtext, string valueColor, string bgColor)
    {
        container.Background(bgColor).Border(0.75f).BorderColor(BorderColor).Padding(8).Column(c =>
        {
            c.Item().Text(label).FontSize(8f).SemiBold().FontColor(TextMuted);
            c.Item().PaddingTop(2).Text(value).FontSize(15f).Bold().FontColor(valueColor);
            c.Item().PaddingTop(2).Text(subtext).FontSize(7.5f).FontColor(TextMuted);
        });
    }

    private static void BuildSectionTitle(ColumnDescriptor sec, string title)
    {
        sec.Item().PaddingBottom(4).BorderBottom(1.2f).BorderColor(BrandPrimary)
            .Text(title).FontSize(11f).Bold().FontColor(BrandPrimary);
    }

    private static void BuildEmptyNote(ColumnDescriptor sec, string text)
    {
        sec.Item().Background(SurfaceLight).Border(0.5f).BorderColor(BorderColor).Padding(8)
            .Text(text).FontSize(8.5f).Italic().FontColor(TextMuted);
    }

    private static void BuildHeaderCell(IContainer cell, string text, bool center = false)
    {
        var styled = cell.Background(BrandPrimary).PaddingVertical(5).PaddingHorizontal(6);
        if (center) styled = styled.AlignCenter();
        styled.Text(text).FontSize(8.5f).SemiBold().FontColor(Colors.White);
    }

    private static void BuildBodyCell(IContainer cell, string text, string bg, bool center = false, bool bold = false)
    {
        var styled = cell.Background(bg).BorderBottom(0.5f).BorderColor(BorderColor).PaddingVertical(4.5f).PaddingHorizontal(6).AlignMiddle();
        if (center) styled = styled.AlignCenter();
        var t = styled.Text(text).FontSize(8.5f).FontColor(TextPrimary);
        if (bold) t.SemiBold();
    }

    private static (string Label, string Fg, string Bg) GetRiskVisuals(AbsenceRiskLevel level) => level switch
    {
        AbsenceRiskLevel.Safe => ("Güvenli", "#047857", "#ECFDF5"),
        AbsenceRiskLevel.Warning => ("Uyarı", "#B45309", "#FFFBEB"),
        AbsenceRiskLevel.Critical => ("Kritik", "#B91C1C", "#FEF2F2"),
        AbsenceRiskLevel.Exceeded => ("Sınır Aşıldı", "#7F1D1D", "#FEE2E2"),
        _ => ("Güvenli", "#047857", "#ECFDF5")
    };

    private static (string Label, string Fg, string Bg) GetAttendanceVisuals(AttendanceStatus status) => status switch
    {
        AttendanceStatus.Attended => ("Katıldı", "#047857", "#ECFDF5"),
        AttendanceStatus.Absent => ("Devamsız", "#B91C1C", "#FEF2F2"),
        AttendanceStatus.CancelledOrExempt => ("İptal / Muaf", "#475569", "#F1F5F9"),
        _ => ("-", "#475569", "#F1F5F9")
    };

    private static string GetDayName(IsoDayOfWeek day) => day switch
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
}
