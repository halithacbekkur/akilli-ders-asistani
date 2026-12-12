using System.Globalization;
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
/// DevExpress GridControl tabanlı canlı Sınav Takvimi ekranı.
/// </summary>
public sealed class ExamsView : XtraUserControl
{
    private readonly IUserSession _session;
    private readonly IExamService? _examService;
    private readonly ICourseService? _courseService;

    private readonly Panel _toolbarPanel;
    private readonly TextEdit _searchEdit;
    private readonly SimpleButton _addBtn;
    private readonly SimpleButton _editBtn;
    private readonly SimpleButton _deleteBtn;
    private readonly GridControl _grid;
    private readonly GridView _view;

    private IReadOnlyList<ExamDto> _exams = Array.Empty<ExamDto>();

    public event EventHandler? ExamsChanged;

    public ExamsView(IUserSession session, IExamService? examService = null, ICourseService? courseService = null)
    {
        _session = session;
        _examService = examService;
        _courseService = courseService;

        Dock = DockStyle.Fill;
        Padding = new Padding(ThemeSpacing.OuterMargin, 8, ThemeSpacing.OuterMargin, ThemeSpacing.OuterMargin);

        _toolbarPanel = new Panel { Dock = DockStyle.Top, Height = 46, Padding = new Padding(0, 0, 0, ThemeSpacing.ItemGap) };

        _searchEdit = new TextEdit { Dock = DockStyle.Left, Width = 300 };
        _searchEdit.Properties.NullValuePrompt = "Sınav adı, ders veya yer ara...";
        _searchEdit.Properties.NullValuePromptShowForEmptyValue = true;
        _searchEdit.EditValueChanged += (_, _) => ApplyFilter();

        var actionsFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            Width = 340,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            Padding = Padding.Empty
        };

        _addBtn = new SimpleButton { Text = "Sınav Ekle", Width = 116, AllowFocus = false };
        _addBtn.ImageOptions.SvgImageSize = new Size(14, 14);
        _addBtn.ImageOptions.ImageToTextAlignment = ImageAlignToText.LeftCenter;
        _addBtn.ImageOptions.ImageToTextIndent = 6;
        _addBtn.Click += async (_, _) => await AddExamAsync();

        _editBtn = new SimpleButton { Text = "Düzenle", Width = 90, Margin = new Padding(0, 0, 8, 0), AllowFocus = false };
        _editBtn.Click += async (_, _) => await EditExamAsync();

        _deleteBtn = new SimpleButton { Text = "Sil", Width = 76, Margin = new Padding(0, 0, 8, 0), AllowFocus = false };
        _deleteBtn.Click += async (_, _) => await DeleteExamAsync();

        actionsFlow.Controls.Add(_addBtn);
        actionsFlow.Controls.Add(_editBtn);
        actionsFlow.Controls.Add(_deleteBtn);

        _toolbarPanel.Controls.Add(actionsFlow);
        _toolbarPanel.Controls.Add(_searchEdit);

        var card = new ModernCardPanel { Dock = DockStyle.Fill };
        _grid = new GridControl { Dock = DockStyle.Fill };
        _view = new GridView(_grid);
        _grid.MainView = _view;
        _grid.ViewCollection.Add(_view);
        _view.CustomDrawCell += View_CustomDrawCell;
        _view.DoubleClick += async (_, _) => await EditExamAsync();
        ConfigureColumns();

        card.Controls.Add(_grid);
        Controls.Add(card);
        Controls.Add(_toolbarPanel);

        ApplyTheme();
        ThemePalette.ThemeChanged += OnThemeChanged;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) ThemePalette.ThemeChanged -= OnThemeChanged;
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
            if (c is FlowLayoutPanel f) f.BackColor = p.PageBackground;
        }

        DesignSystem.StyleInput(_searchEdit);
        DesignSystem.StylePrimaryButton(_addBtn);
        _addBtn.ImageOptions.SvgImage = SvgIcons.Get("plus", p.PrimaryTextOnAccent);
        DesignSystem.StyleSecondaryButton(_editBtn);
        DesignSystem.StyleSecondaryButton(_deleteBtn);
        DesignSystem.StyleGrid(_grid, _view, highlightFocusedRow: true);
    }

    public void SetEmbeddedMode() => Padding = Padding.Empty;

    public async Task RefreshDataAsync()
    {
        if (!_session.IsAuthenticated || _examService is null)
        {
            _exams = Array.Empty<ExamDto>();
        }
        else
        {
            _exams = await _examService.GetAllForUserAsync(_session.CurrentUserId!.Value);
        }
        ApplyFilter();
    }

    private void ApplyFilter()
    {
        string term = _searchEdit.Text?.Trim() ?? string.Empty;
        IEnumerable<ExamDto> filtered = _exams;
        if (!string.IsNullOrEmpty(term))
        {
            filtered = filtered.Where(e =>
                e.Title.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                (e.CourseName?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false) ||
                (e.Location?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false));
        }

        var tr = new CultureInfo("tr-TR");
        var today = DateTime.Today;
        _grid.DataSource = filtered.Select(e =>
        {
            int days = (e.ExamDate.Date - today).Days;
            string remain = days < 0 ? "Geçti" : (days == 0 ? "Bugün" : $"{days} gün kaldı");
            return new ExamGridRow(
                e.Id,
                e.ExamDate.ToString("dd MMM yyyy • HH:mm", tr),
                e.Title,
                e.CourseName ?? "Genel",
                e.Location ?? "-",
                remain,
                days,
                e);
        }).ToList();
    }

    private async Task AddExamAsync()
    {
        if (!_session.IsAuthenticated || _examService is null || _courseService is null) return;
        var courses = await _courseService.GetAllForUserAsync(_session.CurrentUserId!.Value);

        using var dialog = new ExamEditDialog(courses);
        if (dialog.ShowDialog(FindForm()) != DialogResult.OK) return;

        try
        {
            await _examService.CreateAsync(_session.CurrentUserId!.Value, new CreateExamRequest(
                dialog.SelectedCourseId, dialog.ExamTitle, dialog.ExamDateTime, dialog.LocationText, dialog.Notes));
            await RefreshDataAsync();
            ExamsChanged?.Invoke(this, EventArgs.Empty);
        }
        catch (DomainException ex)
        {
            XtraMessageBox.Show(FindForm(), ex.Message, "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private async Task EditExamAsync()
    {
        if (!_session.IsAuthenticated || _examService is null || _courseService is null) return;
        if (_view.GetFocusedRow() is not ExamGridRow row) return;

        var courses = await _courseService.GetAllForUserAsync(_session.CurrentUserId!.Value);
        using var dialog = new ExamEditDialog(courses, row.Source);
        if (dialog.ShowDialog(FindForm()) != DialogResult.OK) return;

        try
        {
            await _examService.UpdateAsync(_session.CurrentUserId!.Value, new UpdateExamRequest(
                row.Id, dialog.SelectedCourseId, dialog.ExamTitle, dialog.ExamDateTime, dialog.LocationText, dialog.Notes));
            await RefreshDataAsync();
            ExamsChanged?.Invoke(this, EventArgs.Empty);
        }
        catch (DomainException ex)
        {
            XtraMessageBox.Show(FindForm(), ex.Message, "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private async Task DeleteExamAsync()
    {
        if (!_session.IsAuthenticated || _examService is null) return;
        if (_view.GetFocusedRow() is not ExamGridRow row) return;

        if (XtraMessageBox.Show(FindForm(), $"\"{row.Title}\" sınavını silmek istiyor musunuz?", "Silme Onayı", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
            return;

        await _examService.DeleteAsync(_session.CurrentUserId!.Value, row.Id);
        await RefreshDataAsync();
        ExamsChanged?.Invoke(this, EventArgs.Empty);
    }

    private void ConfigureColumns()
    {
        _view.Columns.Clear();
        _view.Columns.AddVisible(nameof(ExamGridRow.DateText), "Tarih & Saat").Width = 155;
        _view.Columns.AddVisible(nameof(ExamGridRow.Title), "Sınav").Width = 240;
        _view.Columns.AddVisible(nameof(ExamGridRow.CourseName), "Ders").Width = 180;
        _view.Columns.AddVisible(nameof(ExamGridRow.Location), "Yer").Width = 140;
        _view.Columns.AddVisible(nameof(ExamGridRow.RemainingText), "Kalan").Width = 115;
        _view.OptionsView.ColumnAutoWidth = true;
    }

    private void View_CustomDrawCell(object sender, RowCellCustomDrawEventArgs e)
    {
        if (e.Column.FieldName != nameof(ExamGridRow.RemainingText)) return;
        if (_view.GetRow(e.RowHandle) is ExamGridRow row)
        {
            var p = ThemePalette.Current;
            (Color back, Color fore) = row.DaysLeft < 0
                ? (p.SurfaceSubtle, p.TextMuted)
                : (row.DaysLeft <= 7 ? (p.CriticalBack, p.CriticalFore) : (p.InfoBack, p.InfoFore));
            DesignSystem.DrawStatusPill(e, row.RemainingText, back, fore);
        }
    }

    private sealed record ExamGridRow(int Id, string DateText, string Title, string CourseName, string Location, string RemainingText, int DaysLeft, ExamDto Source);
}
