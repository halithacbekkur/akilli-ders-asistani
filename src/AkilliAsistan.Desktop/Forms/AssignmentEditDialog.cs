using AkilliAsistan.Desktop.Theme;
using AkilliAsistan.Services.DTOs;
using DevExpress.Utils;
using DevExpress.XtraEditors;

namespace AkilliAsistan.Desktop.Forms;

/// <summary>
/// Derse bağlı veya genel ödev/görev ekleme/düzenleme diyaloğu.
/// </summary>
public sealed class AssignmentEditDialog : XtraForm
{
    private readonly IReadOnlyList<CourseSummaryDto> _courses;
    private readonly TextEdit _titleEdit;
    private readonly ComboBoxEdit _courseCombo;
    private readonly DateEdit _dateEdit;
    private readonly TimeSpanEdit _timeEdit;
    private readonly TextEdit _descEdit;
    private readonly CheckEdit _completedCheck;
    private readonly LabelControl _errorLabel;

    public string AssignmentTitle => _titleEdit.Text.Trim();
    public int? SelectedCourseId => _courseCombo.SelectedIndex > 0 ? _courses[_courseCombo.SelectedIndex - 1].Id : null;
    public DateTime DueDateTime => _dateEdit.DateTime.Date.Add(_timeEdit.TimeSpan);
    public string? Description => string.IsNullOrWhiteSpace(_descEdit.Text) ? null : _descEdit.Text.Trim();
    public bool IsCompleted => _completedCheck.Checked;

    public AssignmentEditDialog(IReadOnlyList<CourseSummaryDto> courses, AssignmentDto? existing = null)
    {
        _courses = courses;

        Text = existing is null ? "Yeni Ödev / Görev Ekle" : "Ödevi Düzenle";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(460, 420);
        Padding = new Padding(20);
        DesignSystem.StyleForm(this);

        var body = new Panel { Dock = DockStyle.Fill, BackColor = ThemePalette.PageBackground };

        _titleEdit = new TextEdit { Dock = DockStyle.Top, Text = existing?.Title ?? string.Empty };
        _titleEdit.Properties.NullValuePrompt = "Örn. NTP Dönem Projesi Raporu";
        _titleEdit.Properties.NullValuePromptShowForEmptyValue = true;
        DesignSystem.StyleInput(_titleEdit);

        _courseCombo = new ComboBoxEdit { Dock = DockStyle.Top };
        _courseCombo.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        _courseCombo.Properties.Items.Add("Genel Görev (Derse bağlı değil)");
        foreach (var c in courses) _courseCombo.Properties.Items.Add(c.Name);
        DesignSystem.StyleInput(_courseCombo);
        if (existing?.CourseId is int cid)
        {
            int idx = courses.ToList().FindIndex(c => c.Id == cid);
            _courseCombo.SelectedIndex = idx >= 0 ? idx + 1 : 0;
        }
        else _courseCombo.SelectedIndex = 0;

        _dateEdit = new DateEdit { Dock = DockStyle.Top };
        _dateEdit.DateTime = existing?.DueDate.Date ?? DateTime.Today.AddDays(3);
        _dateEdit.Properties.DisplayFormat.FormatString = "dd.MM.yyyy";
        _dateEdit.Properties.EditFormat.FormatString = "dd.MM.yyyy";
        DesignSystem.StyleInput(_dateEdit);

        _timeEdit = new TimeSpanEdit { Dock = DockStyle.Top };
        _timeEdit.Properties.AllowEditDays = false;
        _timeEdit.Properties.AllowEditSeconds = false;
        _timeEdit.Properties.MaskSettings.Set("mask", "HH:mm");
        _timeEdit.Properties.DisplayFormat.FormatString = @"hh\:mm";
        _timeEdit.Properties.EditFormat.FormatString = @"hh\:mm";
        _timeEdit.TimeSpan = existing is not null ? existing.DueDate.TimeOfDay : new TimeSpan(23, 59, 0);
        DesignSystem.StyleInput(_timeEdit);

        var dtRow = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 64,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = ThemePalette.PageBackground,
            Margin = Padding.Empty
        };
        dtRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58f));
        dtRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42f));
        dtRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

        var dWrap = WrapField("Son Teslim Tarihi *", _dateEdit);
        dWrap.Padding = new Padding(0, 0, 8, 6);
        var tWrap = WrapField("Saat *", _timeEdit);
        tWrap.Padding = new Padding(8, 0, 0, 6);
        dtRow.Controls.Add(dWrap, 0, 0);
        dtRow.Controls.Add(tWrap, 1, 0);

        _descEdit = new TextEdit { Dock = DockStyle.Top, Text = existing?.Description ?? string.Empty };
        _descEdit.Properties.NullValuePrompt = "İsteğe bağlı açıklama";
        _descEdit.Properties.NullValuePromptShowForEmptyValue = true;
        DesignSystem.StyleInput(_descEdit);

        _completedCheck = new CheckEdit
        {
            Text = "Tamamlandı olarak işaretle",
            Checked = existing?.IsCompleted ?? false,
            Dock = DockStyle.Top,
            Height = 30,
            Visible = existing is not null
        };
        _completedCheck.Properties.Appearance.Font = ThemeTypography.Body;
        _completedCheck.Properties.Appearance.ForeColor = ThemePalette.TextPrimary;
        _completedCheck.Properties.Appearance.Options.UseFont = true;
        _completedCheck.Properties.Appearance.Options.UseForeColor = true;

        _errorLabel = new LabelControl { Dock = DockStyle.Top, AutoSizeMode = LabelAutoSizeMode.Vertical, Visible = false };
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
        saveBtn.Click += (_, _) =>
        {
            if (string.IsNullOrWhiteSpace(AssignmentTitle))
            {
                _errorLabel.Text = "Başlık boş bırakılamaz.";
                _errorLabel.Visible = true;
                _titleEdit.Focus();
                return;
            }
            DialogResult = DialogResult.OK;
            Close();
        };

        var cancelBtn = new SimpleButton { Text = "İptal", Width = 90, Margin = new Padding(0, 0, 10, 0), AllowFocus = false };
        DesignSystem.StyleSecondaryButton(cancelBtn);
        cancelBtn.Click += (_, _) => { DialogResult = DialogResult.Cancel; Close(); };

        footer.Controls.Add(saveBtn);
        footer.Controls.Add(cancelBtn);

        body.Controls.Add(_errorLabel);
        body.Controls.Add(_completedCheck);
        body.Controls.Add(WrapField("Açıklama", _descEdit));
        body.Controls.Add(dtRow);
        body.Controls.Add(WrapField("Ders (Opsiyonel)", _courseCombo));
        body.Controls.Add(WrapField("Ödev / Görev Başlığı *", _titleEdit));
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
