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
        _pendingAttendanceCard.CardClicked += (_, _) => NavigationRequested?.Invoke(this, "attendance");
        _riskyCoursesCard.CardClicked += (_, _) => NavigationRequested?.Invoke(this, "courses");
        _attendanceRateCard.CardClicked += (_, _) => NavigationRequested?.Invoke(this, "attendance");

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
        _leftColumn.RowStyles.Add(new RowStyle(SizeType.Percent, 64f));
        _leftColumn.RowStyles.Add(new RowStyle(SizeType.Percent, 36f));

        _timelineControl = new DailyTimelineControl
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 0, 0, ThemeSpacing.ItemGap)
        };
        _timelineControl.ViewAllClicked += (_, _) => NavigationRequested?.Invoke(this, "schedule");
        _timelineControl.PendingAttendanceClicked += (_, _) => NavigationRequested?.Invoke(this, "attendance");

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
        _rightColumn.RowStyles.Add(new RowStyle(SizeType.Percent, 62f));
        _rightColumn.RowStyles.Add(new RowStyle(SizeType.Percent, 38f));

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
        LoadPreviewData();
        ThemePalette.ThemeChanged += OnThemeChanged;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            ThemePalette.ThemeChanged -= OnThemeChanged;
        }
        base.Dispose(disposing);
    }

    private void OnThemeChanged(object? sender, EventArgs e) => ApplyTheme();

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

    public async Task RefreshDataAsync()
    {
        if (!_session.IsAuthenticated || _dashboardService is null || _courseService is null || _scheduleService is null || _attendanceService is null)
        {
            LoadPreviewData();
            return;
        }

        int userId = _session.CurrentUserId!.Value;
        var now = DateTime.Now;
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
            ? Math.Round(totalAttended * 100.0 / (totalAttended + totalAbsent), 0)
            : 100;

        _todayLessonsCard.SetIconKpi("schedule", summary.TodaySlots.Count.ToString(), "Bugünkü Ders");
        _pendingAttendanceCard.SetIconKpi("attendance", summary.PendingAttendances.Count.ToString(), "Yoklama Bekliyor");
        _riskyCoursesCard.SetIconKpi("courses", summary.RiskyCourses.Count.ToString(), "Riskli Ders");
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
        string calloutTitle = nextSlot is not null
            ? $"Sonraki dersine {Math.Max(1, (int)Math.Ceiling((nextSlot.StartTime - nowTime).TotalMinutes))} dakika kaldı."
            : "Bugün için kalan ders bulunmuyor.";
        string calloutSub = nextSlot is not null
            ? $"{nextSlot.CourseName} • {nextSlot.Classroom ?? "Derslik"} ({nextSlot.StartTime:HH\\:mm})"
            : "Tüm ders oturumları tamamlandı.";

        _timelineControl.SetData(timelineItems, calloutTitle, calloutSub);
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
        var examItems = summary.UpcomingExams.Take(3).Select(e =>
        {
            int daysLeft = Math.Max(0, (e.ExamDate.Date - now.Date).Days);
            return new CompactListItem(
                e.Title,
                e.ExamDate.ToString("dd MMMM yyyy • HH:mm", tr),
                $"{daysLeft} gün kaldı",
                daysLeft <= 7 ? CompactBadgeTone.Critical : CompactBadgeTone.Info);
        }).ToList();
        _examsCard.SetData("exams", "Yaklaşan Sınavlar", examItems);
    }

    private void LoadPreviewData()
    {
        var now = DateTime.Now;

        var previewLessons = new List<TimelineLessonItem>
        {
            new(1, "09:00", "Veritabanı Yönetim Sistemleri", "Derslik 204", DailyLessonStatus.PendingAttendance),
            new(2, "11:00", "Nesne Tabanlı Programlama", "Laboratuvar 2", DailyLessonStatus.UpcomingSoon),
            new(3, "14:00", "Lineer Cebir", "Derslik 105", DailyLessonStatus.Planned)
        };

        var previewRisks = new List<AbsenceRiskItem>
        {
            new(1, "İşletim Sistemleri", 4, 4, 0, AbsenceRiskLevel.Critical),
            new(2, "Veritabanı Yönetim Sistemleri", 3, 4, 1, AbsenceRiskLevel.Warning),
            new(3, "Nesne Tabanlı Programlama", 1, 4, 3, AbsenceRiskLevel.Safe),
            new(4, "Lineer Cebir", 0, 4, 4, AbsenceRiskLevel.Safe)
        };

        int pendingCount = previewLessons.Count(l => l.Status == DailyLessonStatus.PendingAttendance);
        int riskyCount = previewRisks.Count(r => r.RiskLevel >= AbsenceRiskLevel.Warning);

        // KPI'lar listedeki gerçek kayıtlardan hesaplanır (sıfır veri tutarsızlığı)
        _todayLessonsCard.SetIconKpi("schedule", previewLessons.Count.ToString(), "Bugünkü Ders");
        _pendingAttendanceCard.SetIconKpi("attendance", pendingCount.ToString(), "Yoklama Bekliyor");
        _riskyCoursesCard.SetIconKpi("courses", riskyCount.ToString(), "Riskli Ders");
        _attendanceRateCard.SetRingKpi(86, "Devam Oranı");

        _timelineControl.SetData(
            previewLessons,
            "Sonraki dersine 45 dakika kaldı.",
            "Nesne Tabanlı Programlama • Laboratuvar 2 (11:00)");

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

        _examsCard.SetData("exams", "Yaklaşan Sınavlar", new List<CompactListItem>
        {
            new("Matematik", "18 Aralık 2026 • 10:00", "7 gün kaldı", CompactBadgeTone.Critical),
            new("Algoritmalar", "25 Aralık 2026 • 14:00", "14 gün kaldı", CompactBadgeTone.Info)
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
