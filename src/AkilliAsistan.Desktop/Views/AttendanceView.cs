using System.Drawing.Drawing2D;
using AkilliAsistan.Core.Enums;
using AkilliAsistan.Core.Exceptions;
using AkilliAsistan.Core.Interfaces;
using AkilliAsistan.Desktop.Controls;
using AkilliAsistan.Desktop.Forms;
using AkilliAsistan.Desktop.Theme;
using AkilliAsistan.Services.DTOs;
using AkilliAsistan.Services.Interfaces;
using DevExpress.Utils.Svg;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Base;
using DevExpress.XtraGrid.Views.Grid;

namespace AkilliAsistan.Desktop.Views;

/// <summary>
/// Girilmemiş yoklamalar (tek tıkla Katıldım/Katılmadım/İptal) ve tüm yoklama geçmişi ekranı.
/// </summary>
public sealed class AttendanceView : XtraUserControl
{
    private readonly IUserSession _session;
    private readonly IAttendanceService? _attendanceService;
    private readonly ICourseService? _courseService;

    private readonly TableLayoutPanel _root;
    private readonly TableLayoutPanel _kpiStrip;
    private readonly AttendanceKpiCard _totalCoursesKpi;
    private readonly AttendanceKpiCard _exceededKpi;
    private readonly AttendanceKpiCard _warningKpi;
    private readonly AttendanceKpiCard _safeKpi;

    private readonly Panel _pendingHeader;
    private readonly LabelControl _pendingTitleLabel;
    private readonly SimpleButton _markAttendedBtn;
    private readonly SimpleButton _markAbsentBtn;
    private readonly SimpleButton _markExemptBtn;
    private readonly GridControl _pendingGrid;
    private readonly GridView _pendingView;

    private readonly Panel _historyHeader;
    private readonly LabelControl _historyTitleLabel;
    private readonly ComboBoxEdit _courseFilterCombo;
    private readonly SimpleButton _addManualBtn;
    private readonly SimpleButton _editHistoryBtn;
    private readonly SimpleButton _deleteHistoryBtn;
    private readonly GridControl _historyGrid;
    private readonly GridView _historyView;

    private IReadOnlyList<CourseSummaryDto> _courses = Array.Empty<CourseSummaryDto>();
    private bool _suppressFilterEvent;

    public event EventHandler? AttendanceChanged;

    public AttendanceView(
        IUserSession session,
        IAttendanceService? attendanceService = null,
        ICourseService? courseService = null)
    {
        _session = session;
        _attendanceService = attendanceService;
        _courseService = courseService;

        Dock = DockStyle.Fill;
        Padding = new Padding(ThemeSpacing.OuterMargin, 8, ThemeSpacing.OuterMargin, ThemeSpacing.OuterMargin);

        _root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        _root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        _root.RowStyles.Add(new RowStyle(SizeType.Absolute, 104f));
        _root.RowStyles.Add(new RowStyle(SizeType.Percent, 42f));
        _root.RowStyles.Add(new RowStyle(SizeType.Percent, 58f));

        // 0) Üst 4'lü Devamsızlık Özet Şeridi
        _kpiStrip = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 4,
            RowCount = 1,
            Margin = new Padding(0, 0, 0, ThemeSpacing.ItemGap),
            Padding = Padding.Empty
        };
        for (int i = 0; i < 4; i++)
        {
            _kpiStrip.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25f));
        }
        _kpiStrip.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

        _totalCoursesKpi = new AttendanceKpiCard("Takip Edilen Ders", "courses") { Dock = DockStyle.Fill, Margin = new Padding(0, 0, ThemeSpacing.ItemGap, 0) };
        _exceededKpi = new AttendanceKpiCard("Sınır Aşıldı", "bell") { Dock = DockStyle.Fill, Margin = new Padding(0, 0, ThemeSpacing.ItemGap, 0) };
        _warningKpi = new AttendanceKpiCard("Son Sınır / Dikkat", "clock") { Dock = DockStyle.Fill, Margin = new Padding(0, 0, ThemeSpacing.ItemGap, 0) };
        _safeKpi = new AttendanceKpiCard("Güvenli Ders", "attendance") { Dock = DockStyle.Fill, Margin = Padding.Empty };

        _kpiStrip.Controls.Add(_totalCoursesKpi, 0, 0);
        _kpiStrip.Controls.Add(_exceededKpi, 1, 0);
        _kpiStrip.Controls.Add(_warningKpi, 2, 0);
        _kpiStrip.Controls.Add(_safeKpi, 3, 0);

        // 1) Üst Kart: Girilmemiş Yoklamalar
        var pendingCard = new ModernCardPanel
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 0, 0, ThemeSpacing.ItemGap)
        };

        _pendingHeader = new Panel
        {
            Dock = DockStyle.Top,
            Height = 44,
            Padding = new Padding(0, 0, 0, 8)
        };

        _pendingTitleLabel = new LabelControl
        {
            Text = "Yoklaması Girilmemiş Oturumlar (Son 7 Gün)",
            Dock = DockStyle.Left,
            AutoSizeMode = LabelAutoSizeMode.Horizontal
        };
        _pendingTitleLabel.Appearance.Font = ThemeTypography.SectionTitle;
        _pendingTitleLabel.Appearance.Options.UseFont = true;
        _pendingTitleLabel.Appearance.Options.UseForeColor = true;

        var pendingActions = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            Width = 350,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            Padding = Padding.Empty
        };

        _markAttendedBtn = new SimpleButton { Text = "Katıldım", Width = 108, Margin = Padding.Empty, AllowFocus = false };
        _markAttendedBtn.ImageOptions.SvgImageSize = new Size(13, 13);
        _markAttendedBtn.Click += async (_, _) => await MarkPendingAsync(AttendanceStatus.Attended);

        _markAbsentBtn = new SimpleButton { Text = "Katılmadım", Width = 104, Margin = new Padding(0, 0, 8, 0), AllowFocus = false };
        _markAbsentBtn.Click += async (_, _) => await MarkPendingAsync(AttendanceStatus.Absent);

        _markExemptBtn = new SimpleButton { Text = "İptal / Muaf", Width = 106, Margin = new Padding(0, 0, 8, 0), AllowFocus = false };
        _markExemptBtn.Click += async (_, _) => await MarkPendingAsync(AttendanceStatus.CancelledOrExempt);

        pendingActions.Controls.Add(_markAttendedBtn);
        pendingActions.Controls.Add(_markAbsentBtn);
        pendingActions.Controls.Add(_markExemptBtn);

        _pendingHeader.Controls.Add(pendingActions);
        _pendingHeader.Controls.Add(_pendingTitleLabel);

        _pendingGrid = new GridControl { Dock = DockStyle.Fill };
        _pendingView = new GridView(_pendingGrid);
        _pendingGrid.MainView = _pendingView;
        _pendingGrid.ViewCollection.Add(_pendingView);
        ConfigurePendingColumns();

        pendingCard.Controls.Add(_pendingGrid);
        pendingCard.Controls.Add(_pendingHeader);

        // 2) Alt Kart: Yoklama Geçmişi
        var historyCard = new ModernCardPanel { Dock = DockStyle.Fill, Margin = Padding.Empty };

        _historyHeader = new Panel
        {
            Dock = DockStyle.Top,
            Height = 44,
            Padding = new Padding(0, 0, 0, 8)
        };

        _historyTitleLabel = new LabelControl
        {
            Text = "Yoklama Geçmişi",
            Dock = DockStyle.Left,
            AutoSizeMode = LabelAutoSizeMode.Horizontal
        };
        _historyTitleLabel.Appearance.Font = ThemeTypography.SectionTitle;
        _historyTitleLabel.Appearance.Options.UseFont = true;
        _historyTitleLabel.Appearance.Options.UseForeColor = true;

        var historyActions = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            Width = 560,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            Padding = Padding.Empty
        };

        _addManualBtn = new SimpleButton { Text = "Manuel Ekle", Width = 134, Margin = Padding.Empty, AllowFocus = false };
        _addManualBtn.ImageOptions.SvgImageSize = new Size(14, 14);
        _addManualBtn.ImageOptions.ImageToTextAlignment = ImageAlignToText.LeftCenter;
        _addManualBtn.ImageOptions.ImageToTextIndent = 6;
        _addManualBtn.Click += async (_, _) => await AddManualAsync();

        _editHistoryBtn = new SimpleButton { Text = "Düzenle", Width = 86, Margin = new Padding(0, 0, 8, 0), AllowFocus = false };
        _editHistoryBtn.Click += async (_, _) => await EditHistoryAsync();

        _deleteHistoryBtn = new SimpleButton { Text = "Sil", Width = 70, Margin = new Padding(0, 0, 8, 0), AllowFocus = false };
        _deleteHistoryBtn.Click += async (_, _) => await DeleteHistoryAsync();

        _courseFilterCombo = new ComboBoxEdit { Width = 220, Margin = new Padding(0, 0, 10, 0) };
        _courseFilterCombo.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        _courseFilterCombo.SelectedIndexChanged += async (_, _) =>
        {
            if (!_suppressFilterEvent)
            {
                await LoadHistoryOnlyAsync();
            }
        };

        historyActions.Controls.Add(_addManualBtn);
        historyActions.Controls.Add(_editHistoryBtn);
        historyActions.Controls.Add(_deleteHistoryBtn);
        historyActions.Controls.Add(_courseFilterCombo);

        _historyHeader.Controls.Add(historyActions);
        _historyHeader.Controls.Add(_historyTitleLabel);

        _historyGrid = new GridControl { Dock = DockStyle.Fill };
        _historyView = new GridView(_historyGrid);
        _historyGrid.MainView = _historyView;
        _historyGrid.ViewCollection.Add(_historyView);
        _historyView.CustomDrawCell += HistoryView_CustomDrawCell;
        _historyView.DoubleClick += async (_, _) => await EditHistoryAsync();
        ConfigureHistoryColumns();

        historyCard.Controls.Add(_historyGrid);
        historyCard.Controls.Add(_historyHeader);

        _root.Controls.Add(_kpiStrip, 0, 0);
        _root.Controls.Add(pendingCard, 0, 1);
        _root.Controls.Add(historyCard, 0, 2);
        Controls.Add(_root);

        ApplyTheme();
        ThemePalette.AttachLazyTheme(this, ApplyTheme);
    }

    private void ApplyTheme()
    {
        var p = ThemePalette.Current;
        BackColor = p.PageBackground;
        _root.BackColor = p.PageBackground;
        _kpiStrip.BackColor = p.PageBackground;

        _totalCoursesKpi.SetThemeColors(p.TextPrimary, p.Primary);
        _exceededKpi.SetThemeColors(p.CriticalFore, p.CriticalFore);
        _warningKpi.SetThemeColors(p.WarningFore, p.WarningFore);
        _safeKpi.SetThemeColors(p.Primary, p.Primary);

        _pendingHeader.BackColor = p.Surface;
        _pendingTitleLabel.Appearance.ForeColor = p.TextPrimary;
        foreach (Control c in _pendingHeader.Controls)
        {
            if (c is FlowLayoutPanel f) f.BackColor = p.Surface;
        }

        _historyHeader.BackColor = p.Surface;
        _historyTitleLabel.Appearance.ForeColor = p.TextPrimary;
        foreach (Control c in _historyHeader.Controls)
        {
            if (c is FlowLayoutPanel f) f.BackColor = p.Surface;
        }

        DesignSystem.StylePrimaryButton(_markAttendedBtn);
        _markAttendedBtn.ImageOptions.SvgImage = SvgIcons.Get("check", p.PrimaryTextOnAccent);
        DesignSystem.StyleDangerButton(_markAbsentBtn);
        DesignSystem.StyleSecondaryButton(_markExemptBtn);

        DesignSystem.StyleInput(_courseFilterCombo);
        DesignSystem.StylePrimaryButton(_addManualBtn);
        _addManualBtn.ImageOptions.SvgImage = SvgIcons.Get("plus", p.PrimaryTextOnAccent);
        DesignSystem.StyleSecondaryButton(_editHistoryBtn);
        DesignSystem.StyleDangerButton(_deleteHistoryBtn);

        DesignSystem.StyleGrid(_pendingGrid, _pendingView, highlightFocusedRow: true);
        DesignSystem.StyleGrid(_historyGrid, _historyView, highlightFocusedRow: true);
    }

    public async Task RefreshDataAsync()
    {
        if (!_session.IsAuthenticated || _attendanceService is null || _courseService is null)
        {
            return;
        }

        int userId = _session.CurrentUserId!.Value;
        _courses = await _courseService.GetAllForUserAsync(userId);

        _totalCoursesKpi.SetValue(_courses.Count);
        _exceededKpi.SetValue(_courses.Count(c => c.Stats.RiskLevel == AbsenceRiskLevel.Exceeded));
        _warningKpi.SetValue(_courses.Count(c => c.Stats.RiskLevel is AbsenceRiskLevel.Critical or AbsenceRiskLevel.Warning));
        _safeKpi.SetValue(_courses.Count(c => c.Stats.RiskLevel == AbsenceRiskLevel.Safe));

        _suppressFilterEvent = true;
        int prevIndex = _courseFilterCombo.SelectedIndex;
        _courseFilterCombo.Properties.Items.Clear();
        _courseFilterCombo.Properties.Items.Add("Tüm Dersler");
        foreach (var c in _courses)
        {
            _courseFilterCombo.Properties.Items.Add(c.Name);
        }
        _courseFilterCombo.SelectedIndex = prevIndex >= 0 && prevIndex < _courseFilterCombo.Properties.Items.Count ? prevIndex : 0;
        _suppressFilterEvent = false;

        var pending = await _attendanceService.GetPendingAttendancesAsync(userId, DateTime.Now, lookbackDays: 7);
        _pendingTitleLabel.Text = $"Yoklaması Girilmemiş Oturumlar ({pending.Count})";
        _pendingGrid.DataSource = pending.Select(p => new PendingGridRow(
            p.SessionDate.ToString("dd.MM.yyyy"),
            $"{p.StartTime:HH\\:mm} - {p.EndTime:HH\\:mm}",
            p.CourseName,
            p.Classroom ?? "-",
            p)).ToList();

        await LoadHistoryOnlyAsync();
    }

    private async Task LoadHistoryOnlyAsync()
    {
        if (!_session.IsAuthenticated || _attendanceService is null)
        {
            return;
        }

        int? filterCourseId = _courseFilterCombo.SelectedIndex > 0 && _courseFilterCombo.SelectedIndex - 1 < _courses.Count
            ? _courses[_courseFilterCombo.SelectedIndex - 1].Id
            : null;

        var records = await _attendanceService.GetHistoryAsync(_session.CurrentUserId!.Value, filterCourseId);
        _historyGrid.DataSource = records.Select(r => new HistoryGridRow(
            r.Id,
            r.SessionDate.ToString("dd.MM.yyyy"),
            r.CourseName,
            GetStatusLabel(r.Status),
            r.Note ?? "-",
            r.Status,
            r)).ToList();
    }

    private async Task MarkPendingAsync(AttendanceStatus status)
    {
        if (!_session.IsAuthenticated || _attendanceService is null)
        {
            return;
        }

        if (_pendingView.GetFocusedRow() is not PendingGridRow row)
        {
            XtraMessageBox.Show(FindForm(), "Lütfen üstteki listeden bir oturum seçin.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        await _attendanceService.RecordOrUpdateAsync(_session.CurrentUserId!.Value, new RecordAttendanceRequest(
            row.Source.CourseId,
            row.Source.ScheduleSlotId,
            row.Source.SessionDate,
            status,
            null));

        await RefreshDataAsync();
        AttendanceChanged?.Invoke(this, EventArgs.Empty);
    }

    private async Task AddManualAsync()
    {
        if (!_session.IsAuthenticated || _attendanceService is null)
        {
            return;
        }

        if (_courses.Count == 0)
        {
            XtraMessageBox.Show(FindForm(), "Yoklama eklemek için önce en az bir ders tanımlayın.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        using var dialog = new AttendanceEditDialog(_courses);
        if (dialog.ShowDialog(FindForm()) != DialogResult.OK)
        {
            return;
        }

        try
        {
            await _attendanceService.RecordOrUpdateAsync(_session.CurrentUserId!.Value, new RecordAttendanceRequest(
                dialog.SelectedCourseId,
                null,
                dialog.SelectedDate,
                dialog.SelectedStatus,
                dialog.Note));

            await RefreshDataAsync();
            AttendanceChanged?.Invoke(this, EventArgs.Empty);
        }
        catch (DomainException ex)
        {
            XtraMessageBox.Show(FindForm(), ex.Message, "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private async Task EditHistoryAsync()
    {
        if (!_session.IsAuthenticated || _attendanceService is null)
        {
            return;
        }

        if (_historyView.GetFocusedRow() is not HistoryGridRow row)
        {
            XtraMessageBox.Show(FindForm(), "Lütfen düzenlemek için geçmişten bir kayıt seçin.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        using var dialog = new AttendanceEditDialog(_courses, row.Source);
        if (dialog.ShowDialog(FindForm()) != DialogResult.OK)
        {
            return;
        }

        if (row.Source.ScheduleSlotId.HasValue)
        {
            await _attendanceService.RecordOrUpdateAsync(_session.CurrentUserId!.Value, new RecordAttendanceRequest(
                row.Source.CourseId,
                row.Source.ScheduleSlotId,
                row.Source.SessionDate,
                dialog.SelectedStatus,
                dialog.Note));
        }
        else
        {
            await _attendanceService.DeleteAsync(_session.CurrentUserId!.Value, row.Id);
            await _attendanceService.RecordOrUpdateAsync(_session.CurrentUserId!.Value, new RecordAttendanceRequest(
                row.Source.CourseId,
                null,
                row.Source.SessionDate,
                dialog.SelectedStatus,
                dialog.Note));
        }

        await RefreshDataAsync();
        AttendanceChanged?.Invoke(this, EventArgs.Empty);
    }

    private async Task DeleteHistoryAsync()
    {
        if (!_session.IsAuthenticated || _attendanceService is null)
        {
            return;
        }

        if (_historyView.GetFocusedRow() is not HistoryGridRow row)
        {
            XtraMessageBox.Show(FindForm(), "Lütfen silmek için bir kayıt seçin.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var confirm = XtraMessageBox.Show(
            FindForm(),
            $"{row.DateText} tarihli {row.CourseName} yoklama kaydını silmek istiyor musunuz?",
            "Silme Onayı",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning);

        if (confirm != DialogResult.Yes)
        {
            return;
        }

        await _attendanceService.DeleteAsync(_session.CurrentUserId!.Value, row.Id);
        await RefreshDataAsync();
        AttendanceChanged?.Invoke(this, EventArgs.Empty);
    }

    private void ConfigurePendingColumns()
    {
        _pendingView.Columns.Clear();
        _pendingView.Columns.AddVisible(nameof(PendingGridRow.DateText), "Tarih").Width = 110;
        _pendingView.Columns.AddVisible(nameof(PendingGridRow.TimeRange), "Saat").Width = 120;
        _pendingView.Columns.AddVisible(nameof(PendingGridRow.CourseName), "Ders").Width = 260;
        _pendingView.Columns.AddVisible(nameof(PendingGridRow.Classroom), "Sınıf").Width = 150;
        _pendingView.OptionsView.ColumnAutoWidth = true;
    }

    private void ConfigureHistoryColumns()
    {
        _historyView.Columns.Clear();
        _historyView.Columns.AddVisible(nameof(HistoryGridRow.DateText), "Tarih").Width = 110;
        _historyView.Columns.AddVisible(nameof(HistoryGridRow.CourseName), "Ders").Width = 240;
        _historyView.Columns.AddVisible(nameof(HistoryGridRow.StatusText), "Durum").Width = 130;
        _historyView.Columns.AddVisible(nameof(HistoryGridRow.Note), "Not").Width = 220;
        _historyView.OptionsView.ColumnAutoWidth = true;
    }

    private void HistoryView_CustomDrawCell(object sender, RowCellCustomDrawEventArgs e)
    {
        if (e.Column.FieldName != nameof(HistoryGridRow.StatusText))
        {
            return;
        }

        if (_historyView.GetRow(e.RowHandle) is HistoryGridRow row)
        {
            var p = ThemePalette.Current;
            (Color back, Color fore) = row.Status switch
            {
                AttendanceStatus.Attended => (p.SafeBack, p.SafeFore),
                AttendanceStatus.Absent => (p.CriticalBack, p.CriticalFore),
                _ => (p.InfoBack, p.InfoFore)
            };
            DesignSystem.DrawStatusPill(e, row.StatusText, back, fore);
        }
    }

    private static string GetStatusLabel(AttendanceStatus status) => status switch
    {
        AttendanceStatus.Attended => "Katıldım",
        AttendanceStatus.Absent => "Katılmadım",
        AttendanceStatus.CancelledOrExempt => "İptal / Muaf",
        _ => "-"
    };

    private sealed record PendingGridRow(
        string DateText,
        string TimeRange,
        string CourseName,
        string Classroom,
        PendingAttendanceItemDto Source);

    private sealed record HistoryGridRow(
        int Id,
        string DateText,
        string CourseName,
        string StatusText,
        string Note,
        AttendanceStatus Status,
        AttendanceRecordDto Source);

    private sealed class AttendanceKpiCard : Control
    {
        private readonly string _title;
        private readonly string _iconKey;
        private int _value;
        private Color _valueColor;
        private Color _iconColor;

        public AttendanceKpiCard(string title, string iconKey)
        {
            _title = title;
            _iconKey = iconKey;
            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw,
                true);
        }

        public void SetValue(int value)
        {
            _value = value;
            Invalidate();
        }

        public void SetThemeColors(Color valueColor, Color iconColor)
        {
            _valueColor = valueColor;
            _iconColor = iconColor;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            var p = ThemePalette.Current;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(p.PageBackground);

            var rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using var path = ModernCardPanel.CreateRoundedPath(rect, ThemeSpacing.CardCornerRadius);
            using var fill = new SolidBrush(p.Surface);
            using var border = new Pen(p.Border, 1f);
            g.FillPath(fill, path);
            g.DrawPath(border, path);

            int textW = Math.Max(40, Width - 56);
            var measureFlags = TextFormatFlags.Left | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine;
            Size titleSize = TextRenderer.MeasureText(g, _title, ThemeTypography.Caption, new Size(textW, 40), measureFlags);
            string valueText = _value.ToString();
            Size valueSize = TextRenderer.MeasureText(g, valueText, ThemeTypography.KpiValue, new Size(textW, 80), measureFlags);

            int titleH = titleSize.Height + 2;
            int valueH = valueSize.Height + 6;
            int gap = 2;
            int topY = Math.Max(8, (Height - (titleH + gap + valueH)) / 2);

            TextRenderer.DrawText(
                g,
                _title,
                ThemeTypography.Caption,
                new Rectangle(16, topY, textW, titleH),
                p.TextSecondary,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);

            TextRenderer.DrawText(
                g,
                valueText,
                ThemeTypography.KpiValue,
                new Rectangle(16, topY + titleH + gap, textW, valueH),
                _valueColor == Color.Empty ? p.TextPrimary : _valueColor,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

            var svg = SvgIcons.Get(_iconKey, _iconColor == Color.Empty ? p.Primary : _iconColor);
            using var bmp = SvgBitmap.Create(svg).Render(new Size(20, 20), null);
            g.DrawImage(bmp, Width - 36, (Height - 20) / 2, 20, 20);
        }
    }
}
