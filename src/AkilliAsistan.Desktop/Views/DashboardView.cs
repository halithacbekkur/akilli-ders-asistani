using System.Globalization;
using AkilliAsistan.Core.Enums;
using AkilliAsistan.Core.Interfaces;
using AkilliAsistan.Desktop.Controls;
using AkilliAsistan.Desktop.Theme;
using AkilliAsistan.Services.Implementations;
using AkilliAsistan.Services.Interfaces;
using DevExpress.XtraEditors;

namespace AkilliAsistan.Desktop.Views;

/// <summary>
/// Çift temalı (Açık & Koyu) birleşik Genel Bakış ekranı:
/// Timeline + Devamsızlık Riski (segmentli barlar) + Haftalık Özet + Yaklaşan Sınavlar.
/// </summary>
public sealed class DashboardView : XtraUserControl
{
    private readonly IUserSession _session;
    private readonly IDashboardService? _dashboardService;
    private readonly ICourseService? _courseService;
    private readonly IScheduleService? _scheduleService;
    private readonly IAttendanceService? _attendanceService;

    private readonly TableLayoutPanel _root;
    private readonly TableLayoutPanel _kpiRow;
    private readonly TableLayoutPanel _bodyRow;
    private readonly TableLayoutPanel _leftColumn;
    private readonly TableLayoutPanel _rightColumn;

    private readonly KpiCardControl _todayLessonsCard;
    private readonly KpiCardControl _pendingAttendanceCard;
    private readonly KpiCardControl _riskyCoursesCard;
    private readonly KpiCardControl _attendanceRateCard;

    private readonly DailyTimelineControl _timelineControl;
    private readonly WeeklySummaryStripControl _weeklyStrip;
    private readonly AbsenceRiskCardControl _absenceRiskCard;
    private readonly CompactListCardControl _examsCard;
    private readonly ToolTip _toolTip;

    public event EventHandler<string>? NavigationRequested;

    public DashboardView(
        IUserSession session,
        IDashboardService? dashboardService = null,
        ICourseService? courseService = null,
        IScheduleService? scheduleService = null,
        IAttendanceService? attendanceService = null)
    {
        _session = session;
        _dashboardService = dashboardService;
        _courseService = courseService;
        _scheduleService = scheduleService;
        _attendanceService = attendanceService;

        Dock = DockStyle.Fill;
        Padding = new Padding(ThemeSpacing.OuterMargin, 8, ThemeSpacing.OuterMargin, ThemeSpacing.OuterMargin);

        _root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        _root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        _root.RowStyles.Add(new RowStyle(SizeType.Absolute, 112f));
        _root.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

        // 1) Üst 4 KPI Kartı (tamamı veriden tutarlı hesaplanır)
        _kpiRow = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 4,
            RowCount = 1,
            Margin = new Padding(0, 0, 0, ThemeSpacing.ItemGap),
            Padding = Padding.Empty
        };
        for (int i = 0; i < 4; i++)
        {
            _kpiRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25f));
        }
        _kpiRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

        _todayLessonsCard = new KpiCardControl { Dock = DockStyle.Fill, Margin = new Padding(0, 0, ThemeSpacing.ItemGap, 0) };
        _pendingAttendanceCard = new KpiCardControl { Dock = DockStyle.Fill, Margin = new Padding(0, 0, ThemeSpacing.ItemGap, 0) };
        _riskyCoursesCard = new KpiCardControl { Dock = DockStyle.Fill, Margin = new Padding(0, 0, ThemeSpacing.ItemGap, 0) };
        _attendanceRateCard = new KpiCardControl { Dock = DockStyle.Fill, Margin = Padding.Empty };

        _todayLessonsCard.CardClicked += (_, _) => NavigationRequested?.Invoke(this, "schedule");
        _pendingAttendanceCard.CardClicked += (_, _) => NavigationRequested?.Invoke(this, "courses");
        _riskyCoursesCard.CardClicked += (_, _) => NavigationRequested?.Invoke(this, "attendance");
        _attendanceRateCard.CardClicked += (_, _) => NavigationRequested?.Invoke(this, "attendance");

        _toolTip = new ToolTip();
        _toolTip.SetToolTip(
            _attendanceRateCard,
            "Devam Oranı = Katıldığın oturumlar / (Katıldığın + Devamsız). İptal ve muaf oturumlar hariçtir.");

        _kpiRow.Controls.Add(_todayLessonsCard, 0, 0);
        _kpiRow.Controls.Add(_pendingAttendanceCard, 1, 0);
        _kpiRow.Controls.Add(_riskyCoursesCard, 2, 0);
        _kpiRow.Controls.Add(_attendanceRateCard, 3, 0);
        _root.Controls.Add(_kpiRow, 0, 0);

        // 2) Alt 2 Sütun (%58 Sol / %42 Sağ)
        _bodyRow = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        _bodyRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58f));
        _bodyRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42f));
        _bodyRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

        // Sol Sütun: Bugünkü Ders Programı (%64) + Kompakt Haftalık Özet (%36)
        _leftColumn = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            Margin = new Padding(0, 0, ThemeSpacing.ItemGap, 0),
            Padding = Padding.Empty
        };
        _leftColumn.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        _leftColumn.RowStyles.Add(new RowStyle(SizeType.Percent, 60f));
        _leftColumn.RowStyles.Add(new RowStyle(SizeType.Percent, 40f));

        _timelineControl = new DailyTimelineControl
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 0, 0, ThemeSpacing.ItemGap)
        };
        _timelineControl.ViewAllClicked += (_, _) => NavigationRequested?.Invoke(this, "schedule");
        _timelineControl.PendingAttendanceClicked += (_, _) => NavigationRequested?.Invoke(this, "attendance");
        _timelineControl.QuickAttendanceClicked += (_, _) => NavigationRequested?.Invoke(this, "attendance");

        _weeklyStrip = new WeeklySummaryStripControl
        {
            Dock = DockStyle.Fill,
            Margin = Padding.Empty
        };

        _leftColumn.Controls.Add(_timelineControl, 0, 0);
        _leftColumn.Controls.Add(_weeklyStrip, 0, 1);

        // Sağ Sütun: Devamsızlık Riski (%62) + Yaklaşan Sınavlar (%38)
        _rightColumn = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        _rightColumn.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        _rightColumn.RowStyles.Add(new RowStyle(SizeType.Percent, 60f));
        _rightColumn.RowStyles.Add(new RowStyle(SizeType.Percent, 40f));

        _absenceRiskCard = new AbsenceRiskCardControl
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 0, 0, ThemeSpacing.ItemGap)
        };
        _absenceRiskCard.ViewAllClicked += (_, _) => NavigationRequested?.Invoke(this, "attendance");

        _examsCard = new CompactListCardControl
        {
            Dock = DockStyle.Fill,
            Margin = Padding.Empty
        };
        _examsCard.ViewAllClicked += (_, _) => NavigationRequested?.Invoke(this, "exams");

        _rightColumn.Controls.Add(_absenceRiskCard, 0, 0);
        _rightColumn.Controls.Add(_examsCard, 0, 1);

        _bodyRow.Controls.Add(_leftColumn, 0, 0);
        _bodyRow.Controls.Add(_rightColumn, 1, 0);
        _root.Controls.Add(_bodyRow, 0, 1);

        Controls.Add(_root);

        ApplyTheme();
        if (_dashboardService is null)
        {
            LoadPreviewData(DateTime.Now);
        }
        else
        {
            LoadLoadingState(DateTime.Now);
        }
        ThemePalette.AttachLazyTheme(this, ApplyTheme);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _toolTip.Dispose();
        }
        base.Dispose(disposing);
    }

    private void ApplyTheme()
    {
        var bg = ThemePalette.PageBackground;
        BackColor = bg;
        _root.BackColor = bg;
        _kpiRow.BackColor = bg;
        _bodyRow.BackColor = bg;
        _leftColumn.BackColor = bg;
        _rightColumn.BackColor = bg;
    }

    public Task RefreshDataAsync(DateTime? referenceNow = null)
        => RefreshDataInternalAsync(referenceNow ?? DateTime.Now);

    private async Task RefreshDataInternalAsync(DateTime now)
    {
        if (!_session.IsAuthenticated || _dashboardService is null || _courseService is null || _scheduleService is null || _attendanceService is null)
        {
            LoadPreviewData(now);
            return;
        }

        int userId = _session.CurrentUserId!.Value;
        var today = DateOnly.FromDateTime(now);
        var nowTime = TimeOnly.FromDateTime(now);

        var summary = await _dashboardService.GetSummaryAsync(userId, now);
        var courses = await _courseService.GetAllForUserAsync(userId);
        var weeklySlots = await _scheduleService.GetWeeklyScheduleAsync(userId);
        var todayRecords = (await _attendanceService.GetHistoryAsync(userId))
            .Where(r => r.SessionDate == today && r.ScheduleSlotId.HasValue)
            .Select(r => r.ScheduleSlotId!.Value)
            .ToHashSet();

        int totalAttended = courses.Sum(c => c.Stats.AttendedCount);
        int totalAbsent = courses.Sum(c => c.Stats.AbsentCount);
        double rate = (totalAttended + totalAbsent) > 0
            ? Math.Round(totalAttended * 100.0 / (totalAttended + totalAbsent), 1)
            : 100.0;

        _todayLessonsCard.SetIconKpi("schedule", summary.TodaySlots.Count.ToString(), "Bugünkü Ders", KpiCardTone.Primary);
        _pendingAttendanceCard.SetIconKpi("courses", courses.Count.ToString(), "Toplam Ders", KpiCardTone.NeutralInLight);
        _riskyCoursesCard.SetIconKpi(
            "warning",
            summary.RiskyCourses.Count.ToString(),
            "Riskli Ders",
            summary.RiskyCourses.Count > 0 ? KpiCardTone.Error : KpiCardTone.Primary);
        _attendanceRateCard.SetRingKpi(rate, "Devam Oranı");

        var timelineItems = summary.TodaySlots.Select(s =>
        {
            var status = LessonStatusHelper.Evaluate(
                s.StartTime,
                s.EndTime,
                nowTime,
                s.EffectiveReminderMinutes,
                todayRecords.Contains(s.Id));

            return new TimelineLessonItem(s.Id, $"{s.StartTime:HH\\:mm}", s.CourseName, s.Classroom ?? "Derslik belirtilmedi", status);
        }).ToList();

        var nextSlot = summary.TodaySlots.FirstOrDefault(s => s.StartTime > nowTime);
        bool hasPendingAttendance = summary.PendingAttendances.Count > 0;
        string calloutTitle = nextSlot is not null
            ? $"Sonraki dersine {LessonStatusHelper.FormatCountdownTurkish(Math.Max(1, (int)Math.Ceiling((nextSlot.StartTime - nowTime).TotalMinutes)))} kaldı."
            : (hasPendingAttendance
                ? $"Bugün kalan ders yok · {summary.PendingAttendances.Count} bekleyen yoklama var."
                : "Bugün için kalan ders bulunmuyor.");
        string calloutSub = nextSlot is not null
            ? $"{nextSlot.CourseName} · {nextSlot.Classroom ?? "Derslik"} ({nextSlot.StartTime:HH\\:mm})"
            : (hasPendingAttendance
                ? "Yoklama kaydı girilmemiş oturumlarını tek tıkla tamamlayabilirsin."
                : "Tüm ders oturumları tamamlandı.");

        _timelineControl.SetData(timelineItems, calloutTitle, calloutSub, showQuickAttendanceAction: nextSlot is not null || hasPendingAttendance);
        BindWeeklyStrip(now, weeklySlots.GroupBy(s => s.DayOfWeek).ToDictionary(g => g.Key, g => g.Count()));

        var riskItems = courses
            .OrderByDescending(c => c.Stats.RiskLevel)
            .ThenBy(c => c.Stats.RemainingAbsences)
            .Take(4)
            .Select(c => new AbsenceRiskItem(
                c.Id,
                c.Name,
                c.Stats.AbsentCount,
                c.Stats.MaxAllowedAbsences,
                c.Stats.RemainingAbsences,
                c.Stats.RiskLevel))
            .ToList();
        _absenceRiskCard.SetData(riskItems);

        var tr = new CultureInfo("tr-TR");
        var upcomingCombined = new List<(DateTime Due, CompactListItem Item)>();
        foreach (var e in summary.UpcomingExams)
        {
            var (badgeText, isOverdue, daysDiff) = LessonStatusHelper.FormatDeadlineBadge(e.ExamDate, now);
            string title = string.IsNullOrWhiteSpace(e.CourseName)
                ? e.Title
                : $"{e.Title} · {e.CourseName}";
            upcomingCombined.Add((e.ExamDate, new CompactListItem(
                title,
                $"Sınav · {e.ExamDate.ToString("dd MMMM · HH:mm", tr)}",
                badgeText,
                isOverdue || daysDiff <= 6 ? CompactBadgeTone.Critical : CompactBadgeTone.Info)));
        }
        foreach (var a in summary.PendingAssignments)
        {
            var (badgeText, isOverdue, daysDiff) = LessonStatusHelper.FormatDeadlineBadge(a.DueDate, now);
            CompactBadgeTone tone = isOverdue
                ? CompactBadgeTone.Critical
                : (daysDiff <= 4 ? CompactBadgeTone.Warning : CompactBadgeTone.Safe);
            upcomingCombined.Add((a.DueDate, new CompactListItem(
                a.Title,
                $"Ödev · {a.DueDate.ToString("dd MMMM · HH:mm", tr)}",
                badgeText,
                tone)));
        }

        var sortedUpcoming = upcomingCombined
            .OrderBy(x => x.Due)
            .Take(3)
            .Select(x => x.Item)
            .ToList();
        _examsCard.SetData("exams", "Yaklaşan Sınav ve Ödevler", sortedUpcoming);
    }

    private void LoadLoadingState(DateTime now)
    {
        _todayLessonsCard.SetIconKpi("schedule", "—", "Bugünkü Ders", KpiCardTone.Primary);
        _pendingAttendanceCard.SetIconKpi("courses", "—", "Toplam Ders", KpiCardTone.NeutralInLight);
        _riskyCoursesCard.SetIconKpi("warning", "—", "Riskli Ders", KpiCardTone.Primary);
        _attendanceRateCard.SetRingKpi(0, "Devam Oranı");
        _timelineControl.SetData(Array.Empty<TimelineLessonItem>(), "Veriler yükleniyor...", "Ders programınız senkronize ediliyor.", false);
        BindWeeklyStrip(now, new Dictionary<IsoDayOfWeek, int>());
        _absenceRiskCard.SetData(Array.Empty<AbsenceRiskItem>());
        _examsCard.SetData("exams", "Yaklaşan Sınav ve Ödevler", Array.Empty<CompactListItem>());
    }

    private void LoadPreviewData(DateTime now)
    {
        var nowTime = TimeOnly.FromDateTime(now);

        var rawPreviewSlots = new (int Id, TimeOnly Start, TimeOnly End, string Course, string Room, bool HasAttendance)[]
        {
            (1, new TimeOnly(9, 0), new TimeOnly(11, 0), "Veritabanı Yönetim Sistemleri", "Derslik 204", true),
            (2, new TimeOnly(11, 0), new TimeOnly(13, 0), "Nesne Tabanlı Programlama", "Laboratuvar 2", false),
            (3, new TimeOnly(14, 0), new TimeOnly(16, 0), "Lineer Cebir", "Derslik 105", true)
        };

        // Tüm durumlar ve geri sayım aynı 'now' kaynağından hesaplanır (selamlama ile sıfır çelişki)
        var previewLessons = rawPreviewSlots.Select(s => new TimelineLessonItem(
            s.Id,
            $"{s.Start:HH\\:mm}",
            s.Course,
            s.Room,
            LessonStatusHelper.Evaluate(s.Start, s.End, nowTime, reminderMinutes: 60, hasAttendanceRecord: s.HasAttendance)
        )).ToList();

        var previewRisks = new List<AbsenceRiskItem>
        {
            new(1, "İşletim Sistemleri", 4, 4, 0, AbsenceRiskLevel.Critical),
            new(2, "Veritabanı Yönetim Sistemleri", 3, 4, 1, AbsenceRiskLevel.Warning),
            new(3, "Nesne Tabanlı Programlama", 1, 4, 3, AbsenceRiskLevel.Safe),
            new(4, "Lineer Cebir", 0, 4, 4, AbsenceRiskLevel.Safe)
        };

        int pendingCount = previewLessons.Count(l => l.Status == DailyLessonStatus.PendingAttendance);
        int riskyCount = previewRisks.Count(r => r.RiskLevel >= AbsenceRiskLevel.Warning);

        _todayLessonsCard.SetIconKpi("schedule", previewLessons.Count.ToString(), "Bugünkü Ders", KpiCardTone.Primary);
        _pendingAttendanceCard.SetIconKpi("courses", previewRisks.Count.ToString(), "Toplam Ders", KpiCardTone.NeutralInLight);
        _riskyCoursesCard.SetIconKpi("warning", riskyCount.ToString(), "Riskli Ders", riskyCount > 0 ? KpiCardTone.Error : KpiCardTone.Primary);
        _attendanceRateCard.SetRingKpi(86, "Devam Oranı");

        var nextSlot = rawPreviewSlots.FirstOrDefault(s => s.Start > nowTime);
        string calloutTitle = nextSlot.Id != 0
            ? $"Sonraki dersine {LessonStatusHelper.FormatCountdownTurkish(Math.Max(1, (int)Math.Ceiling((nextSlot.Start - nowTime).TotalMinutes)))} kaldı."
            : (pendingCount > 0 ? $"Bugün {pendingCount} dersin yoklaması bekleniyor." : "Bugün için kalan ders bulunmuyor.");
        string calloutSub = nextSlot.Id != 0
            ? $"{nextSlot.Course} • {nextSlot.Room} ({nextSlot.Start:HH\\:mm})"
            : "Tüm ders saatleri tamamlandı • Yarınki programı Haftalık Program sekmesinden görebilirsin.";

        _timelineControl.SetData(previewLessons, calloutTitle, calloutSub);

        var sampleCounts = new Dictionary<IsoDayOfWeek, int>
        {
            [IsoDayOfWeek.Monday] = 4,
            [IsoDayOfWeek.Tuesday] = 4,
            [IsoDayOfWeek.Wednesday] = 3,
            [IsoDayOfWeek.Thursday] = 4,
            [IsoDayOfWeek.Friday] = previewLessons.Count,
            [IsoDayOfWeek.Saturday] = 0,
            [IsoDayOfWeek.Sunday] = 0
        };
        BindWeeklyStrip(now, sampleCounts);

        _absenceRiskCard.SetData(previewRisks);

        _examsCard.SetData("exams", "Yaklaşan Sınav ve Ödevler", new List<CompactListItem>
        {
            new("Matematik Finali", "Sınav • 18 Aralık • 10:00", "7 gün kaldı", CompactBadgeTone.Critical),
            new("NTP Dönem Projesi Teslimi", "Ödev • 20 Aralık • 23:59", "9 gün kaldı", CompactBadgeTone.Warning),
            new("Algoritmalar Finali", "Sınav • 25 Aralık • 14:00", "14 gün kaldı", CompactBadgeTone.Info)
        });
    }

    private void BindWeeklyStrip(DateTime now, Dictionary<IsoDayOfWeek, int> counts)
    {
        var tr = new CultureInfo("tr-TR");
        int offsetToMonday = ((int)now.DayOfWeek + 6) % 7;
        var monday = now.Date.AddDays(-offsetToMonday);
        var sunday = monday.AddDays(6);

        string[] shortNames = { "Pzt", "Sal", "Çar", "Per", "Cum", "Cmt", "Paz" };
        var days = new List<DaySummaryItem>(7);
        for (int i = 0; i < 7; i++)
        {
            var date = monday.AddDays(i);
            var iso = (IsoDayOfWeek)(i + 1);
            counts.TryGetValue(iso, out int count);
            days.Add(new DaySummaryItem(
                shortNames[i],
                date.ToString("d MMM", tr),
                count,
                date == now.Date));
        }

        string range = $"{monday.Day} – {sunday.ToString("d MMMM yyyy", tr)}";
        _weeklyStrip.SetData(range, days);
    }
}
