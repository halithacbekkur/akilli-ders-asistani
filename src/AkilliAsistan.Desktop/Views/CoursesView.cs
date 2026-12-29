using System.Drawing.Drawing2D;
using AkilliAsistan.Core.Enums;
using AkilliAsistan.Core.Exceptions;
using AkilliAsistan.Core.Interfaces;
using AkilliAsistan.Desktop.Controls;
using AkilliAsistan.Desktop.Forms;
using AkilliAsistan.Desktop.Theme;
using AkilliAsistan.Services.DTOs;
using AkilliAsistan.Services.Implementations;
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
    private readonly TextBox _searchEdit;
    private readonly RiskFilterSegmentBar _filterBar;
    private readonly SimpleButton _addButton;

    private static readonly Font BodyItalicFont = new(ThemeTypography.Body.FontFamily, ThemeTypography.Body.Size, FontStyle.Italic);
    private static readonly Font CaptionItalicFont = new(ThemeTypography.Caption.FontFamily, ThemeTypography.Caption.Size, FontStyle.Italic);

    private readonly GridControl _grid;
    private readonly GridView _gridView;
    private readonly Panel _summaryFooter;

    private IReadOnlyList<CourseSummaryDto> _allCourses = Array.Empty<CourseSummaryDto>();
    private IReadOnlyList<ScheduleSlotDto> _allSlots = Array.Empty<ScheduleSlotDto>();
    private string _activeRiskFilter = "all";
    private bool _searchFocused;
    private int _visibleCourseCount;
    private int _totalWeeklyHours;
    private double _overallAttendanceRate = 100.0;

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
            Padding = new Padding(10, 2, 10, 2)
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

        var searchEditHost = new Panel { Dock = DockStyle.Fill, Padding = Padding.Empty };
        _searchEdit = new TextBox
        {
            BorderStyle = BorderStyle.None,
            PlaceholderText = "Ders adı, kodu veya öğretim üyesi ara...",
            Font = ThemeTypography.Body
        };
        _searchEdit.Enter += (_, _) => { _searchFocused = true; _searchBox.Invalidate(); };
        _searchEdit.Leave += (_, _) => { _searchFocused = false; _searchBox.Invalidate(); };
        _searchEdit.TextChanged += (_, _) => ApplyFilter();
        void LayoutSearchInput()
        {
            _searchEdit.Width = Math.Max(60, searchEditHost.ClientSize.Width - 6);
            _searchEdit.Location = new Point(4, Math.Max(0, (searchEditHost.ClientSize.Height - _searchEdit.Height) / 2));
        }
        searchEditHost.Resize += (_, _) => LayoutSearchInput();
        searchEditHost.Click += (_, _) => _searchEdit.Focus();
        searchEditHost.Controls.Add(_searchEdit);
        LayoutSearchInput();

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

        _filterBar = new RiskFilterSegmentBar
        {
            Height = 36,
            Margin = new Padding(0, 0, 10, 0)
        };
        _filterBar.SelectionChanged += (_, key) =>
        {
            _activeRiskFilter = key;
            ApplyFilter();
        };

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

        rightBar.Controls.Add(_filterBar);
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

        _summaryFooter = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 38,
            Padding = new Padding(16, 0, 16, 0)
        };
        _summaryFooter.Paint += SummaryFooter_Paint;

        card.Controls.Add(_grid);
        card.Controls.Add(_summaryFooter);

        Controls.Add(card);
        Controls.Add(_toolbarPanel);

        ApplyTheme();
        ThemePalette.AttachLazyTheme(this, ApplyTheme);
    }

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
        _searchEdit.BackColor = p.Surface;
        _searchEdit.ForeColor = p.TextPrimary;
        _searchEdit.Font = ThemeTypography.Body;

        _filterBar.BackColor = p.PageBackground;
        _filterBar.Invalidate();

        DesignSystem.StylePrimaryButton(_addButton);
        _addButton.ImageOptions.SvgImage = SvgIcons.Get("plus", p.PrimaryTextOnAccent);

        DesignSystem.StyleGrid(_grid, _gridView, highlightFocusedRow: true);
        _gridView.RowHeight = 56;
        _gridView.ColumnPanelRowHeight = 40;
        _gridView.Appearance.HeaderPanel.Font = ThemeTypography.Caption;
        _gridView.Appearance.HeaderPanel.ForeColor = p.TextSecondary;
        _gridView.Appearance.HeaderPanel.Options.UseFont = true;
        _gridView.Appearance.HeaderPanel.Options.UseForeColor = true;
        _gridView.OptionsView.ShowVerticalLines = DevExpress.Utils.DefaultBoolean.False;

        _summaryFooter.BackColor = ThemePalette.CurrentMode == AppThemeMode.Dark
            ? p.SurfaceSubtle
            : ColorTranslator.FromHtml("#F2F3EE");
        _summaryFooter.Invalidate();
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
        int warningOrCritical = _allCourses.Count(c => c.Stats.RiskLevel is AbsenceRiskLevel.Warning or AbsenceRiskLevel.Critical);
        int exceeded = _allCourses.Count(c => c.Stats.RiskLevel == AbsenceRiskLevel.Exceeded);

        _filterBar.SetCounts(total, safe, warningOrCritical, exceeded);
    }

    private void ApplyFilter()
    {
        string term = _searchEdit.Text?.Trim() ?? string.Empty;
        IEnumerable<CourseSummaryDto> filtered = _allCourses;

        filtered = _activeRiskFilter switch
        {
            "safe" => filtered.Where(c => c.Stats.RiskLevel == AbsenceRiskLevel.Safe),
            "warning" => filtered.Where(c => c.Stats.RiskLevel is AbsenceRiskLevel.Warning or AbsenceRiskLevel.Critical),
            "exceeded" => filtered.Where(c => c.Stats.RiskLevel == AbsenceRiskLevel.Exceeded),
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

        int totalWeeklyHoursSum = 0;
        var rows = filtered.Select(c =>
        {
            string classroom = string.Empty;
            string weeklyHours = "Belirtilmedi";
            bool hasWeeklyHours = false;
            if (slotsByCourse.TryGetValue(c.Id, out var cSlots) && cSlots.Count > 0)
            {
                classroom = cSlots.Select(s => s.Classroom).FirstOrDefault(r => !string.IsNullOrWhiteSpace(r)) ?? string.Empty;
                double totalHours = cSlots.Sum(s => Math.Max(0, (s.EndTime - s.StartTime).TotalHours));
                if (totalHours > 0)
                {
                    int roundedHours = (int)Math.Round(totalHours);
                    weeklyHours = $"{roundedHours} saat";
                    hasWeeklyHours = true;
                }
            }

            int decided = c.Stats.AttendedCount + c.Stats.AbsentCount;
            double attendPct = decided > 0
                ? Math.Round(c.Stats.AttendedCount * 100.0 / decided, 0)
                : 100;

            bool hasCode = !string.IsNullOrWhiteSpace(c.Code);
            bool hasInstructor = !string.IsNullOrWhiteSpace(c.Instructor);

            return new CourseGridRow(
                c.Id,
                hasCode ? c.Code!.ToUpperInvariant() : "Belirtilmedi",
                hasCode,
                c.Name,
                classroom,
                hasInstructor ? c.Instructor! : "Belirtilmedi",
                hasInstructor,
                weeklyHours,
                hasWeeklyHours,
                $"%{attendPct:0}",
                attendPct,
                DesignSystem.GetRiskLabel(c.Stats.RiskLevel),
                c.Stats.RiskLevel,
                string.Empty,
                c);
        }).ToList();

        foreach (var c in _allCourses)
        {
            if (slotsByCourse.TryGetValue(c.Id, out var cSlots) && cSlots.Count > 0)
            {
                double h = cSlots.Sum(s => Math.Max(0, (s.EndTime - s.StartTime).TotalHours));
                if (h > 0)
                {
                    totalWeeklyHoursSum += (int)Math.Round(h);
                }
            }
        }

        _visibleCourseCount = rows.Count;
        _totalWeeklyHours = totalWeeklyHoursSum;
        int totalAttended = _allCourses.Sum(c => c.Stats.AttendedCount);
        int totalAbsent = _allCourses.Sum(c => c.Stats.AbsentCount);
        _overallAttendanceRate = (totalAttended + totalAbsent) > 0
            ? Math.Round(totalAttended * 100.0 / (totalAttended + totalAbsent), 1)
            : 100.0;

        _grid.DataSource = rows;
        _summaryFooter.Invalidate();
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
        _gridView.Columns.AddVisible(nameof(CourseGridRow.Code), "DERS KODU").Width = 122;
        _gridView.Columns.AddVisible(nameof(CourseGridRow.Name), "DERS ADI").Width = 240;
        _gridView.Columns.AddVisible(nameof(CourseGridRow.Instructor), "ÖĞRETİM ÜYESİ").Width = 190;
        _gridView.Columns.AddVisible(nameof(CourseGridRow.WeeklyHours), "HAFTALIK SAAT").Width = 112;
        _gridView.Columns.AddVisible(nameof(CourseGridRow.AttendancePercent), "KATILIM ORANI").Width = 250;
        _gridView.Columns.AddVisible(nameof(CourseGridRow.Actions), "İŞLEMLER").Width = 82;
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
        bool isDark = ThemePalette.CurrentMode == AppThemeMode.Dark;
        Color placeholderColor = isDark
            ? ColorTranslator.FromHtml("#6B7875")
            : ColorTranslator.FromHtml("#9AA5A2");

        if (e.Column.FieldName == nameof(CourseGridRow.Code))
        {
            if (row.HasCode)
            {
                e.Appearance.ForeColor = p.Primary;
                e.Appearance.Font = ThemeTypography.BodyStrong;
            }
            else
            {
                e.Appearance.ForeColor = placeholderColor;
                e.Appearance.Font = BodyItalicFont;
            }
            return;
        }

        if (e.Column.FieldName == nameof(CourseGridRow.Instructor) && !row.HasInstructor)
        {
            e.Appearance.ForeColor = placeholderColor;
            e.Appearance.Font = BodyItalicFont;
            return;
        }

        if (e.Column.FieldName == nameof(CourseGridRow.WeeklyHours) && !row.HasWeeklyHours)
        {
            e.Appearance.ForeColor = placeholderColor;
            e.Appearance.Font = BodyItalicFont;
            return;
        }

        if (e.Column.FieldName == nameof(CourseGridRow.Name))
        {
            DesignSystem.FillCellBackground(e);

            bool hasRoom = !string.IsNullOrWhiteSpace(row.Classroom);
            TextRenderer.DrawText(
                e.Graphics,
                row.Name,
                ThemeTypography.BodyStrong,
                new Rectangle(e.Bounds.X + 8, e.Bounds.Y + 8, e.Bounds.Width - 16, 20),
                p.TextPrimary,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

            TextRenderer.DrawText(
                e.Graphics,
                hasRoom ? row.Classroom : "Sınıf girilmedi",
                hasRoom ? ThemeTypography.Caption : CaptionItalicFont,
                new Rectangle(e.Bounds.X + 8, e.Bounds.Y + 28, e.Bounds.Width - 16, 22),
                hasRoom ? p.TextSecondary : placeholderColor,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

            e.Handled = true;
            return;
        }

        if (e.Column.FieldName == nameof(CourseGridRow.AttendancePercent))
        {
            DesignSystem.FillCellBackground(e);

            (Color pillBack, Color pillFore, Color barColor) = row.RiskLevel switch
            {
                AbsenceRiskLevel.Exceeded => isDark
                    ? (ColorTranslator.FromHtml("#3B1C1D"), ColorTranslator.FromHtml("#FCA5A5"), ColorTranslator.FromHtml("#F04438"))
                    : (ColorTranslator.FromHtml("#FDECEC"), ColorTranslator.FromHtml("#B42318"), ColorTranslator.FromHtml("#D92D20")),
                AbsenceRiskLevel.Critical or AbsenceRiskLevel.Warning => isDark
                    ? (ColorTranslator.FromHtml("#3B2814"), ColorTranslator.FromHtml("#FDBA74"), ColorTranslator.FromHtml("#F59E0B"))
                    : (ColorTranslator.FromHtml("#FEF3E2"), ColorTranslator.FromHtml("#B54708"), ColorTranslator.FromHtml("#E07A16")),
                _ => isDark
                    ? (ColorTranslator.FromHtml("#143326"), ColorTranslator.FromHtml("#6EE7B7"), ColorTranslator.FromHtml("#2DD4BF"))
                    : (ColorTranslator.FromHtml("#E4F8F0"), ColorTranslator.FromHtml("#067647"), ColorTranslator.FromHtml("#0F766E"))
            };

            Color pctColor = row.RiskLevel == AbsenceRiskLevel.Safe ? p.TextPrimary : pillFore;

            int pctX = e.Bounds.X + 6;
            const int pctW = 42;
            TextRenderer.DrawText(
                e.Graphics,
                row.AttendancePercent,
                ThemeTypography.BodyStrong,
                new Rectangle(pctX, e.Bounds.Y, pctW, e.Bounds.Height),
                pctColor,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

            // Yüzde ve rozet arasına 6px yüksekliğinde, ~80px genişliğinde mini progress bar
            const int barH = 6;
            int barX = pctX + pctW + 8;
            int pillEstW = Math.Min(108, TextRenderer.MeasureText(row.RiskLabel, ThemeTypography.Caption).Width + 16);
            int availForBar = e.Bounds.Right - barX - pillEstW - 18;
            int barW = Math.Clamp(availForBar, 36, 80);
            int barY = e.Bounds.Y + (e.Bounds.Height - barH) / 2;

            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Color trackColor = isDark ? ColorTranslator.FromHtml("#262C2C") : ColorTranslator.FromHtml("#F2F3EE");
            using (var trackPath = ModernCardPanel.CreateRoundedPath(new RectangleF(barX, barY, barW, barH), barH / 2f))
            using (var trackBrush = new SolidBrush(trackColor))
            {
                e.Graphics.FillPath(trackBrush, trackPath);
            }

            float ratio = (float)Math.Clamp(row.AttendanceRatio / 100.0, 0.0, 1.0);
            float fillW = Math.Max(ratio > 0f ? 6f : 0f, barW * ratio);
            if (fillW > 0f)
            {
                using var fillPath = ModernCardPanel.CreateRoundedPath(new RectangleF(barX, barY, fillW, barH), barH / 2f);
                using var fillBrush = new SolidBrush(barColor);
                e.Graphics.FillPath(fillBrush, fillPath);
            }

            int pillH = 22;
            int pillX = barX + barW + 12;
            int pillY = e.Bounds.Y + (e.Bounds.Height - pillH) / 2;
            DesignSystem.DrawPill(e.Graphics, pillX, pillY, pillEstW, pillH, row.RiskLabel, pillBack, pillFore);

            e.Handled = true;
            return;
        }

        if (e.Column.FieldName == nameof(CourseGridRow.Actions))
        {
            DesignSystem.FillCellBackground(e);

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

    private void SummaryFooter_Paint(object? sender, PaintEventArgs e)
    {
        var g = e.Graphics;
        var p = ThemePalette.Current;
        bool isDark = ThemePalette.CurrentMode == AppThemeMode.Dark;
        Color bg = isDark ? p.SurfaceSubtle : ColorTranslator.FromHtml("#F2F3EE");

        g.Clear(bg);
        using (var topPen = new Pen(p.Border, 1f))
        {
            g.DrawLine(topPen, 0, 0, _summaryFooter.Width, 0);
        }

        string leftText = _visibleCourseCount == _allCourses.Count
            ? $"Toplam {_visibleCourseCount} ders listeleniyor"
            : $"{_visibleCourseCount} / {_allCourses.Count} ders listeleniyor";

        const int padX = 16;
        TextRenderer.DrawText(
            g,
            leftText,
            ThemeTypography.Caption,
            new Rectangle(padX, 0, Math.Max(140, _summaryFooter.Width / 2 - padX), _summaryFooter.Height),
            p.TextSecondary,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

        // Sağ özet: Haftalık yük: 26 saat   •   Genel devam: %74.6
        string rateVal = LessonStatusHelper.FormatAttendanceRatePercent(_overallAttendanceRate);
        string hoursVal = $"{_totalWeeklyHours} saat";
        var parts = new (string Text, Font Font, Color Color)[]
        {
            ("Haftalık yük: ", ThemeTypography.Caption, p.TextSecondary),
            (hoursVal, ThemeTypography.BodyStrong, p.TextPrimary),
            ("   •   Genel devam: ", ThemeTypography.Caption, p.TextSecondary),
            (rateVal, ThemeTypography.BodyStrong, p.Primary)
        };

        var flags = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding;
        int totalRightW = 0;
        var widths = new int[parts.Length];
        for (int i = 0; i < parts.Length; i++)
        {
            widths[i] = TextRenderer.MeasureText(g, parts[i].Text, parts[i].Font, Size.Empty, flags).Width;
            totalRightW += widths[i];
        }

        int curX = Math.Max(_summaryFooter.Width / 2, _summaryFooter.Width - padX - totalRightW);
        for (int i = 0; i < parts.Length; i++)
        {
            TextRenderer.DrawText(
                g,
                parts[i].Text,
                parts[i].Font,
                new Rectangle(curX, 0, widths[i] + 4, _summaryFooter.Height),
                parts[i].Color,
                flags);
            curX += widths[i];
        }
    }

    private sealed record CourseGridRow(
        int Id,
        string Code,
        bool HasCode,
        string Name,
        string Classroom,
        string Instructor,
        bool HasInstructor,
        string WeeklyHours,
        bool HasWeeklyHours,
        string AttendancePercent,
        double AttendanceRatio,
        string RiskLabel,
        AbsenceRiskLevel RiskLevel,
        string Actions,
        CourseSummaryDto Source);
}
