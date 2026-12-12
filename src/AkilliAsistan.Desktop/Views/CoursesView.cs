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
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Base;
using DevExpress.XtraGrid.Views.Grid;

namespace AkilliAsistan.Desktop.Views;

/// <summary>
/// Stitch tasarımına uygun Dersler ekranı:
/// İkonlu arama, çerçeveli durum filtreleri, 6 sütunlu 2 satırlı tablo ve satır içi düzenle/sil ikonları.
/// </summary>
public sealed class CoursesView : XtraUserControl
{
    private readonly IUserSession _session;
    private readonly ICourseService? _courseService;
    private readonly IScheduleService? _scheduleService;

    private readonly Panel _toolbarPanel;
    private readonly Panel _searchBox;
    private readonly Panel _searchIconPanel;
    private readonly TextEdit _searchEdit;
    private readonly Panel _filterContainer;
    private readonly FlowLayoutPanel _filterButtonsPanel;
    private readonly SimpleButton _filterAllBtn;
    private readonly SimpleButton _filterSafeBtn;
    private readonly SimpleButton _filterWarningBtn;
    private readonly SimpleButton _filterCriticalBtn;
    private readonly SimpleButton _addButton;

    private readonly GridControl _grid;
    private readonly GridView _gridView;

    private IReadOnlyList<CourseSummaryDto> _allCourses = Array.Empty<CourseSummaryDto>();
    private IReadOnlyList<ScheduleSlotDto> _allSlots = Array.Empty<ScheduleSlotDto>();
    private string _activeRiskFilter = "all";
    private bool _searchFocused;

    public event EventHandler? CoursesChanged;

    public CoursesView(
        IUserSession session,
        ICourseService? courseService = null,
        IScheduleService? scheduleService = null)
    {
        _session = session;
        _courseService = courseService;
        _scheduleService = scheduleService;

        Dock = DockStyle.Fill;
        Padding = new Padding(ThemeSpacing.OuterMargin, 8, ThemeSpacing.OuterMargin, ThemeSpacing.OuterMargin);

        // Üst arama + filtre + yeni ders çubuğu
        _toolbarPanel = new Panel
        {
            Dock = DockStyle.Top,
            Height = 48,
            Padding = new Padding(0, 0, 0, ThemeSpacing.ItemGap)
        };

        // Sol: İkonlu arama kutusu
        _searchBox = new Panel
        {
            Dock = DockStyle.Left,
            Width = 340,
            Padding = new Padding(10, 6, 10, 6)
        };
        _searchBox.Paint += (_, e) =>
        {
            var g = e.Graphics;
            var p = ThemePalette.Current;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var rect = new RectangleF(0.5f, 0.5f, _searchBox.Width - 1f, _searchBox.Height - 1f);
            using var path = ModernCardPanel.CreateRoundedPath(rect, 7f);
            using var fill = new SolidBrush(p.Surface);
            using var border = new Pen(_searchFocused ? p.Primary : p.Border, _searchFocused ? 1.3f : 1f);
            g.FillPath(fill, path);
            g.DrawPath(border, path);
        };

        _searchIconPanel = new Panel { Dock = DockStyle.Left, Width = 22 };
        _searchIconPanel.Paint += (_, e) =>
        {
            var svg = SvgIcons.Get("search", ThemePalette.TextMuted);
            using var bmp = SvgBitmap.Create(svg).Render(new Size(15, 15), null);
            e.Graphics.DrawImage(bmp, 1, (_searchIconPanel.Height - 15) / 2, 15, 15);
        };

        var searchEditHost = new Panel { Dock = DockStyle.Fill, Padding = new Padding(4, 1, 0, 0) };
        _searchEdit = new TextEdit { Dock = DockStyle.Fill };
        _searchEdit.Properties.BorderStyle = BorderStyles.NoBorder;
        _searchEdit.Properties.NullValuePrompt = "Ders adı, kodu veya öğretim üyesi ara...";
        _searchEdit.Properties.NullValuePromptShowForEmptyValue = true;
        _searchEdit.Enter += (_, _) => { _searchFocused = true; _searchBox.Invalidate(); };
        _searchEdit.Leave += (_, _) => { _searchFocused = false; _searchBox.Invalidate(); };
        _searchEdit.EditValueChanged += (_, _) => ApplyFilter();
        searchEditHost.Controls.Add(_searchEdit);

        _searchBox.Controls.Add(searchEditHost);
        _searchBox.Controls.Add(_searchIconPanel);

        // Sağ: Çerçeveli durum filtreleri + Yeni Ders Ekle butonu
        var rightBar = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Padding = Padding.Empty,
            Margin = Padding.Empty
        };

        _filterContainer = new Panel
        {
            Height = 36,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Padding = new Padding(4, 4, 4, 4),
            Margin = new Padding(0, 0, 10, 0)
        };
        _filterContainer.Paint += (_, e) =>
        {
            var g = e.Graphics;
            var p = ThemePalette.Current;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var rect = new RectangleF(0.5f, 0.5f, _filterContainer.Width - 1f, _filterContainer.Height - 1f);
            using var path = ModernCardPanel.CreateRoundedPath(rect, 7f);
            using var fill = new SolidBrush(p.SurfaceSubtle);
            using var border = new Pen(p.Border, 1f);
            g.FillPath(fill, path);
            g.DrawPath(border, path);
        };

        _filterButtonsPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Padding = Padding.Empty,
            Margin = Padding.Empty
        };

        _filterAllBtn = CreateFilterButton("Tümü (0)", "all", 78);
        _filterSafeBtn = CreateFilterButton("Güvenli (0)", "safe", 88);
        _filterWarningBtn = CreateFilterButton("Dikkat (0)", "warning", 80);
        _filterCriticalBtn = CreateFilterButton("Sınır Aşıldı (0)", "critical", 114);

        _filterButtonsPanel.Controls.Add(_filterAllBtn);
        _filterButtonsPanel.Controls.Add(_filterSafeBtn);
        _filterButtonsPanel.Controls.Add(_filterWarningBtn);
        _filterButtonsPanel.Controls.Add(_filterCriticalBtn);
        _filterContainer.Controls.Add(_filterButtonsPanel);

        _addButton = new SimpleButton
        {
            Text = "Yeni Ders Ekle",
            Width = 136,
            Height = 36,
            Margin = Padding.Empty,
            AllowFocus = false
        };
        _addButton.ImageOptions.SvgImageSize = new Size(14, 14);
        _addButton.ImageOptions.ImageToTextAlignment = ImageAlignToText.LeftCenter;
        _addButton.ImageOptions.ImageToTextIndent = 6;
        _addButton.Click += async (_, _) => await AddCourseAsync();

        rightBar.Controls.Add(_filterContainer);
        rightBar.Controls.Add(_addButton);

        _toolbarPanel.Controls.Add(rightBar);
        _toolbarPanel.Controls.Add(_searchBox);

        // Ana tablo kartı
        var card = new ModernCardPanel { Dock = DockStyle.Fill, Padding = new Padding(1) };

        _grid = new GridControl { Dock = DockStyle.Fill };
        _gridView = new GridView(_grid);
        _grid.MainView = _gridView;
        _grid.ViewCollection.Add(_gridView);
        _gridView.CustomDrawCell += GridView_CustomDrawCell;
        _gridView.MouseMove += GridView_MouseMove;
        _gridView.MouseDown += GridView_MouseDown;
        _gridView.DoubleClick += async (_, _) =>
        {
            if (_gridView.GetFocusedRow() is CourseGridRow row)
            {
                await EditCourseAsync(row);
            }
        };

        ConfigureColumns();

        card.Controls.Add(_grid);

        Controls.Add(card);
        Controls.Add(_toolbarPanel);

        ApplyTheme();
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
        var p = ThemePalette.Current;
        BackColor = p.PageBackground;
        _toolbarPanel.BackColor = p.PageBackground;
        foreach (Control c in _toolbarPanel.Controls)
        {
            if (c is FlowLayoutPanel flp) flp.BackColor = p.PageBackground;
        }

        _searchBox.BackColor = p.Surface;
        _searchBox.Invalidate();
        _searchIconPanel.BackColor = p.Surface;
        _searchIconPanel.Invalidate();
        _searchEdit.Parent!.BackColor = p.Surface;
        _searchEdit.Properties.Appearance.BackColor = p.Surface;
        _searchEdit.Properties.Appearance.ForeColor = p.TextPrimary;
        _searchEdit.Properties.Appearance.Font = ThemeTypography.Body;
        _searchEdit.Properties.Appearance.Options.UseBackColor = true;
        _searchEdit.Properties.Appearance.Options.UseForeColor = true;
        _searchEdit.Properties.Appearance.Options.UseFont = true;
        _searchEdit.Properties.BorderStyle = BorderStyles.NoBorder;

        _filterContainer.BackColor = p.SurfaceSubtle;
        _filterContainer.Invalidate();
        _filterButtonsPanel.BackColor = p.SurfaceSubtle;

        DesignSystem.StylePrimaryButton(_addButton);
        _addButton.ImageOptions.SvgImage = SvgIcons.Get("plus", p.PrimaryTextOnAccent);
        StyleFilterButtons();

        DesignSystem.StyleGrid(_grid, _gridView, highlightFocusedRow: true);
        _gridView.RowHeight = 56;
        _gridView.ColumnPanelRowHeight = 40;
        _gridView.Appearance.HeaderPanel.Font = ThemeTypography.Caption;
        _gridView.Appearance.HeaderPanel.ForeColor = p.TextSecondary;
        _gridView.Appearance.HeaderPanel.Options.UseFont = true;
        _gridView.Appearance.HeaderPanel.Options.UseForeColor = true;
        _gridView.OptionsView.ShowVerticalLines = DevExpress.Utils.DefaultBoolean.False;
    }

    private SimpleButton CreateFilterButton(string text, string filterKey, int width)
    {
        var btn = new SimpleButton
        {
            Text = text,
            Tag = filterKey,
            Width = width,
            Height = 28,
            Margin = new Padding(0, 0, 2, 0),
            AllowFocus = false
        };
        btn.Click += (_, _) =>
        {
            _activeRiskFilter = filterKey;
            StyleFilterButtons();
            ApplyFilter();
        };
        return btn;
    }

    private void StyleFilterButtons()
    {
        var p = ThemePalette.Current;
        bool isDark = ThemePalette.CurrentMode == AppThemeMode.Dark;
        SimpleButton[] buttons = { _filterAllBtn, _filterSafeBtn, _filterWarningBtn, _filterCriticalBtn };
        foreach (var btn in buttons)
        {
            bool active = string.Equals(btn.Tag as string, _activeRiskFilter, StringComparison.Ordinal);
            Color activeBg = isDark ? p.PrimarySoft : p.Surface;
            btn.ButtonStyle = BorderStyles.UltraFlat;
            btn.ShowFocusRectangle = DevExpress.Utils.DefaultBoolean.False;
            btn.Height = 26;
            btn.Appearance.BackColor = active ? activeBg : p.SurfaceSubtle;
            btn.Appearance.BorderColor = active ? (isDark ? p.CalloutBorder : p.Border) : p.SurfaceSubtle;
            btn.Appearance.ForeColor = active ? p.Primary : p.TextSecondary;
            btn.Appearance.Font = ThemeTypography.Caption;
            btn.Appearance.Options.UseBackColor = true;
            btn.Appearance.Options.UseBorderColor = true;
            btn.Appearance.Options.UseForeColor = true;
            btn.Appearance.Options.UseFont = true;
            btn.AppearanceHovered.BackColor = active ? activeBg : p.SurfaceHover;
            btn.AppearanceHovered.ForeColor = active ? p.Primary : p.TextPrimary;
            btn.AppearanceHovered.Options.UseBackColor = true;
            btn.AppearanceHovered.Options.UseForeColor = true;
        }
    }

    public async Task RefreshDataAsync()
    {
        if (!_session.IsAuthenticated || _courseService is null)
        {
            _allCourses = Array.Empty<CourseSummaryDto>();
            _allSlots = Array.Empty<ScheduleSlotDto>();
            UpdateFilterCounts();
            ApplyFilter();
            return;
        }

        int userId = _session.CurrentUserId!.Value;
        _allCourses = await _courseService.GetAllForUserAsync(userId);
        _allSlots = _scheduleService is not null
            ? await _scheduleService.GetWeeklyScheduleAsync(userId)
            : Array.Empty<ScheduleSlotDto>();

        UpdateFilterCounts();
        ApplyFilter();
    }

    private void UpdateFilterCounts()
    {
        int total = _allCourses.Count;
        int safe = _allCourses.Count(c => c.Stats.RiskLevel == AbsenceRiskLevel.Safe);
        int warning = _allCourses.Count(c => c.Stats.RiskLevel == AbsenceRiskLevel.Warning);
        int criticalOrExceeded = _allCourses.Count(c => c.Stats.RiskLevel is AbsenceRiskLevel.Critical or AbsenceRiskLevel.Exceeded);

        _filterAllBtn.Text = $"Tümü ({total})";
        _filterSafeBtn.Text = $"Güvenli ({safe})";
        _filterWarningBtn.Text = $"Dikkat ({warning})";
        _filterCriticalBtn.Text = $"Sınır Aşıldı ({criticalOrExceeded})";
    }

    private void ApplyFilter()
    {
        string term = _searchEdit.Text?.Trim() ?? string.Empty;
        IEnumerable<CourseSummaryDto> filtered = _allCourses;

        filtered = _activeRiskFilter switch
        {
            "safe" => filtered.Where(c => c.Stats.RiskLevel == AbsenceRiskLevel.Safe),
            "warning" => filtered.Where(c => c.Stats.RiskLevel == AbsenceRiskLevel.Warning),
            "critical" => filtered.Where(c => c.Stats.RiskLevel is AbsenceRiskLevel.Critical or AbsenceRiskLevel.Exceeded),
            _ => filtered
        };

        if (!string.IsNullOrEmpty(term))
        {
            filtered = filtered.Where(c =>
                c.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                (c.Code?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false) ||
                (c.Instructor?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false));
        }

        var slotsByCourse = _allSlots.GroupBy(s => s.CourseId).ToDictionary(g => g.Key, g => g.ToList());

        var rows = filtered.Select(c =>
        {
            string classroom = string.Empty;
            string weeklyHours = "-";
            if (slotsByCourse.TryGetValue(c.Id, out var cSlots) && cSlots.Count > 0)
            {
                classroom = cSlots.Select(s => s.Classroom).FirstOrDefault(r => !string.IsNullOrWhiteSpace(r)) ?? string.Empty;
                double totalHours = cSlots.Sum(s => Math.Max(0, (s.EndTime - s.StartTime).TotalHours));
                if (totalHours > 0)
                {
                    weeklyHours = $"{Math.Round(totalHours):0} saat";
                }
            }

            int decided = c.Stats.AttendedCount + c.Stats.AbsentCount;
            double attendPct = decided > 0
                ? Math.Round(c.Stats.AttendedCount * 100.0 / decided, 0)
                : 100;

            return new CourseGridRow(
                c.Id,
                string.IsNullOrWhiteSpace(c.Code) ? "-" : c.Code.ToUpperInvariant(),
                c.Name,
                classroom,
                string.IsNullOrWhiteSpace(c.Instructor) ? "-" : c.Instructor,
                weeklyHours,
                $"%{attendPct:0}",
                DesignSystem.GetRiskLabel(c.Stats.RiskLevel),
                c.Stats.RiskLevel,
                string.Empty,
                c);
        }).ToList();

        _grid.DataSource = rows;
    }

    private async Task AddCourseAsync()
    {
        if (!_session.IsAuthenticated || _courseService is null)
        {
            return;
        }

        using var dialog = new CourseEditDialog();
        if (dialog.ShowDialog(FindForm()) != DialogResult.OK)
        {
            return;
        }

        try
        {
            await _courseService.CreateAsync(_session.CurrentUserId!.Value, new CreateCourseRequest(
                dialog.CourseName,
                dialog.CourseCode,
                dialog.Instructor,
                dialog.MaxAbsencePercent,
                dialog.TotalSessions));

            await RefreshDataAsync();
            CoursesChanged?.Invoke(this, EventArgs.Empty);
        }
        catch (DomainException ex)
        {
            XtraMessageBox.Show(FindForm(), ex.Message, "Doğrulama Hatası", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private async Task EditCourseAsync(CourseGridRow selected)
    {
        if (!_session.IsAuthenticated || _courseService is null)
        {
            return;
        }

        using var dialog = new CourseEditDialog(selected.Source);
        if (dialog.ShowDialog(FindForm()) != DialogResult.OK)
        {
            return;
        }

        try
        {
            await _courseService.UpdateAsync(_session.CurrentUserId!.Value, new UpdateCourseRequest(
                selected.Id,
                dialog.CourseName,
                dialog.CourseCode,
                dialog.Instructor,
                dialog.MaxAbsencePercent,
                dialog.TotalSessions));

            await RefreshDataAsync();
            CoursesChanged?.Invoke(this, EventArgs.Empty);
        }
        catch (DomainException ex)
        {
            XtraMessageBox.Show(FindForm(), ex.Message, "Doğrulama Hatası", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private async Task DeleteCourseAsync(CourseGridRow selected)
    {
        if (!_session.IsAuthenticated || _courseService is null)
        {
            return;
        }

        var confirm = XtraMessageBox.Show(
            FindForm(),
            $"\"{selected.Name}\" dersini silmek istediğinize emin misiniz?\nBu derse bağlı haftalık oturum ve yoklama kayıtları da silinecektir.",
            "Silme Onayı",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning);

        if (confirm != DialogResult.Yes)
        {
            return;
        }

        await _courseService.DeleteAsync(_session.CurrentUserId!.Value, selected.Id);
        await RefreshDataAsync();
        CoursesChanged?.Invoke(this, EventArgs.Empty);
    }

    private void ConfigureColumns()
    {
        _gridView.Columns.Clear();
        _gridView.Columns.AddVisible(nameof(CourseGridRow.Code), "DERS KODU").Width = 105;
        _gridView.Columns.AddVisible(nameof(CourseGridRow.Name), "DERS ADI").Width = 260;
        _gridView.Columns.AddVisible(nameof(CourseGridRow.Instructor), "ÖĞRETİM ÜYESİ").Width = 200;
        _gridView.Columns.AddVisible(nameof(CourseGridRow.WeeklyHours), "HAFTALIK SAAT").Width = 120;
        _gridView.Columns.AddVisible(nameof(CourseGridRow.AttendancePercent), "KATILIM ORANI").Width = 185;
        _gridView.Columns.AddVisible(nameof(CourseGridRow.Actions), "İŞLEMLER").Width = 96;
        _gridView.OptionsView.ColumnAutoWidth = true;
    }

    private void GridView_MouseMove(object? sender, MouseEventArgs e)
    {
        var hit = _gridView.CalcHitInfo(e.Location);
        _grid.Cursor = hit.InRowCell && hit.Column?.FieldName == nameof(CourseGridRow.Actions)
            ? Cursors.Hand
            : Cursors.Default;
    }

    private async void GridView_MouseDown(object? sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left)
        {
            return;
        }

        var hit = _gridView.CalcHitInfo(e.Location);
        if (!hit.InRowCell || hit.Column?.FieldName != nameof(CourseGridRow.Actions))
        {
            return;
        }

        if (_gridView.GetRow(hit.RowHandle) is not CourseGridRow row)
        {
            return;
        }

        var viewInfo = _gridView.GetViewInfo() as DevExpress.XtraGrid.Views.Grid.ViewInfo.GridViewInfo;
        var cellInfo = viewInfo?.GetGridCellInfo(hit.RowHandle, hit.Column);
        if (cellInfo is null)
        {
            return;
        }

        int midX = cellInfo.Bounds.X + cellInfo.Bounds.Width / 2;
        if (e.X < midX)
        {
            await EditCourseAsync(row);
        }
        else
        {
            await DeleteCourseAsync(row);
        }
    }

    private void GridView_CustomDrawCell(object sender, RowCellCustomDrawEventArgs e)
    {
        if (_gridView.GetRow(e.RowHandle) is not CourseGridRow row)
        {
            return;
        }

        var p = ThemePalette.Current;

        if (e.Column.FieldName == nameof(CourseGridRow.Code))
        {
            e.Appearance.ForeColor = p.Primary;
            e.Appearance.Font = ThemeTypography.BodyStrong;
            return;
        }

        if (e.Column.FieldName == nameof(CourseGridRow.Name))
        {
            e.DefaultDraw();
            using var bgBrush = new SolidBrush(e.Appearance.BackColor);
            e.Graphics.FillRectangle(bgBrush, e.Bounds);

            bool hasRoom = !string.IsNullOrWhiteSpace(row.Classroom);
            var titleRect = hasRoom
                ? new Rectangle(e.Bounds.X + 8, e.Bounds.Y + 8, e.Bounds.Width - 16, 20)
                : new Rectangle(e.Bounds.X + 8, e.Bounds.Y, e.Bounds.Width - 16, e.Bounds.Height);

            TextRenderer.DrawText(
                e.Graphics,
                row.Name,
                ThemeTypography.BodyStrong,
                titleRect,
                p.TextPrimary,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);

            if (hasRoom)
            {
                TextRenderer.DrawText(
                    e.Graphics,
                    row.Classroom,
                    ThemeTypography.Caption,
                    new Rectangle(e.Bounds.X + 8, e.Bounds.Y + 29, e.Bounds.Width - 16, 18),
                    p.TextSecondary,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            }

            e.Handled = true;
            return;
        }

        if (e.Column.FieldName == nameof(CourseGridRow.AttendancePercent))
        {
            e.DefaultDraw();
            using var bgBrush = new SolidBrush(e.Appearance.BackColor);
            e.Graphics.FillRectangle(bgBrush, e.Bounds);

            var (pillBack, pillFore) = DesignSystem.GetRiskColors(row.RiskLevel);
            Color pctColor = row.RiskLevel switch
            {
                AbsenceRiskLevel.Exceeded or AbsenceRiskLevel.Critical => pillFore,
                AbsenceRiskLevel.Warning => pillFore,
                _ => p.TextPrimary
            };

            TextRenderer.DrawText(
                e.Graphics,
                row.AttendancePercent,
                ThemeTypography.BodyStrong,
                new Rectangle(e.Bounds.X + 6, e.Bounds.Y, 44, e.Bounds.Height),
                pctColor,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter);

            var pillSize = TextRenderer.MeasureText(row.RiskLabel, ThemeTypography.Caption);
            int pillW = Math.Min(108, pillSize.Width + 16);
            int pillH = 22;
            int pillX = e.Bounds.X + 54;
            int pillY = e.Bounds.Y + (e.Bounds.Height - pillH) / 2;
            DesignSystem.DrawPill(e.Graphics, pillX, pillY, pillW, pillH, row.RiskLabel, pillBack, pillFore);

            e.Handled = true;
            return;
        }

        if (e.Column.FieldName == nameof(CourseGridRow.Actions))
        {
            e.DefaultDraw();
            using var bgBrush = new SolidBrush(e.Appearance.BackColor);
            e.Graphics.FillRectangle(bgBrush, e.Bounds);

            int midX = e.Bounds.X + e.Bounds.Width / 2;
            int iconY = e.Bounds.Y + (e.Bounds.Height - 16) / 2;

            var editSvg = SvgIcons.Get("edit", p.TextSecondary);
            using (var bmp = SvgBitmap.Create(editSvg).Render(new Size(16, 16), null))
            {
                e.Graphics.DrawImage(bmp, midX - 24, iconY, 16, 16);
            }

            var trashSvg = SvgIcons.Get("trash", p.TextSecondary);
            using (var bmp = SvgBitmap.Create(trashSvg).Render(new Size(16, 16), null))
            {
                e.Graphics.DrawImage(bmp, midX + 8, iconY, 16, 16);
            }

            e.Handled = true;
        }
    }

    private sealed record CourseGridRow(
        int Id,
        string Code,
        string Name,
        string Classroom,
        string Instructor,
        string WeeklyHours,
        string AttendancePercent,
        string RiskLabel,
        AbsenceRiskLevel RiskLevel,
        string Actions,
        CourseSummaryDto Source);
}
