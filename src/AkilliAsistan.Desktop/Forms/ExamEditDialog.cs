using AkilliAsistan.Desktop.Theme;
using AkilliAsistan.Services.DTOs;
using DevExpress.Utils;
using DevExpress.XtraEditors;

namespace AkilliAsistan.Desktop.Forms;

/// <summary>
/// Derse bağlı veya genel sınav ekleme/düzenleme diyaloğu.
/// </summary>
public sealed class ExamEditDialog : XtraForm
{
    private readonly IReadOnlyList<CourseSummaryDto> _courses;
    private readonly TextEdit _titleEdit;
    private readonly ComboBoxEdit _courseCombo;
    private readonly DateEdit _dateEdit;
    private readonly TimeSpanEdit _timeEdit;
    private readonly TextEdit _locationEdit;
    private readonly TextEdit _notesEdit;
    private readonly LabelControl _errorLabel;

    public string ExamTitle => _titleEdit.Text.Trim();
    public int? SelectedCourseId => _courseCombo.SelectedIndex > 0 ? _courses[_courseCombo.SelectedIndex - 1].Id : null;
    public DateTime ExamDateTime => _dateEdit.DateTime.Date.Add(_timeEdit.TimeSpan);
    public string? LocationText => string.IsNullOrWhiteSpace(_locationEdit.Text) ? null : _locationEdit.Text.Trim();
    public string? Notes => string.IsNullOrWhiteSpace(_notesEdit.Text) ? null : _notesEdit.Text.Trim();

    public ExamEditDialog(IReadOnlyList<CourseSummaryDto> courses, ExamDto? existing = null)
    {
        _courses = courses;

        Text = existing is null ? "Yeni Sınav Ekle" : "Sınavı Düzenle";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(460, 445);
        Padding = new Padding(20);
        DesignSystem.StyleForm(this);

        var body = new Panel { Dock = DockStyle.Fill, BackColor = ThemePalette.PageBackground };

        _titleEdit = new TextEdit { Dock = DockStyle.Top, Text = existing?.Title ?? string.Empty };
        _titleEdit.Properties.NullValuePrompt = "Örn. Nesne Tabanlı Programlama Finali";
        _titleEdit.Properties.NullValuePromptShowForEmptyValue = true;
        DesignSystem.StyleInput(_titleEdit);

        _courseCombo = new ComboBoxEdit { Dock = DockStyle.Top };
        _courseCombo.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        _courseCombo.Properties.Items.Add("Genel (Derse bağlı değil)");
        foreach (var c in courses)
        {
            _courseCombo.Properties.Items.Add(c.Name);
        }
        DesignSystem.StyleInput(_courseCombo);
        if (existing?.CourseId is int cid)
        {
            int idx = courses.ToList().FindIndex(c => c.Id == cid);
            _courseCombo.SelectedIndex = idx >= 0 ? idx + 1 : 0;
        }
        else
        {
            _courseCombo.SelectedIndex = 0;
        }

        _dateEdit = new DateEdit { Dock = DockStyle.Top };
        _dateEdit.DateTime = existing?.ExamDate.Date ?? DateTime.Today.AddDays(7);
        _dateEdit.Properties.DisplayFormat.FormatString = "dd.MM.yyyy";
        _dateEdit.Properties.EditFormat.FormatString = "dd.MM.yyyy";
        DesignSystem.StyleInput(_dateEdit);

        _timeEdit = new TimeSpanEdit { Dock = DockStyle.Top };
        _timeEdit.Properties.AllowEditDays = false;
        _timeEdit.Properties.AllowEditSeconds = false;
        _timeEdit.Properties.MaskSettings.Set("mask", "HH:mm");
        _timeEdit.Properties.DisplayFormat.FormatString = @"hh\:mm";
        _timeEdit.Properties.EditFormat.FormatString = @"hh\:mm";
        _timeEdit.TimeSpan = existing is not null ? existing.ExamDate.TimeOfDay : new TimeSpan(10, 0, 0);
        DesignSystem.StyleInput(_timeEdit);

        var dateTimeRow = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 64,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = ThemePalette.PageBackground,
            Margin = Padding.Empty
        };
        dateTimeRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58f));
        dateTimeRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42f));
        dateTimeRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

        var dWrap = WrapField("Tarih *", _dateEdit);
        dWrap.Padding = new Padding(0, 0, 8, 6);
        var tWrap = WrapField("Saat *", _timeEdit);
        tWrap.Padding = new Padding(8, 0, 0, 6);
        dateTimeRow.Controls.Add(dWrap, 0, 0);
        dateTimeRow.Controls.Add(tWrap, 1, 0);

        _locationEdit = new TextEdit { Dock = DockStyle.Top, Text = existing?.Location ?? string.Empty };
        _locationEdit.Properties.NullValuePrompt = "Örn. A Blok Amfi-1 (opsiyonel)";
        _locationEdit.Properties.NullValuePromptShowForEmptyValue = true;
        DesignSystem.StyleInput(_locationEdit);

        _notesEdit = new TextEdit { Dock = DockStyle.Top, Text = existing?.Notes ?? string.Empty };
        _notesEdit.Properties.NullValuePrompt = "Kapsanan konular veya hatırlatma notu";
        _notesEdit.Properties.NullValuePromptShowForEmptyValue = true;
        DesignSystem.StyleInput(_notesEdit);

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
        saveBtn.Click += (_, _) =>
        {
            if (string.IsNullOrWhiteSpace(ExamTitle))
            {
                _errorLabel.Text = "Sınav başlığı boş bırakılamaz.";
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
        body.Controls.Add(WrapField("Notlar", _notesEdit));
        body.Controls.Add(WrapField("Sınav Yeri", _locationEdit));
        body.Controls.Add(dateTimeRow);
        body.Controls.Add(WrapField("Ders (Opsiyonel)", _courseCombo));
        body.Controls.Add(WrapField("Sınav Başlığı *", _titleEdit));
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
