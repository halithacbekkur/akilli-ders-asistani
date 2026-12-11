using AkilliAsistan.Core.Enums;
using AkilliAsistan.Desktop.Theme;
using DevExpress.XtraEditors;

namespace AkilliAsistan.Desktop.Forms;

/// <summary>
/// Ders bitiminde açılan etkileşimli "Derse gittin mi?" yoklama penceresi.
/// </summary>
public sealed class AttendancePromptDialog : XtraForm
{
    public AttendanceStatus? SelectedStatus { get; private set; }

    public AttendancePromptDialog(string title, string body)
    {
        Text = title;
        FormBorderStyle = FormBorderStyle.FixedToolWindow;
        StartPosition = FormStartPosition.Manual;
        TopMost = true;
        ShowInTaskbar = false;
        ClientSize = new Size(420, 178);
        Padding = new Padding(18);
        DesignSystem.StyleForm(this);

        // Ekranın sağ alt köşesine yerleştir
        var workArea = Screen.PrimaryScreen?.WorkingArea ?? new Rectangle(0, 0, 1280, 720);
        Location = new Point(workArea.Right - Width - 20, workArea.Bottom - Height - 20);

        var titleLabel = new LabelControl
        {
            Text = title,
            Dock = DockStyle.Top,
            AutoSizeMode = LabelAutoSizeMode.None,
            Height = 26
        };
        titleLabel.Appearance.Font = ThemeTypography.SectionTitle;
        titleLabel.Appearance.ForeColor = ThemePalette.Primary;
        titleLabel.Appearance.Options.UseFont = true;
        titleLabel.Appearance.Options.UseForeColor = true;

        var bodyLabel = new LabelControl
        {
            Text = body,
            Dock = DockStyle.Top,
            AutoSizeMode = LabelAutoSizeMode.Vertical,
            Padding = new Padding(0, 6, 0, 14)
        };
        bodyLabel.Appearance.Font = ThemeTypography.Body;
        bodyLabel.Appearance.ForeColor = ThemePalette.TextPrimary;
        bodyLabel.Appearance.Options.UseFont = true;
        bodyLabel.Appearance.Options.UseForeColor = true;

        var buttonsRow = new TableLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 38,
            ColumnCount = 4,
            RowCount = 1,
            BackColor = ThemePalette.PageBackground,
            Margin = Padding.Empty
        };
        buttonsRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 27f));
        buttonsRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 27f));
        buttonsRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25f));
        buttonsRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 21f));
        buttonsRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

        var attendedBtn = new SimpleButton { Text = "Katıldım", Dock = DockStyle.Fill, Margin = new Padding(0, 0, 6, 0), AllowFocus = false };
        DesignSystem.StylePrimaryButton(attendedBtn);
        attendedBtn.Click += (_, _) => Choose(AttendanceStatus.Attended);

        var absentBtn = new SimpleButton { Text = "Katılmadım", Dock = DockStyle.Fill, Margin = new Padding(0, 0, 6, 0), AllowFocus = false };
        DesignSystem.StyleSecondaryButton(absentBtn);
        absentBtn.Appearance.ForeColor = ThemePalette.CriticalFore;
        absentBtn.Appearance.Options.UseForeColor = true;
        absentBtn.Click += (_, _) => Choose(AttendanceStatus.Absent);

        var exemptBtn = new SimpleButton { Text = "İptal / Muaf", Dock = DockStyle.Fill, Margin = new Padding(0, 0, 6, 0), AllowFocus = false };
        DesignSystem.StyleSecondaryButton(exemptBtn);
        exemptBtn.Click += (_, _) => Choose(AttendanceStatus.CancelledOrExempt);

        var laterBtn = new SimpleButton { Text = "Sonra", Dock = DockStyle.Fill, Margin = Padding.Empty, AllowFocus = false };
        DesignSystem.StyleSecondaryButton(laterBtn);
        laterBtn.Click += (_, _) =>
        {
            SelectedStatus = null;
            DialogResult = DialogResult.Cancel;
            Close();
        };

        buttonsRow.Controls.Add(attendedBtn, 0, 0);
        buttonsRow.Controls.Add(absentBtn, 1, 0);
        buttonsRow.Controls.Add(exemptBtn, 2, 0);
        buttonsRow.Controls.Add(laterBtn, 3, 0);

        Controls.Add(bodyLabel);
        Controls.Add(titleLabel);
        Controls.Add(buttonsRow);
    }

    private void Choose(AttendanceStatus status)
    {
        SelectedStatus = status;
        DialogResult = DialogResult.OK;
        Close();
    }
}
