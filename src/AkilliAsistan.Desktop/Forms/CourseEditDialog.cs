using AkilliAsistan.Core.Exceptions;
using AkilliAsistan.Desktop.Theme;
using AkilliAsistan.Services.DTOs;
using DevExpress.Utils;
using DevExpress.XtraEditors;

namespace AkilliAsistan.Desktop.Forms;

/// <summary>
/// Yeni ders ekleme ve mevcut dersi güncelleme diyaloğu.
/// </summary>
public sealed class CourseEditDialog : XtraForm
{
    private readonly TextEdit _nameEdit;
    private readonly TextEdit _codeEdit;
    private readonly TextEdit _instructorEdit;
    private readonly SpinEdit _maxAbsenceSpin;
    private readonly SpinEdit _totalSessionsSpin;
    private readonly LabelControl _allowedPreviewLabel;
    private readonly LabelControl _errorLabel;

    public string CourseName => _nameEdit.Text.Trim();
    public string? CourseCode => string.IsNullOrWhiteSpace(_codeEdit.Text) ? null : _codeEdit.Text.Trim();
    public string? Instructor => string.IsNullOrWhiteSpace(_instructorEdit.Text) ? null : _instructorEdit.Text.Trim();
    public short MaxAbsencePercent => Convert.ToInt16(_maxAbsenceSpin.EditValue ?? 30);
    public short TotalSessions => Convert.ToInt16(_totalSessionsSpin.EditValue ?? 14);

    public CourseEditDialog(CourseSummaryDto? existing = null)
    {
        Text = existing is null ? "Yeni Ders Ekle" : "Dersi Düzenle";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(460, 440);
        Padding = new Padding(20);
        DesignSystem.StyleForm(this);

        var body = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = ThemePalette.PageBackground
        };

        _nameEdit = CreateTextEdit("Örn. Nesne Tabanlı Programlama", existing?.Name);
        _codeEdit = CreateTextEdit("Örn. YMH219 (opsiyonel)", existing?.Code);
        _instructorEdit = CreateTextEdit("Örn. Dr. Öğr. Üyesi ... (opsiyonel)", existing?.Instructor);

        _maxAbsenceSpin = new SpinEdit { Dock = DockStyle.Top };
        _maxAbsenceSpin.Properties.MinValue = 0;
        _maxAbsenceSpin.Properties.MaxValue = 100;
        _maxAbsenceSpin.Properties.IsFloatValue = false;
        _maxAbsenceSpin.EditValue = existing?.MaxAbsencePercent ?? 30;
        DesignSystem.StyleInput(_maxAbsenceSpin);

        _totalSessionsSpin = new SpinEdit { Dock = DockStyle.Top };
        _totalSessionsSpin.Properties.MinValue = 1;
        _totalSessionsSpin.Properties.MaxValue = 60;
        _totalSessionsSpin.Properties.IsFloatValue = false;
        _totalSessionsSpin.EditValue = existing?.TotalSessions ?? 14;
        DesignSystem.StyleInput(_totalSessionsSpin);

        var splitRow = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 64,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = ThemePalette.PageBackground,
            Margin = Padding.Empty
        };
        splitRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
        splitRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
        splitRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

        var leftSpinWrap = WrapField("Devamsızlık Sınırı (%)", _maxAbsenceSpin);
        leftSpinWrap.Padding = new Padding(0, 0, 8, 6);
        var rightSpinWrap = WrapField("Dönem Toplam Oturum", _totalSessionsSpin);
        rightSpinWrap.Padding = new Padding(8, 0, 0, 6);

        splitRow.Controls.Add(leftSpinWrap, 0, 0);
        splitRow.Controls.Add(rightSpinWrap, 1, 0);

        _allowedPreviewLabel = new LabelControl
        {
            Dock = DockStyle.Top,
            AutoSizeMode = LabelAutoSizeMode.None,
            Height = 28,
            Padding = new Padding(0, 4, 0, 0)
        };
        _allowedPreviewLabel.Appearance.Font = ThemeTypography.BodyStrong;
        _allowedPreviewLabel.Appearance.ForeColor = ThemePalette.Primary;
        _allowedPreviewLabel.Appearance.Options.UseFont = true;
        _allowedPreviewLabel.Appearance.Options.UseForeColor = true;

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

        var saveButton = new SimpleButton { Text = "Kaydet", Width = 110, AllowFocus = false };
        DesignSystem.StylePrimaryButton(saveButton);
        saveButton.Click += (_, _) => OnSaveClicked();

        var cancelButton = new SimpleButton { Text = "İptal", Width = 92, Margin = new Padding(0, 0, 10, 0), AllowFocus = false };
        DesignSystem.StyleSecondaryButton(cancelButton);
        cancelButton.Click += (_, _) =>
        {
            DialogResult = DialogResult.Cancel;
            Close();
        };

        footer.Controls.Add(saveButton);
        footer.Controls.Add(cancelButton);

        body.Controls.Add(_errorLabel);
        body.Controls.Add(_allowedPreviewLabel);
        body.Controls.Add(splitRow);
        body.Controls.Add(WrapField("Öğretim Elemanı", _instructorEdit));
        body.Controls.Add(WrapField("Ders Kodu", _codeEdit));
        body.Controls.Add(WrapField("Ders Adı *", _nameEdit));
        body.Controls.Add(footer);

        Controls.Add(body);

        _maxAbsenceSpin.EditValueChanged += (_, _) => UpdateAllowedPreview();
        _totalSessionsSpin.EditValueChanged += (_, _) => UpdateAllowedPreview();
        UpdateAllowedPreview();

        AcceptButton = saveButton;
        CancelButton = cancelButton;
    }

    private void UpdateAllowedPreview()
    {
        int allowed = (int)Math.Floor(TotalSessions * (MaxAbsencePercent / 100.0));
        _allowedPreviewLabel.Text = $"İzin verilen devamsızlık hakkı: {allowed} oturum";
    }

    private void OnSaveClicked()
    {
        if (string.IsNullOrWhiteSpace(CourseName))
        {
            _errorLabel.Text = "Ders adı boş bırakılamaz.";
            _errorLabel.Visible = true;
            _nameEdit.Focus();
            return;
        }

        DialogResult = DialogResult.OK;
        Close();
    }

    private static TextEdit CreateTextEdit(string placeholder, string? value)
    {
        var edit = new TextEdit { Dock = DockStyle.Top, Text = value ?? string.Empty };
        edit.Properties.NullValuePrompt = placeholder;
        edit.Properties.NullValuePromptShowForEmptyValue = true;
        DesignSystem.StyleInput(edit);
        return edit;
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
        label.Appearance.Font = ThemeTypography.Caption;
        label.Appearance.ForeColor = ThemePalette.TextSecondary;
        label.Appearance.Options.UseFont = true;
        label.Appearance.Options.UseForeColor = true;
        label.Appearance.TextOptions.HotkeyPrefix = HKeyPrefix.None;

        wrapper.Controls.Add(input);
        wrapper.Controls.Add(label);
        return wrapper;
    }
}
