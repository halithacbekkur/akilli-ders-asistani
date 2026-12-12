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
/// DevExpress GridControl tabanlı canlı Ödev ve Görev Yönetimi ekranı.
/// </summary>
public sealed class AssignmentsView : XtraUserControl
{
    private readonly IUserSession _session;
    private readonly IAssignmentService? _assignmentService;
    private readonly ICourseService? _courseService;

    private readonly Panel _toolbarPanel;
    private readonly ComboBoxEdit _filterCombo;
    private readonly SimpleButton _toggleBtn;
    private readonly SimpleButton _addBtn;
    private readonly SimpleButton _editBtn;
    private readonly SimpleButton _deleteBtn;
    private readonly GridControl _grid;
    private readonly GridView _view;

    private IReadOnlyList<AssignmentDto> _items = Array.Empty<AssignmentDto>();

    public event EventHandler? AssignmentsChanged;

    public AssignmentsView(
        IUserSession session,
        IAssignmentService? assignmentService = null,
        ICourseService? courseService = null)
    {
        _session = session;
        _assignmentService = assignmentService;
        _courseService = courseService;

        Dock = DockStyle.Fill;
        Padding = new Padding(ThemeSpacing.OuterMargin, 8, ThemeSpacing.OuterMargin, ThemeSpacing.OuterMargin);

        _toolbarPanel = new Panel { Dock = DockStyle.Top, Height = 46, Padding = new Padding(0, 0, 0, ThemeSpacing.ItemGap) };

        _filterCombo = new ComboBoxEdit { Dock = DockStyle.Left, Width = 200 };
        _filterCombo.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        _filterCombo.Properties.Items.AddRange(new[] { "Tüm Görevler", "Bekleyenler", "Tamamlananlar" });
        _filterCombo.SelectedIndex = 0;
        _filterCombo.SelectedIndexChanged += (_, _) => ApplyFilter();

        var actionsFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            Width = 490,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            Padding = Padding.Empty
        };

        _addBtn = new SimpleButton { Text = "Ödev Ekle", Width = 112, AllowFocus = false };
        _addBtn.ImageOptions.SvgImageSize = new Size(14, 14);
        _addBtn.ImageOptions.ImageToTextAlignment = ImageAlignToText.LeftCenter;
        _addBtn.ImageOptions.ImageToTextIndent = 6;
        _addBtn.Click += async (_, _) => await AddAsync();

        _toggleBtn = new SimpleButton { Text = "Durum Değiştir", Width = 122, Margin = new Padding(0, 0, 8, 0), AllowFocus = false };
        _toggleBtn.Click += async (_, _) => await ToggleSelectedAsync();

        _editBtn = new SimpleButton { Text = "Düzenle", Width = 86, Margin = new Padding(0, 0, 8, 0), AllowFocus = false };
        _editBtn.Click += async (_, _) => await EditSelectedAsync();

        _deleteBtn = new SimpleButton { Text = "Sil", Width = 72, Margin = new Padding(0, 0, 8, 0), AllowFocus = false };
        _deleteBtn.Click += async (_, _) => await DeleteSelectedAsync();

        actionsFlow.Controls.Add(_addBtn);
        actionsFlow.Controls.Add(_toggleBtn);
        actionsFlow.Controls.Add(_editBtn);
        actionsFlow.Controls.Add(_deleteBtn);

        _toolbarPanel.Controls.Add(actionsFlow);
        _toolbarPanel.Controls.Add(_filterCombo);

        var card = new ModernCardPanel { Dock = DockStyle.Fill };
        _grid = new GridControl { Dock = DockStyle.Fill };
        _view = new GridView(_grid);
        _grid.MainView = _view;
        _grid.ViewCollection.Add(_view);
        _view.CustomDrawCell += View_CustomDrawCell;
        _view.DoubleClick += async (_, _) => await ToggleSelectedAsync();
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

        DesignSystem.StyleInput(_filterCombo);
        DesignSystem.StylePrimaryButton(_addBtn);
        _addBtn.ImageOptions.SvgImage = SvgIcons.Get("plus", p.PrimaryTextOnAccent);
        DesignSystem.StyleSecondaryButton(_toggleBtn);
        DesignSystem.StyleSecondaryButton(_editBtn);
        DesignSystem.StyleSecondaryButton(_deleteBtn);
        DesignSystem.StyleGrid(_grid, _view, highlightFocusedRow: true);
    }

    public void SetEmbeddedMode() => Padding = Padding.Empty;

    public async Task RefreshDataAsync()
    {
        if (!_session.IsAuthenticated || _assignmentService is null)
        {
            _items = Array.Empty<AssignmentDto>();
        }
        else
        {
            _items = await _assignmentService.GetAllForUserAsync(_session.CurrentUserId!.Value);
        }
        ApplyFilter();
    }

    private void ApplyFilter()
    {
        IEnumerable<AssignmentDto> filtered = _filterCombo.SelectedIndex switch
        {
            1 => _items.Where(a => !a.IsCompleted),
            2 => _items.Where(a => a.IsCompleted),
            _ => _items
        };

        var tr = new CultureInfo("tr-TR");
        var today = DateTime.Today;
        _grid.DataSource = filtered.Select(a =>
        {
            int days = (a.DueDate.Date - today).Days;
            string status = a.IsCompleted ? "Tamamlandı" : (days < 0 ? "Gecikti" : "Bekliyor");
            string remain = a.IsCompleted ? "-" : (days < 0 ? $"{Math.Abs(days)} gün geçti" : (days == 0 ? "Bugün" : $"{days} gün kaldı"));
            return new AssignmentGridRow(
                a.Id,
                status,
                a.Title,
                a.CourseName ?? "Genel Görev",
                a.DueDate.ToString("dd MMM yyyy • HH:mm", tr),
                remain,
                a.Description ?? "-",
                a.IsCompleted,
                days,
                a);
        }).ToList();
    }

    private async Task AddAsync()
    {
        if (!_session.IsAuthenticated || _assignmentService is null || _courseService is null) return;
        var courses = await _courseService.GetAllForUserAsync(_session.CurrentUserId!.Value);

        using var dialog = new AssignmentEditDialog(courses);
        if (dialog.ShowDialog(FindForm()) != DialogResult.OK) return;

        try
        {
            await _assignmentService.CreateAsync(_session.CurrentUserId!.Value, new CreateAssignmentRequest(
                dialog.SelectedCourseId, dialog.AssignmentTitle, dialog.Description, dialog.DueDateTime));
            await RefreshDataAsync();
            AssignmentsChanged?.Invoke(this, EventArgs.Empty);
        }
        catch (DomainException ex)
        {
            XtraMessageBox.Show(FindForm(), ex.Message, "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private async Task ToggleSelectedAsync()
    {
        if (!_session.IsAuthenticated || _assignmentService is null) return;
        if (_view.GetFocusedRow() is not AssignmentGridRow row) return;

        await _assignmentService.ToggleCompleteAsync(_session.CurrentUserId!.Value, row.Id);
        await RefreshDataAsync();
        AssignmentsChanged?.Invoke(this, EventArgs.Empty);
    }

    private async Task EditSelectedAsync()
    {
        if (!_session.IsAuthenticated || _assignmentService is null || _courseService is null) return;
        if (_view.GetFocusedRow() is not AssignmentGridRow row) return;

        var courses = await _courseService.GetAllForUserAsync(_session.CurrentUserId!.Value);
        using var dialog = new AssignmentEditDialog(courses, row.Source);
        if (dialog.ShowDialog(FindForm()) != DialogResult.OK) return;

        await _assignmentService.UpdateAsync(_session.CurrentUserId!.Value, new UpdateAssignmentRequest(
            row.Id, dialog.SelectedCourseId, dialog.AssignmentTitle, dialog.Description, dialog.DueDateTime, dialog.IsCompleted));
        await RefreshDataAsync();
        AssignmentsChanged?.Invoke(this, EventArgs.Empty);
    }

    private async Task DeleteSelectedAsync()
    {
        if (!_session.IsAuthenticated || _assignmentService is null) return;
        if (_view.GetFocusedRow() is not AssignmentGridRow row) return;

        if (XtraMessageBox.Show(FindForm(), $"\"{row.Title}\" ödev/görevini silmek istiyor musunuz?", "Silme Onayı", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
            return;

        await _assignmentService.DeleteAsync(_session.CurrentUserId!.Value, row.Id);
        await RefreshDataAsync();
        AssignmentsChanged?.Invoke(this, EventArgs.Empty);
    }

    private void ConfigureColumns()
    {
        _view.Columns.Clear();
        _view.Columns.AddVisible(nameof(AssignmentGridRow.StatusText), "Durum").Width = 110;
        _view.Columns.AddVisible(nameof(AssignmentGridRow.Title), "Başlık").Width = 220;
        _view.Columns.AddVisible(nameof(AssignmentGridRow.CourseName), "Ders").Width = 160;
        _view.Columns.AddVisible(nameof(AssignmentGridRow.DueText), "Son Teslim").Width = 145;
        _view.Columns.AddVisible(nameof(AssignmentGridRow.RemainingText), "Kalan").Width = 105;
        _view.Columns.AddVisible(nameof(AssignmentGridRow.Description), "Açıklama").Width = 180;
        _view.OptionsView.ColumnAutoWidth = true;
    }

    private void View_CustomDrawCell(object sender, RowCellCustomDrawEventArgs e)
    {
        if (e.Column.FieldName != nameof(AssignmentGridRow.StatusText)) return;
        if (_view.GetRow(e.RowHandle) is AssignmentGridRow row)
        {
            var p = ThemePalette.Current;
            (Color back, Color fore) = row.IsCompleted
                ? (p.SafeBack, p.SafeFore)
                : (row.DaysLeft < 0 ? (p.CriticalBack, p.CriticalFore) : (p.WarningBack, p.WarningFore));
            DesignSystem.DrawStatusPill(e, row.StatusText, back, fore);
        }
    }

    private sealed record AssignmentGridRow(
        int Id,
        string StatusText,
        string Title,
        string CourseName,
        string DueText,
        string RemainingText,
        string Description,
        bool IsCompleted,
        int DaysLeft,
        AssignmentDto Source);
}
