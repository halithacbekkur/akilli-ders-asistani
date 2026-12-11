using AkilliAsistan.Core.Enums;
using AkilliAsistan.Desktop.Theme;
using AkilliAsistan.Services.DTOs;
using DevExpress.Utils;
using DevExpress.XtraEditors;

namespace AkilliAsistan.Desktop.Forms;

/// <summary>
/// Manuel yoklama ekleme veya mevcut yoklama kaydını düzeltme diyaloğu.
/// </summary>
public sealed class AttendanceEditDialog : XtraForm
{
    private readonly IReadOnlyList<CourseSummaryDto> _courses;
    private readonly ComboBoxEdit _courseCombo;
    private readonly DateEdit _dateEdit;
    private readonly ComboBoxEdit _statusCombo;
    private readonly TextEdit _noteEdit;

    private static readonly (AttendanceStatus Status, string Label)[] StatusOptions =
    {
        (AttendanceStatus.Attended, "Katıldım"),
        (AttendanceStatus.Absent, "Katılmadım (1 Devamsızlık)"),
        (AttendanceStatus.CancelledOrExempt, "İptal / Muaf (Sayılmasın)")
    };

    public int SelectedCourseId => _courses[_courseCombo.SelectedIndex].Id;
    public DateOnly SelectedDate => DateOnly.FromDateTime(_dateEdit.DateTime.Date);
    public AttendanceStatus SelectedStatus => StatusOptions[_statusCombo.SelectedIndex].Status;
    public string? Note => string.IsNullOrWhiteSpace(_noteEdit.Text) ? null : _noteEdit.Text.Trim();

    public AttendanceEditDialog(IReadOnlyList<CourseSummaryDto> courses, AttendanceRecordDto? existing = null)
    {
        _courses = courses;

        Text = existing is null ? "Manuel Yoklama Ekle" : "Yoklama Kaydını Düzenle";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(440, 360);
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
            _courseCombo.Enabled = false;
        }
        else if (courses.Count > 0)
        {
            _courseCombo.SelectedIndex = 0;
        }

        _dateEdit = new DateEdit { Dock = DockStyle.Top };
        _dateEdit.DateTime = existing is not null
            ? existing.SessionDate.ToDateTime(TimeOnly.MinValue)
            : DateTime.Today;
        _dateEdit.Properties.DisplayFormat.FormatString = "dd.MM.yyyy";
        _dateEdit.Properties.EditFormat.FormatString = "dd.MM.yyyy";
        if (existing is not null)
        {
            _dateEdit.Enabled = false;
        }
        DesignSystem.StyleInput(_dateEdit);

        _statusCombo = new ComboBoxEdit { Dock = DockStyle.Top };
        _statusCombo.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        foreach (var s in StatusOptions)
        {
            _statusCombo.Properties.Items.Add(s.Label);
        }
        DesignSystem.StyleInput(_statusCombo);
        var currentStatus = existing?.Status ?? AttendanceStatus.Attended;
        _statusCombo.SelectedIndex = Math.Max(0, Array.FindIndex(StatusOptions, s => s.Status == currentStatus));

        _noteEdit = new TextEdit { Dock = DockStyle.Top, Text = existing?.Note ?? string.Empty };
        _noteEdit.Properties.NullValuePrompt = "İsteğe bağlı not (ör. Sağlık raporu, ders iptali)";
        _noteEdit.Properties.NullValuePromptShowForEmptyValue = true;
        DesignSystem.StyleInput(_noteEdit);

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
        saveBtn.Click += (_, _) =>
        {
            if (_courseCombo.SelectedIndex < 0)
            {
                return;
            }
            DialogResult = DialogResult.OK;
            Close();
        };

        var cancelBtn = new SimpleButton { Text = "İptal", Width = 90, Margin = new Padding(0, 0, 10, 0), AllowFocus = false };
        DesignSystem.StyleSecondaryButton(cancelBtn);
        cancelBtn.Click += (_, _) =>
        {
            DialogResult = DialogResult.Cancel;
            Close();
        };

        footer.Controls.Add(saveBtn);
        footer.Controls.Add(cancelBtn);

        body.Controls.Add(WrapField("Not", _noteEdit));
        body.Controls.Add(WrapField("Yoklama Durumu *", _statusCombo));
        body.Controls.Add(WrapField("Tarih *", _dateEdit));
        body.Controls.Add(WrapField("Ders *", _courseCombo));
        body.Controls.Add(footer);

        Controls.Add(body);
        AcceptButton = saveBtn;
        CancelButton = cancelBtn;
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
