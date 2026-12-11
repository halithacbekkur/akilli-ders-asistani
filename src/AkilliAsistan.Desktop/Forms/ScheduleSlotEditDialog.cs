using AkilliAsistan.Core.Enums;
using AkilliAsistan.Desktop.Theme;
using AkilliAsistan.Services.DTOs;
using DevExpress.Utils;
using DevExpress.XtraEditors;

namespace AkilliAsistan.Desktop.Forms;

/// <summary>
/// Haftalık program oturumu ekleme/düzenleme diyaloğu (oturuma özel hatırlatma süresi destekli).
/// </summary>
public sealed class ScheduleSlotEditDialog : XtraForm
{
    private readonly ComboBoxEdit _courseCombo;
    private readonly ComboBoxEdit _dayCombo;
    private readonly TimeSpanEdit _startTimeEdit;
    private readonly TimeSpanEdit _endTimeEdit;
    private readonly TextEdit _classroomEdit;
    private readonly CheckEdit _customReminderCheck;
    private readonly SpinEdit _reminderSpin;
    private readonly LabelControl _errorLabel;

    private readonly IReadOnlyList<CourseSummaryDto> _courses;

    private static readonly (IsoDayOfWeek Day, string Name)[] Days =
    {
        (IsoDayOfWeek.Monday, "Pazartesi"),
        (IsoDayOfWeek.Tuesday, "Salı"),
        (IsoDayOfWeek.Wednesday, "Çarşamba"),
        (IsoDayOfWeek.Thursday, "Perşembe"),
        (IsoDayOfWeek.Friday, "Cuma"),
        (IsoDayOfWeek.Saturday, "Cumartesi"),
        (IsoDayOfWeek.Sunday, "Pazar")
    };

    public int SelectedCourseId => _courses[_courseCombo.SelectedIndex].Id;
    public IsoDayOfWeek SelectedDay => Days[_dayCombo.SelectedIndex].Day;
    public TimeOnly StartTime => TimeOnly.FromTimeSpan(_startTimeEdit.TimeSpan);
    public TimeOnly EndTime => TimeOnly.FromTimeSpan(_endTimeEdit.TimeSpan);
    public string? Classroom => string.IsNullOrWhiteSpace(_classroomEdit.Text) ? null : _classroomEdit.Text.Trim();
    public int? ReminderMinutesBefore => _customReminderCheck.Checked ? Convert.ToInt32(_reminderSpin.EditValue ?? 30) : null;

    public ScheduleSlotEditDialog(
        IReadOnlyList<CourseSummaryDto> courses,
        ScheduleSlotDto? existing = null,
        IsoDayOfWeek? defaultDay = null)
    {
        _courses = courses;

        Text = existing is null ? "Yeni Ders Oturumu Ekle" : "Ders Oturumunu Düzenle";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(470, 470);
        Padding = new Padding(20);
        DesignSystem.StyleForm(this);

        var body = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = ThemePalette.PageBackground
        };

        _courseCombo = new ComboBoxEdit { Dock = DockStyle.Top };
        _courseCombo.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        foreach (var c in courses)
        {
            _courseCombo.Properties.Items.Add(string.IsNullOrWhiteSpace(c.Code) ? c.Name : $"{c.Code} — {c.Name}");
        }
        DesignSystem.StyleInput(_courseCombo);
        if (existing is not null)
        {
            int idx = courses.ToList().FindIndex(c => c.Id == existing.CourseId);
            _courseCombo.SelectedIndex = idx >= 0 ? idx : 0;
        }
        else if (courses.Count > 0)
        {
            _courseCombo.SelectedIndex = 0;
        }

        _dayCombo = new ComboBoxEdit { Dock = DockStyle.Top };
        _dayCombo.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        foreach (var d in Days)
        {
            _dayCombo.Properties.Items.Add(d.Name);
        }
        DesignSystem.StyleInput(_dayCombo);
        var targetDay = existing?.DayOfWeek ?? defaultDay ?? IsoDayOfWeek.Monday;
        _dayCombo.SelectedIndex = Math.Max(0, Array.FindIndex(Days, d => d.Day == targetDay));

        _startTimeEdit = new TimeSpanEdit { Dock = DockStyle.Top };
        _startTimeEdit.Properties.AllowEditDays = false;
        _startTimeEdit.Properties.AllowEditSeconds = false;
        _startTimeEdit.Properties.MaskSettings.Set("mask", "HH:mm");
        _startTimeEdit.Properties.DisplayFormat.FormatString = @"hh\:mm";
        _startTimeEdit.Properties.EditFormat.FormatString = @"hh\:mm";
        _startTimeEdit.TimeSpan = (existing?.StartTime ?? new TimeOnly(9, 0)).ToTimeSpan();
        DesignSystem.StyleInput(_startTimeEdit);

        _endTimeEdit = new TimeSpanEdit { Dock = DockStyle.Top };
        _endTimeEdit.Properties.AllowEditDays = false;
        _endTimeEdit.Properties.AllowEditSeconds = false;
        _endTimeEdit.Properties.MaskSettings.Set("mask", "HH:mm");
        _endTimeEdit.Properties.DisplayFormat.FormatString = @"hh\:mm";
        _endTimeEdit.Properties.EditFormat.FormatString = @"hh\:mm";
        _endTimeEdit.TimeSpan = (existing?.EndTime ?? new TimeOnly(11, 0)).ToTimeSpan();
        DesignSystem.StyleInput(_endTimeEdit);

        var timeRow = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 64,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = ThemePalette.PageBackground,
            Margin = Padding.Empty
        };
        timeRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
        timeRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
        timeRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

        var startWrap = WrapField("Başlangıç Saati", _startTimeEdit);
        startWrap.Padding = new Padding(0, 0, 8, 6);
        var endWrap = WrapField("Bitiş Saati", _endTimeEdit);
        endWrap.Padding = new Padding(8, 0, 0, 6);
        timeRow.Controls.Add(startWrap, 0, 0);
        timeRow.Controls.Add(endWrap, 1, 0);

        _classroomEdit = new TextEdit { Dock = DockStyle.Top, Text = existing?.Classroom ?? string.Empty };
        _classroomEdit.Properties.NullValuePrompt = "Örn. A Blok 306 / Laboratuvar 2";
        _classroomEdit.Properties.NullValuePromptShowForEmptyValue = true;
        DesignSystem.StyleInput(_classroomEdit);

        var reminderPanel = new Panel
        {
            Dock = DockStyle.Top,
            Height = 70,
            BackColor = ThemePalette.PageBackground,
            Padding = new Padding(0, 4, 0, 6)
        };

        _customReminderCheck = new CheckEdit
        {
            Text = "Bu oturuma özel ders öncesi hatırlatma süresi belirle (dk)",
            Checked = existing?.ReminderMinutesBefore.HasValue ?? false,
            Dock = DockStyle.Top,
            Height = 24
        };
        _customReminderCheck.Properties.Appearance.Font = ThemeTypography.Body;
        _customReminderCheck.Properties.Appearance.ForeColor = ThemePalette.TextPrimary;
        _customReminderCheck.Properties.Appearance.Options.UseFont = true;
        _customReminderCheck.Properties.Appearance.Options.UseForeColor = true;

        _reminderSpin = new SpinEdit { Dock = DockStyle.Top };
        _reminderSpin.Properties.MinValue = 0;
        _reminderSpin.Properties.MaxValue = 240;
        _reminderSpin.Properties.IsFloatValue = false;
        _reminderSpin.EditValue = existing?.ReminderMinutesBefore ?? 30;
        _reminderSpin.Enabled = _customReminderCheck.Checked;
        DesignSystem.StyleInput(_reminderSpin);

        _customReminderCheck.CheckedChanged += (_, _) => _reminderSpin.Enabled = _customReminderCheck.Checked;

        reminderPanel.Controls.Add(_reminderSpin);
        reminderPanel.Controls.Add(_customReminderCheck);

        _errorLabel = new LabelControl
        {
            Dock = DockStyle.Top,
            AutoSizeMode = LabelAutoSizeMode.Vertical,
            Visible = false,
            Padding = new Padding(0, 4, 0, 6)
        };
        _errorLabel.Appearance.Font = ThemeTypography.Caption;
        _errorLabel.Appearance.ForeColor = ThemePalette.CriticalFore;
        _errorLabel.Appearance.Options.UseFont = true;
        _errorLabel.Appearance.Options.UseForeColor = true;

        var footer = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 44,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            BackColor = ThemePalette.PageBackground,
            Padding = new Padding(0, 6, 0, 0)
        };

        var saveBtn = new SimpleButton { Text = "Kaydet", Width = 110, AllowFocus = false };
        DesignSystem.StylePrimaryButton(saveBtn);
        saveBtn.Click += (_, _) => OnSave();

        var cancelBtn = new SimpleButton { Text = "İptal", Width = 90, Margin = new Padding(0, 0, 10, 0), AllowFocus = false };
        DesignSystem.StyleSecondaryButton(cancelBtn);
        cancelBtn.Click += (_, _) =>
        {
            DialogResult = DialogResult.Cancel;
            Close();
        };

        footer.Controls.Add(saveBtn);
        footer.Controls.Add(cancelBtn);

        body.Controls.Add(_errorLabel);
        body.Controls.Add(reminderPanel);
        body.Controls.Add(WrapField("Sınıf / Derslik", _classroomEdit));
        body.Controls.Add(timeRow);
        body.Controls.Add(WrapField("Gün", _dayCombo));
        body.Controls.Add(WrapField("Ders *", _courseCombo));
        body.Controls.Add(footer);

        Controls.Add(body);
        AcceptButton = saveBtn;
        CancelButton = cancelBtn;
    }

    private void OnSave()
    {
        if (_courseCombo.SelectedIndex < 0)
        {
            ShowError("Lütfen bir ders seçin.");
            return;
        }

        if (_endTimeEdit.TimeSpan <= _startTimeEdit.TimeSpan)
        {
            ShowError("Bitiş saati başlangıç saatinden sonra olmalıdır.");
            return;
        }

        if (_startTimeEdit.TimeSpan < TimeSpan.Zero || _endTimeEdit.TimeSpan >= TimeSpan.FromHours(24))
        {
            ShowError("Saat değerleri 00:00 ile 23:59 arasında olmalıdır.");
            return;
        }

        DialogResult = DialogResult.OK;
        Close();
    }

    private void ShowError(string message)
    {
        _errorLabel.Text = message;
        _errorLabel.Visible = true;
    }

    private static Panel WrapField(string labelText, Control input)
    {
        var wrapper = new Panel
        {
            Dock = DockStyle.Top,
            Height = 62,
            BackColor = ThemePalette.PageBackground,
            Padding = new Padding(0, 0, 0, 6)
        };

        var label = new LabelControl
        {
            Text = labelText,
            Dock = DockStyle.Top,
            AutoSizeMode = LabelAutoSizeMode.None,
            Height = 20
        };
        label.Appearance.Font = ThemeTypography.BodyStrong;
        label.Appearance.ForeColor = ThemePalette.TextPrimary;
        label.Appearance.Options.UseFont = true;
        label.Appearance.Options.UseForeColor = true;
        label.Appearance.TextOptions.HotkeyPrefix = HKeyPrefix.None;

        wrapper.Controls.Add(input);
        wrapper.Controls.Add(label);
        return wrapper;
    }
}
