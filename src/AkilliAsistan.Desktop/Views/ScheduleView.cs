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
using DevExpress.XtraGrid.Views.Grid;

namespace AkilliAsistan.Desktop.Views;

/// <summary>
/// 7 günlük zaman ızgarası + DevExpress GridControl liste görünümlü canlı Haftalık Ders Programı ekranı.
/// </summary>
public sealed class ScheduleView : XtraUserControl
{
    private readonly IUserSession _session;
    private readonly IScheduleService? _scheduleService;
    private readonly ICourseService? _courseService;

    private readonly Panel _toolbarPanel;
    private readonly SimpleButton _gridModeButton;
    private readonly SimpleButton _listModeButton;
    private readonly SimpleButton _addButton;
    private readonly SimpleButton _editButton;
    private readonly SimpleButton _deleteButton;

    private readonly WeeklyScheduleGridControl _weeklyGrid;
    private readonly GridControl _listGrid;
    private readonly GridView _listGridView;

    private bool _isListMode;
    private IReadOnlyList<ScheduleSlotDto> _slots = Array.Empty<ScheduleSlotDto>();

    public event EventHandler? ScheduleChanged;

    public ScheduleView(
        IUserSession session,
        IScheduleService? scheduleService = null,
        ICourseService? courseService = null)
    {
        _session = session;
        _scheduleService = scheduleService;
        _courseService = courseService;

        Dock = DockStyle.Fill;
        Padding = new Padding(ThemeSpacing.OuterMargin, 8, ThemeSpacing.OuterMargin, ThemeSpacing.OuterMargin);

        _toolbarPanel = new Panel
        {
            Dock = DockStyle.Top,
            Height = 46,
            Padding = new Padding(0, 0, 0, ThemeSpacing.ItemGap)
        };

        var leftFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Left,
            Width = 250,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Padding = Padding.Empty
        };

        _gridModeButton = new SimpleButton { Text = "Haftalık Izgara", Width = 120, Margin = new Padding(0, 0, 8, 0), AllowFocus = false };
        _listModeButton = new SimpleButton { Text = "Liste Tablosu", Width = 110, AllowFocus = false };
        _gridModeButton.Click += (_, _) => SetViewMode(listMode: false);
        _listModeButton.Click += (_, _) => SetViewMode(listMode: true);
        leftFlow.Controls.Add(_gridModeButton);
        leftFlow.Controls.Add(_listModeButton);

        var rightFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            Width = 360,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            Padding = Padding.Empty
        };

        _addButton = new SimpleButton { Text = "Oturum Ekle", Width = 126, AllowFocus = false };
        _addButton.ImageOptions.SvgImageSize = new Size(14, 14);
        _addButton.ImageOptions.ImageToTextAlignment = ImageAlignToText.LeftCenter;
        _addButton.ImageOptions.ImageToTextIndent = 6;
        _addButton.Click += async (_, _) => await AddSlotAsync();

        _editButton = new SimpleButton { Text = "Düzenle", Width = 90, Margin = new Padding(0, 0, 8, 0), AllowFocus = false };
        _editButton.Click += async (_, _) => await EditSelectedSlotAsync();

        _deleteButton = new SimpleButton { Text = "Sil", Width = 76, Margin = new Padding(0, 0, 8, 0), AllowFocus = false };
        _deleteButton.Click += async (_, _) => await DeleteSelectedSlotAsync();

        rightFlow.Controls.Add(_addButton);
        rightFlow.Controls.Add(_editButton);
        rightFlow.Controls.Add(_deleteButton);

        _toolbarPanel.Controls.Add(rightFlow);
        _toolbarPanel.Controls.Add(leftFlow);

        var card = new ModernCardPanel { Dock = DockStyle.Fill };

        _weeklyGrid = new WeeklyScheduleGridControl { Dock = DockStyle.Fill };
        _weeklyGrid.SlotDoubleClicked += async (_, _) => await EditSelectedSlotAsync();

        _listGrid = new GridControl { Dock = DockStyle.Fill, Visible = false };
        _listGridView = new GridView(_listGrid);
        _listGrid.MainView = _listGridView;
        _listGrid.ViewCollection.Add(_listGridView);
        _listGridView.DoubleClick += async (_, _) => await EditSelectedSlotAsync();
        ConfigureListColumns();

        card.Controls.Add(_weeklyGrid);
        card.Controls.Add(_listGrid);

        Controls.Add(card);
        Controls.Add(_toolbarPanel);

        SetViewMode(listMode: false);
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

        if (_isListMode)
        {
            DesignSystem.StylePrimaryButton(_listModeButton);
            DesignSystem.StyleSecondaryButton(_gridModeButton);
        }
        else
        {
            DesignSystem.StylePrimaryButton(_gridModeButton);
            DesignSystem.StyleSecondaryButton(_listModeButton);
        }

        DesignSystem.StylePrimaryButton(_addButton);
        _addButton.ImageOptions.SvgImage = SvgIcons.Get("plus", p.PrimaryTextOnAccent);
        DesignSystem.StyleSecondaryButton(_editButton);
        DesignSystem.StyleSecondaryButton(_deleteButton);
        DesignSystem.StyleGrid(_listGrid, _listGridView, highlightFocusedRow: true);
    }

    private void SetViewMode(bool listMode)
    {
        _isListMode = listMode;
        _weeklyGrid.Visible = !listMode;
        _listGrid.Visible = listMode;
        ApplyTheme();
    }

    public async Task RefreshDataAsync()
    {
        if (!_session.IsAuthenticated || _scheduleService is null)
        {
            _slots = Array.Empty<ScheduleSlotDto>();
        }
        else
        {
            _slots = await _scheduleService.GetWeeklyScheduleAsync(_session.CurrentUserId!.Value);
        }

        _weeklyGrid.SetSlots(_slots);
        _listGrid.DataSource = _slots.Select(s => new ScheduleListRow(
            s.Id,
            GetDayName(s.DayOfWeek),
            $"{s.StartTime:HH\\:mm} - {s.EndTime:HH\\:mm}",
            s.CourseName,
            s.Classroom ?? "-",
            s.ReminderMinutesBefore.HasValue ? $"{s.ReminderMinutesBefore} dk (özel)" : $"{s.EffectiveReminderMinutes} dk (varsayılan)",
            s)).ToList();
    }

    private ScheduleSlotDto? GetSelectedSlot()
    {
        if (_isListMode)
        {
            return (_listGridView.GetFocusedRow() as ScheduleListRow)?.Source;
        }
        return _weeklyGrid.SelectedSlot;
    }

    private async Task AddSlotAsync()
    {
        if (!_session.IsAuthenticated || _scheduleService is null || _courseService is null)
        {
            return;
        }

        var courses = await _courseService.GetAllForUserAsync(_session.CurrentUserId!.Value);
        if (courses.Count == 0)
        {
            XtraMessageBox.Show(FindForm(), "Oturum eklemeden önce 'Dersler' sekmesinden en az bir ders tanımlayın.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        using var dialog = new ScheduleSlotEditDialog(courses);
        if (dialog.ShowDialog(FindForm()) != DialogResult.OK)
        {
            return;
        }

        try
        {
            await _scheduleService.CreateAsync(_session.CurrentUserId!.Value, new CreateScheduleSlotRequest(
                dialog.SelectedCourseId,
                dialog.SelectedDay,
                dialog.StartTime,
                dialog.EndTime,
                dialog.Classroom,
                dialog.ReminderMinutesBefore));

            await RefreshDataAsync();
            ScheduleChanged?.Invoke(this, EventArgs.Empty);
        }
        catch (DomainException ex)
        {
            XtraMessageBox.Show(FindForm(), ex.Message, "Çakışma / Doğrulama", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private async Task EditSelectedSlotAsync()
    {
        if (!_session.IsAuthenticated || _scheduleService is null || _courseService is null)
        {
            return;
        }

        var selected = GetSelectedSlot();
        if (selected is null)
        {
            XtraMessageBox.Show(FindForm(), "Lütfen düzenlemek için bir oturum seçin.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var courses = await _courseService.GetAllForUserAsync(_session.CurrentUserId!.Value);
        using var dialog = new ScheduleSlotEditDialog(courses, selected);
        if (dialog.ShowDialog(FindForm()) != DialogResult.OK)
        {
            return;
        }

        try
        {
            await _scheduleService.UpdateAsync(_session.CurrentUserId!.Value, new UpdateScheduleSlotRequest(
                selected.Id,
                dialog.SelectedCourseId,
                dialog.SelectedDay,
                dialog.StartTime,
                dialog.EndTime,
                dialog.Classroom,
                dialog.ReminderMinutesBefore));

            await RefreshDataAsync();
            ScheduleChanged?.Invoke(this, EventArgs.Empty);
        }
        catch (DomainException ex)
        {
            XtraMessageBox.Show(FindForm(), ex.Message, "Çakışma / Doğrulama", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private async Task DeleteSelectedSlotAsync()
    {
        if (!_session.IsAuthenticated || _scheduleService is null)
        {
            return;
        }

        var selected = GetSelectedSlot();
        if (selected is null)
        {
            XtraMessageBox.Show(FindForm(), "Lütfen silmek için bir oturum seçin.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var confirm = XtraMessageBox.Show(
            FindForm(),
            $"{GetDayName(selected.DayOfWeek)} {selected.StartTime:HH\\:mm} — {selected.CourseName} oturumunu silmek istiyor musunuz?\n(Geçmiş yoklama kayıtlarınız korunacaktır.)",
            "Silme Onayı",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning);

        if (confirm != DialogResult.Yes)
        {
            return;
        }

        await _scheduleService.DeleteAsync(_session.CurrentUserId!.Value, selected.Id);
        await RefreshDataAsync();
        ScheduleChanged?.Invoke(this, EventArgs.Empty);
    }

    private void ConfigureListColumns()
    {
        _listGridView.Columns.Clear();
        _listGridView.Columns.AddVisible(nameof(ScheduleListRow.DayName), "Gün").Width = 110;
        _listGridView.Columns.AddVisible(nameof(ScheduleListRow.TimeRange), "Saat Aralığı").Width = 120;
        _listGridView.Columns.AddVisible(nameof(ScheduleListRow.CourseName), "Ders").Width = 240;
        _listGridView.Columns.AddVisible(nameof(ScheduleListRow.Classroom), "Sınıf").Width = 140;
        _listGridView.Columns.AddVisible(nameof(ScheduleListRow.ReminderText), "Hatırlatma").Width = 150;
        _listGridView.OptionsView.ColumnAutoWidth = true;
    }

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

    private sealed record ScheduleListRow(
        int Id,
        string DayName,
        string TimeRange,
        string CourseName,
        string Classroom,
        string ReminderText,
        ScheduleSlotDto Source);
}
