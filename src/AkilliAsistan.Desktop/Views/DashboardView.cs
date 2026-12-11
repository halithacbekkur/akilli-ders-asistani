using System.Globalization;
using AkilliAsistan.Core.Enums;
using AkilliAsistan.Core.Interfaces;
using AkilliAsistan.Desktop.Controls;
using AkilliAsistan.Desktop.Theme;
using AkilliAsistan.Services.Interfaces;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Base;
using DevExpress.XtraGrid.Views.Grid;

namespace AkilliAsistan.Desktop.Views;

/// <summary>
/// Aşama 4 örnek ekranı: Genel Bakış (Dashboard).
/// Merkezi Design System kurallarıyla KPI kartları, günün dersleri, devamsızlık özeti ve yaklaşan etkinlikleri gösterir.
/// </summary>
public sealed class DashboardView : XtraUserControl
{
    private readonly IUserSession _session;
    private readonly IDashboardService? _dashboardService;
    private readonly ICourseService? _courseService;

    private readonly KpiCardControl _todayLessonsCard;
    private readonly KpiCardControl _pendingAttendanceCard;
    private readonly KpiCardControl _riskyCoursesCard;
    private readonly KpiCardControl _upcomingItemsCard;

    private readonly LabelControl _todayDateLabel;
    private readonly LabelControl _previewBannerLabel;

    private readonly GridControl _todayGrid;
    private readonly GridView _todayGridView;
    private readonly GridControl _absenceGrid;
    private readonly GridView _absenceGridView;
    private readonly GridControl _upcomingGrid;
    private readonly GridView _upcomingGridView;

    public DashboardView(
        IUserSession session,
        IDashboardService? dashboardService = null,
        ICourseService? courseService = null)
    {
        _session = session;
        _dashboardService = dashboardService;
        _courseService = courseService;

        Dock = DockStyle.Fill;
        BackColor = ThemePalette.PageBackground;
        Padding = new Padding(ThemeSpacing.OuterMargin);

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            BackColor = ThemePalette.PageBackground,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 22f));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 128f));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

        // İnce durum satırı
        _previewBannerLabel = new LabelControl
        {
            Dock = DockStyle.Fill,
            AutoSizeMode = LabelAutoSizeMode.None
        };
        _previewBannerLabel.Appearance.Font = ThemeTypography.Caption;
        _previewBannerLabel.Appearance.ForeColor = ThemePalette.TextSecondary;
        _previewBannerLabel.Appearance.Options.UseFont = true;
        _previewBannerLabel.Appearance.Options.UseForeColor = true;
        _previewBannerLabel.Appearance.TextOptions.VAlignment = VertAlignment.Center;
        root.Controls.Add(_previewBannerLabel, 0, 0);

        // 4 KPI Kartı satırı
        var kpiRow = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 4,
            RowCount = 1,
            BackColor = ThemePalette.PageBackground,
            Margin = new Padding(0, ThemeSpacing.Unit, 0, ThemeSpacing.ItemGap),
            Padding = Padding.Empty
        };
        for (int i = 0; i < 4; i++)
        {
            kpiRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25f));
        }
        kpiRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

        _todayLessonsCard = new KpiCardControl { Dock = DockStyle.Fill, Margin = new Padding(0, 0, ThemeSpacing.ItemGap, 0) };
        _pendingAttendanceCard = new KpiCardControl { Dock = DockStyle.Fill, Margin = new Padding(0, 0, ThemeSpacing.ItemGap, 0) };
        _riskyCoursesCard = new KpiCardControl { Dock = DockStyle.Fill, Margin = new Padding(0, 0, ThemeSpacing.ItemGap, 0) };
        _upcomingItemsCard = new KpiCardControl { Dock = DockStyle.Fill, Margin = Padding.Empty };

        kpiRow.Controls.Add(_todayLessonsCard, 0, 0);
        kpiRow.Controls.Add(_pendingAttendanceCard, 1, 0);
        kpiRow.Controls.Add(_riskyCoursesCard, 2, 0);
        kpiRow.Controls.Add(_upcomingItemsCard, 3, 0);
        root.Controls.Add(kpiRow, 0, 1);

        // Alt 2 sütunlu alan (%56 sol / %44 sağ)
        var mainGrid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = ThemePalette.PageBackground,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        mainGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 56f));
        mainGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 44f));
        mainGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

        // Sol kart: Bugünün Ders Programı
        (_todayGrid, _todayGridView) = CreateStyledGrid();
        _todayGridView.CustomDrawCell += TodayGridView_CustomDrawCell;

        _todayDateLabel = CreateRightAccessory(DateTime.Now.ToString("dd MMMM yyyy, dddd", new CultureInfo("tr-TR")));
        var todayCard = BuildSectionCard("Bugünün Ders Programı", _todayDateLabel, _todayGrid);
        todayCard.Margin = new Padding(0, 0, ThemeSpacing.ItemGap, 0);

        // Sağ sütun: Üstte Devamsızlık Durumu (%56), Altta Yaklaşan Sınavlar & Ödevler (%44)
        var rightStack = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            BackColor = ThemePalette.PageBackground,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        rightStack.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        rightStack.RowStyles.Add(new RowStyle(SizeType.Percent, 56f));
        rightStack.RowStyles.Add(new RowStyle(SizeType.Percent, 44f));

        (_absenceGrid, _absenceGridView) = CreateStyledGrid();
        _absenceGridView.CustomDrawCell += AbsenceGridView_CustomDrawCell;

        var absenceSub = CreateRightAccessory("1 oturum = 1 devamsızlık");
        var absenceCard = BuildSectionCard("Devamsızlık Durumu", absenceSub, _absenceGrid);
        absenceCard.Margin = new Padding(0, 0, 0, ThemeSpacing.ItemGap);

        (_upcomingGrid, _upcomingGridView) = CreateStyledGrid();
        _upcomingGridView.CustomDrawCell += UpcomingGridView_CustomDrawCell;

        var upcomingSub = CreateRightAccessory("Önümüzdeki 14 gün");
        var upcomingCard = BuildSectionCard("Yaklaşan Sınav ve Ödevler", upcomingSub, _upcomingGrid);
        upcomingCard.Margin = Padding.Empty;

        rightStack.Controls.Add(absenceCard, 0, 0);
        rightStack.Controls.Add(upcomingCard, 0, 1);

        mainGrid.Controls.Add(todayCard, 0, 0);
        mainGrid.Controls.Add(rightStack, 1, 0);
        root.Controls.Add(mainGrid, 0, 2);

        Controls.Add(root);

        ConfigureTodayGridColumns();
        ConfigureAbsenceGridColumns();
        ConfigureUpcomingGridColumns();
        LoadPreviewData();
    }

    public async Task RefreshDataAsync()
    {
        _todayDateLabel.Text = DateTime.Now.ToString("dd MMMM yyyy, dddd", new CultureInfo("tr-TR"));

        if (!_session.IsAuthenticated || _dashboardService is null || _courseService is null)
        {
            LoadPreviewData();
            return;
        }

        int userId = _session.CurrentUserId!.Value;
        var now = DateTime.Now;
        var summary = await _dashboardService.GetSummaryAsync(userId, now);
        var courses = await _courseService.GetAllForUserAsync(userId);

        _previewBannerLabel.Text = $"Hoş geldiniz, {_session.CurrentUserFullName} — Neon PostgreSQL verileri güncel.";

        _todayLessonsCard.SetData("Bugünkü Dersler", summary.TodaySlots.Count.ToString(), "Planlı oturum sayısı", ThemePalette.Primary);
        _pendingAttendanceCard.SetData("Girilmemiş Yoklama", summary.PendingAttendances.Count.ToString(), "Son 7 günde bekleyen", summary.PendingAttendances.Count > 0 ? ThemePalette.WarningFore : ThemePalette.TextPrimary);
        _riskyCoursesCard.SetData("Riskli Dersler", summary.RiskyCourses.Count.ToString(), "Dikkat veya sınırda", summary.RiskyCourses.Count > 0 ? ThemePalette.CriticalFore : ThemePalette.SafeFore);
        _upcomingItemsCard.SetData("Yaklaşan Sınav / Ödev", (summary.UpcomingExams.Count + summary.PendingAssignments.Count).ToString(), $"{summary.UpcomingExams.Count} sınav, {summary.PendingAssignments.Count} ödev");

        _todayGrid.DataSource = summary.TodaySlots.Select(s => new TodayLessonRow(
            $"{s.StartTime:HH\\:mm} - {s.EndTime:HH\\:mm}",
            s.CourseName,
            s.Classroom ?? "-",
            $"{s.EffectiveReminderMinutes} dk önce",
            TimeOnly.FromDateTime(now) >= s.EndTime ? "Tamamlandı" : (TimeOnly.FromDateTime(now) >= s.StartTime ? "Devam Ediyor" : "Yaklaşıyor")
        )).ToList();

        _absenceGrid.DataSource = courses.Select(c => new AbsenceOverviewRow(
            c.Name,
            $"{c.Stats.AbsentCount} / {c.Stats.MaxAllowedAbsences}",
            Math.Max(0, c.Stats.RemainingAbsences).ToString(),
            DesignSystem.GetRiskLabel(c.Stats.RiskLevel),
            c.Stats.RiskLevel
        )).ToList();

        var upcoming = new List<UpcomingItemRow>();
        upcoming.AddRange(summary.UpcomingExams.Select(e => new UpcomingItemRow("Sınav", e.Title, e.ExamDate.ToString("dd MMM HH:mm", new CultureInfo("tr-TR")))));
        upcoming.AddRange(summary.PendingAssignments.Take(5).Select(a => new UpcomingItemRow("Ödev", a.Title, a.DueDate.ToString("dd MMM HH:mm", new CultureInfo("tr-TR")))));
        _upcomingGrid.DataSource = upcoming;
    }

    private void LoadPreviewData()
    {
        _previewBannerLabel.Text = "Önizleme modu (Aşama 4 tasarım değerlendirmesi) — Giriş ekranı ve canlı CRUD Aşama 5'te bağlanacaktır.";

        _todayLessonsCard.SetData("Bugünkü Dersler", "3", "Planlı oturum sayısı", ThemePalette.Primary);
        _pendingAttendanceCard.SetData("Girilmemiş Yoklama", "1", "Cuma 09:00 oturumu bekliyor", ThemePalette.WarningFore);
        _riskyCoursesCard.SetData("Riskli Dersler", "2", "1 dikkat, 1 son sınır", ThemePalette.CriticalFore);
        _upcomingItemsCard.SetData("Yaklaşan Sınav / Ödev", "4", "2 sınav, 2 bekleyen ödev");

        _todayGrid.DataSource = new List<TodayLessonRow>
        {
            new("09:00 - 11:00", "Nesne Tabanlı Programlama", "A Blok 306", "60 dk önce", "Yoklama Bekliyor"),
            new("13:00 - 15:00", "Veri Tabanı Yönetim Sistemleri", "B Blok Lab-2", "30 dk önce", "Devam Ediyor"),
            new("15:30 - 17:30", "Veri Yapıları ve Algoritmalar", "A Blok 204", "60 dk önce", "Yaklaşıyor")
        };

        _absenceGrid.DataSource = new List<AbsenceOverviewRow>
        {
            new("Nesne Tabanlı Programlama", "1 / 4", "3", DesignSystem.GetRiskLabel(AbsenceRiskLevel.Safe), AbsenceRiskLevel.Safe),
            new("Veri Tabanı Yönetim Sistemleri", "3 / 4", "1", DesignSystem.GetRiskLabel(AbsenceRiskLevel.Warning), AbsenceRiskLevel.Warning),
            new("İşletim Sistemleri", "4 / 4", "0", DesignSystem.GetRiskLabel(AbsenceRiskLevel.Critical), AbsenceRiskLevel.Critical),
            new("Veri Yapıları ve Algoritmalar", "0 / 4", "4", DesignSystem.GetRiskLabel(AbsenceRiskLevel.Safe), AbsenceRiskLevel.Safe)
        };

        _upcomingGrid.DataSource = new List<UpcomingItemRow>
        {
            new("Sınav", "Veri Tabanı Final Sınavı", "18 Ara 10:00"),
            new("Ödev", "NTP Dönem Projesi Teslimi", "20 Ara 23:59"),
            new("Sınav", "İşletim Sistemleri Finali", "22 Ara 13:30")
        };
    }

    private static (GridControl Grid, GridView View) CreateStyledGrid()
    {
        var grid = new GridControl { Dock = DockStyle.Fill };
        var view = new GridView(grid);
        grid.MainView = view;
        grid.ViewCollection.Add(view);
        DesignSystem.StyleGrid(grid, view, highlightFocusedRow: false);
        return (grid, view);
    }

    private static LabelControl CreateRightAccessory(string text)
    {
        var label = new LabelControl
        {
            Text = text,
            Dock = DockStyle.Right,
            AutoSizeMode = LabelAutoSizeMode.Horizontal,
            Padding = new Padding(8, 0, 2, 0)
        };
        label.Appearance.Font = ThemeTypography.Caption;
        label.Appearance.ForeColor = ThemePalette.TextSecondary;
        label.Appearance.Options.UseFont = true;
        label.Appearance.Options.UseForeColor = true;
        label.Appearance.TextOptions.VAlignment = VertAlignment.Center;
        return label;
    }

    private static ModernCardPanel BuildSectionCard(string title, Control rightAccessory, Control bodyControl)
    {
        var card = new ModernCardPanel { Dock = DockStyle.Fill };

        var header = new Panel
        {
            Dock = DockStyle.Top,
            Height = 34,
            BackColor = ThemePalette.Surface,
            Padding = new Padding(0, 0, 0, ThemeSpacing.Unit)
        };

        var titleLabel = new LabelControl
        {
            Text = title,
            Dock = DockStyle.Left,
            AutoSizeMode = LabelAutoSizeMode.Horizontal
        };
        titleLabel.Appearance.Font = ThemeTypography.SectionTitle;
        titleLabel.Appearance.ForeColor = ThemePalette.TextPrimary;
        titleLabel.Appearance.Options.UseFont = true;
        titleLabel.Appearance.Options.UseForeColor = true;
        titleLabel.Appearance.TextOptions.VAlignment = VertAlignment.Center;

        header.Controls.Add(titleLabel);
        header.Controls.Add(rightAccessory);

        card.Controls.Add(bodyControl);
        card.Controls.Add(header);
        return card;
    }

    private void ConfigureTodayGridColumns()
    {
        _todayGridView.Columns.Clear();
        _todayGridView.Columns.AddVisible(nameof(TodayLessonRow.TimeRange), "Saat").Width = 105;
        _todayGridView.Columns.AddVisible(nameof(TodayLessonRow.CourseName), "Ders").Width = 210;
        _todayGridView.Columns.AddVisible(nameof(TodayLessonRow.Classroom), "Sınıf").Width = 105;
        _todayGridView.Columns.AddVisible(nameof(TodayLessonRow.Reminder), "Hatırlatma").Width = 90;
        _todayGridView.Columns.AddVisible(nameof(TodayLessonRow.Status), "Durum").Width = 135;
        _todayGridView.OptionsView.ColumnAutoWidth = true;
    }

    private void ConfigureAbsenceGridColumns()
    {
        _absenceGridView.Columns.Clear();
        _absenceGridView.Columns.AddVisible(nameof(AbsenceOverviewRow.CourseName), "Ders").Width = 190;
        _absenceGridView.Columns.AddVisible(nameof(AbsenceOverviewRow.UsedOfMax), "Kullanılan").Width = 80;
        _absenceGridView.Columns.AddVisible(nameof(AbsenceOverviewRow.Remaining), "Kalan").Width = 60;
        _absenceGridView.Columns.AddVisible(nameof(AbsenceOverviewRow.RiskLabel), "Durum").Width = 105;
        _absenceGridView.OptionsView.ColumnAutoWidth = true;
    }

    private void ConfigureUpcomingGridColumns()
    {
        _upcomingGridView.Columns.Clear();
        _upcomingGridView.Columns.AddVisible(nameof(UpcomingItemRow.Category), "Tür").Width = 75;
        _upcomingGridView.Columns.AddVisible(nameof(UpcomingItemRow.Title), "Başlık").Width = 220;
        _upcomingGridView.Columns.AddVisible(nameof(UpcomingItemRow.DateText), "Tarih").Width = 115;
        _upcomingGridView.OptionsView.ColumnAutoWidth = true;
    }

    private void TodayGridView_CustomDrawCell(object sender, RowCellCustomDrawEventArgs e)
    {
        if (e.Column.FieldName != nameof(TodayLessonRow.Status))
        {
            return;
        }

        string status = e.CellValue?.ToString() ?? string.Empty;
        (Color back, Color fore) = status switch
        {
            "Yoklama Bekliyor" => (ThemePalette.WarningBack, ThemePalette.WarningFore),
            "Devam Ediyor" => (ThemePalette.PrimarySoft, ThemePalette.Primary),
            "Tamamlandı" => (ThemePalette.SafeBack, ThemePalette.SafeFore),
            _ => (ThemePalette.SurfaceHover, ThemePalette.TextSecondary)
        };

        DesignSystem.DrawStatusPill(e, status, back, fore);
    }

    private void AbsenceGridView_CustomDrawCell(object sender, RowCellCustomDrawEventArgs e)
    {
        if (e.Column.FieldName != nameof(AbsenceOverviewRow.RiskLabel))
        {
            return;
        }

        if (_absenceGridView.GetRow(e.RowHandle) is AbsenceOverviewRow row)
        {
            var (back, fore) = DesignSystem.GetRiskColors(row.RiskLevel);
            DesignSystem.DrawStatusPill(e, row.RiskLabel, back, fore);
        }
    }

    private void UpcomingGridView_CustomDrawCell(object sender, RowCellCustomDrawEventArgs e)
    {
        if (e.Column.FieldName != nameof(UpcomingItemRow.Category))
        {
            return;
        }

        string category = e.CellValue?.ToString() ?? string.Empty;
        (Color back, Color fore) = category == "Sınav"
            ? (ThemePalette.CriticalBack, ThemePalette.CriticalFore)
            : (ThemePalette.PrimarySoft, ThemePalette.Primary);

        DesignSystem.DrawStatusPill(e, category, back, fore);
    }

    private sealed record TodayLessonRow(
        string TimeRange,
        string CourseName,
        string Classroom,
        string Reminder,
        string Status);

    private sealed record AbsenceOverviewRow(
        string CourseName,
        string UsedOfMax,
        string Remaining,
        string RiskLabel,
        AbsenceRiskLevel RiskLevel);

    private sealed record UpcomingItemRow(
        string Category,
        string Title,
        string DateText);
}
