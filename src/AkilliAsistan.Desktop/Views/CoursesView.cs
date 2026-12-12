using AkilliAsistan.Core.Enums;
using AkilliAsistan.Core.Exceptions;
using AkilliAsistan.Core.Interfaces;
using AkilliAsistan.Desktop.Controls;
using AkilliAsistan.Desktop.Forms;
using AkilliAsistan.Desktop.Theme;
using AkilliAsistan.Services.DTOs;
using AkilliAsistan.Services.Interfaces;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Base;
using DevExpress.XtraGrid.Views.Grid;

namespace AkilliAsistan.Desktop.Views;

/// <summary>
/// DevExpress GridControl tabanlı canlı Ders Yönetimi (CRUD) ekranı.
/// </summary>
public sealed class CoursesView : XtraUserControl
{
    private readonly IUserSession _session;
    private readonly ICourseService? _courseService;

    private readonly Panel _toolbarPanel;
    private readonly TextEdit _searchEdit;
    private readonly FlowLayoutPanel _filterButtonsPanel;
    private readonly SimpleButton _filterAllBtn;
    private readonly SimpleButton _filterSafeBtn;
    private readonly SimpleButton _filterWarningBtn;
    private readonly SimpleButton _filterCriticalBtn;
    private readonly SimpleButton _addButton;
    private readonly SimpleButton _editButton;
    private readonly SimpleButton _deleteButton;
    private readonly LabelControl _countLabel;
    private readonly GridControl _grid;
    private readonly GridView _gridView;

    private IReadOnlyList<CourseSummaryDto> _allCourses = Array.Empty<CourseSummaryDto>();
    private string _activeRiskFilter = "all";

    public event EventHandler? CoursesChanged;

    public CoursesView(IUserSession session, ICourseService? courseService = null)
    {
        _session = session;
        _courseService = courseService;

        Dock = DockStyle.Fill;
        Padding = new Padding(ThemeSpacing.OuterMargin, 8, ThemeSpacing.OuterMargin, ThemeSpacing.OuterMargin);

        // Üst araç çubuğu
        _toolbarPanel = new Panel
        {
            Dock = DockStyle.Top,
            Height = 46,
            Padding = new Padding(0, 0, 0, ThemeSpacing.ItemGap)
        };

        _searchEdit = new TextEdit
        {
            Dock = DockStyle.Left,
            Width = 175
        };
        _searchEdit.Properties.NullValuePrompt = "Ders veya kod ara...";
        _searchEdit.Properties.NullValuePromptShowForEmptyValue = true;
        _searchEdit.EditValueChanged += (_, _) => ApplyFilter();

        _filterButtonsPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Left,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Padding = new Padding(8, 0, 0, 0)
        };

        _filterAllBtn = CreateFilterButton("Tümü (0)", "all", 82);
        _filterSafeBtn = CreateFilterButton("Güvenli (0)", "safe", 94);
        _filterWarningBtn = CreateFilterButton("Dikkat (0)", "warning", 88);
        _filterCriticalBtn = CreateFilterButton("Sınır Aşıldı (0)", "critical", 122);

        _filterButtonsPanel.Controls.Add(_filterAllBtn);
        _filterButtonsPanel.Controls.Add(_filterSafeBtn);
        _filterButtonsPanel.Controls.Add(_filterWarningBtn);
        _filterButtonsPanel.Controls.Add(_filterCriticalBtn);

        var actionsFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            Width = 294,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            Padding = Padding.Empty
        };

        _addButton = new SimpleButton { Text = "Yeni Ders", Width = 108, AllowFocus = false };
        _addButton.ImageOptions.SvgImageSize = new Size(14, 14);
        _addButton.ImageOptions.ImageToTextAlignment = ImageAlignToText.LeftCenter;
        _addButton.ImageOptions.ImageToTextIndent = 6;
        _addButton.Click += async (_, _) => await AddCourseAsync();

        _editButton = new SimpleButton { Text = "Düzenle", Width = 86, Margin = new Padding(0, 0, 6, 0), AllowFocus = false };
        _editButton.Click += async (_, _) => await EditSelectedCourseAsync();

        _deleteButton = new SimpleButton { Text = "Sil", Width = 72, Margin = new Padding(0, 0, 6, 0), AllowFocus = false };
        _deleteButton.Click += async (_, _) => await DeleteSelectedCourseAsync();

        actionsFlow.Controls.Add(_addButton);
        actionsFlow.Controls.Add(_editButton);
        actionsFlow.Controls.Add(_deleteButton);

        _toolbarPanel.Controls.Add(actionsFlow);
        _toolbarPanel.Controls.Add(_filterButtonsPanel);
        _toolbarPanel.Controls.Add(_searchEdit);

        // Ana tablo kartı
        var card = new ModernCardPanel { Dock = DockStyle.Fill };

        var cardHeader = new Panel
        {
            Dock = DockStyle.Top,
            Height = 32,
            Padding = new Padding(0, 0, 0, 8)
        };

        _countLabel = new LabelControl
        {
            Dock = DockStyle.Left,
            AutoSizeMode = LabelAutoSizeMode.Horizontal,
            Text = "Toplam 0 ders"
        };
        _countLabel.Appearance.Font = ThemeTypography.Caption;
        _countLabel.Appearance.Options.UseFont = true;
        _countLabel.Appearance.Options.UseForeColor = true;
        cardHeader.Controls.Add(_countLabel);

        _grid = new GridControl { Dock = DockStyle.Fill };
        _gridView = new GridView(_grid);
        _grid.MainView = _gridView;
        _grid.ViewCollection.Add(_gridView);
        _gridView.CustomDrawCell += GridView_CustomDrawCell;
        _gridView.DoubleClick += async (_, _) => await EditSelectedCourseAsync();

        ConfigureColumns();

        card.Controls.Add(_grid);
        card.Controls.Add(cardHeader);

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
            if (c is FlowLayoutPanel flp)
            {
                flp.BackColor = p.PageBackground;
            }
        }

        _countLabel.Parent!.BackColor = p.Surface;
        _countLabel.Appearance.ForeColor = p.TextSecondary;

        DesignSystem.StyleInput(_searchEdit);
        DesignSystem.StylePrimaryButton(_addButton);
        _addButton.ImageOptions.SvgImage = SvgIcons.Get("plus", p.PrimaryTextOnAccent);
        DesignSystem.StyleSecondaryButton(_editButton);
        DesignSystem.StyleSecondaryButton(_deleteButton);
        StyleFilterButtons();
        DesignSystem.StyleGrid(_grid, _gridView, highlightFocusedRow: true);
    }

    private SimpleButton CreateFilterButton(string text, string filterKey, int width)
    {
        var btn = new SimpleButton
        {
            Text = text,
            Tag = filterKey,
            Width = width,
            Margin = new Padding(0, 0, 4, 0),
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
        SimpleButton[] buttons = { _filterAllBtn, _filterSafeBtn, _filterWarningBtn, _filterCriticalBtn };
        foreach (var btn in buttons)
        {
            DesignSystem.StyleSecondaryButton(btn);
            bool active = string.Equals(btn.Tag as string, _activeRiskFilter, StringComparison.Ordinal);
            btn.Appearance.BackColor = active ? p.PrimarySoft : p.Surface;
            btn.Appearance.ForeColor = active ? p.Primary : p.TextSecondary;
            btn.Appearance.Font = active ? ThemeTypography.BodyStrong : ThemeTypography.Body;
            btn.Appearance.Options.UseBackColor = true;
            btn.Appearance.Options.UseForeColor = true;
            btn.Appearance.Options.UseFont = true;
        }
    }

    public async Task RefreshDataAsync()
    {
        if (!_session.IsAuthenticated || _courseService is null)
        {
            _allCourses = Array.Empty<CourseSummaryDto>();
            UpdateFilterCounts();
            ApplyFilter();
            return;
        }

        _allCourses = await _courseService.GetAllForUserAsync(_session.CurrentUserId!.Value);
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

        var rows = filtered.Select(c => new CourseGridRow(
            c.Id,
            c.Code ?? "-",
            c.Name,
            c.Instructor ?? "-",
            $"%{c.MaxAbsencePercent}",
            c.TotalSessions,
            $"{c.Stats.AbsentCount} / {c.Stats.MaxAllowedAbsences}",
            Math.Max(0, c.Stats.RemainingAbsences),
            DesignSystem.GetRiskLabel(c.Stats.RiskLevel),
            c.Stats.RiskLevel,
            c)).ToList();

        _grid.DataSource = rows;
        _countLabel.Text = $"Toplam {rows.Count} ders listeleniyor";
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

    private async Task EditSelectedCourseAsync()
    {
        if (!_session.IsAuthenticated || _courseService is null)
        {
            return;
        }

        if (_gridView.GetFocusedRow() is not CourseGridRow selected)
        {
            XtraMessageBox.Show(FindForm(), "Lütfen düzenlemek için bir ders seçin.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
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

    private async Task DeleteSelectedCourseAsync()
    {
        if (!_session.IsAuthenticated || _courseService is null)
        {
            return;
        }

        if (_gridView.GetFocusedRow() is not CourseGridRow selected)
        {
            XtraMessageBox.Show(FindForm(), "Lütfen silmek için bir ders seçin.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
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
        _gridView.Columns.AddVisible(nameof(CourseGridRow.Code), "Kod").Width = 90;
        _gridView.Columns.AddVisible(nameof(CourseGridRow.Name), "Ders Adı").Width = 240;
        _gridView.Columns.AddVisible(nameof(CourseGridRow.Instructor), "Öğretim Elemanı").Width = 170;
        _gridView.Columns.AddVisible(nameof(CourseGridRow.MaxPercent), "Sınır").Width = 70;
        _gridView.Columns.AddVisible(nameof(CourseGridRow.TotalSessions), "Oturum").Width = 70;
        _gridView.Columns.AddVisible(nameof(CourseGridRow.AbsenceRatio), "Devamsızlık").Width = 100;
        _gridView.Columns.AddVisible(nameof(CourseGridRow.Remaining), "Kalan Hak").Width = 85;
        _gridView.Columns.AddVisible(nameof(CourseGridRow.RiskLabel), "Durum").Width = 115;
        _gridView.OptionsView.ColumnAutoWidth = true;
    }

    private void GridView_CustomDrawCell(object sender, RowCellCustomDrawEventArgs e)
    {
        if (e.Column.FieldName != nameof(CourseGridRow.RiskLabel))
        {
            return;
        }

        if (_gridView.GetRow(e.RowHandle) is CourseGridRow row)
        {
            var (back, fore) = DesignSystem.GetRiskColors(row.RiskLevel);
            DesignSystem.DrawStatusPill(e, row.RiskLabel, back, fore);
        }
    }

    private sealed record CourseGridRow(
        int Id,
        string Code,
        string Name,
        string Instructor,
        string MaxPercent,
        short TotalSessions,
        string AbsenceRatio,
        int Remaining,
        string RiskLabel,
        AbsenceRiskLevel RiskLevel,
        CourseSummaryDto Source);
}
