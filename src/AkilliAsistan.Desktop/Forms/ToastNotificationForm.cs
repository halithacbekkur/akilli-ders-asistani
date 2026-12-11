using AkilliAsistan.Desktop.Theme;
using DevExpress.XtraEditors;

namespace AkilliAsistan.Desktop.Forms;

/// <summary>
/// Ders öncesi hatırlatmalar için ekranın sağ alt köşesinde açılan, 8 saniyede otomatik kapanan modern toast penceresi.
/// </summary>
public sealed class ToastNotificationForm : XtraForm
{
    private readonly System.Windows.Forms.Timer _autoCloseTimer;

    public ToastNotificationForm(string title, string body, int durationMs = 8000)
    {
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        TopMost = true;
        ShowInTaskbar = false;
        ClientSize = new Size(380, 108);
        BackColor = ThemePalette.Surface;

        var workArea = Screen.PrimaryScreen?.WorkingArea ?? new Rectangle(0, 0, 1280, 720);
        Location = new Point(workArea.Right - Width - 20, workArea.Bottom - Height - 20);

        var accent = new Panel
        {
            Dock = DockStyle.Left,
            Width = 5,
            BackColor = ThemePalette.Primary
        };

        var content = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = ThemePalette.Surface,
            Padding = new Padding(14, 12, 14, 12)
        };
        content.Paint += (_, e) =>
        {
            using var pen = new Pen(ThemePalette.Border, 1f);
            e.Graphics.DrawRectangle(pen, 0, 0, content.Width - 1, content.Height - 1);
        };

        var closeBtn = new LabelControl
        {
            Text = "×",
            Dock = DockStyle.Right,
            AutoSizeMode = LabelAutoSizeMode.None,
            Width = 22,
            Cursor = Cursors.Hand
        };
        closeBtn.Appearance.Font = ThemeTypography.SectionTitle;
        closeBtn.Appearance.ForeColor = ThemePalette.TextMuted;
        closeBtn.Appearance.Options.UseFont = true;
        closeBtn.Appearance.Options.UseForeColor = true;
        closeBtn.Click += (_, _) => Close();

        var topRow = new Panel { Dock = DockStyle.Top, Height = 24, BackColor = ThemePalette.Surface };
        var titleLabel = new LabelControl
        {
            Text = title,
            Dock = DockStyle.Fill,
            AutoSizeMode = LabelAutoSizeMode.None
        };
        titleLabel.Appearance.Font = ThemeTypography.BodyStrong;
        titleLabel.Appearance.ForeColor = ThemePalette.Primary;
        titleLabel.Appearance.Options.UseFont = true;
        titleLabel.Appearance.Options.UseForeColor = true;

        topRow.Controls.Add(titleLabel);
        topRow.Controls.Add(closeBtn);

        var bodyLabel = new LabelControl
        {
            Text = body,
            Dock = DockStyle.Fill,
            AutoSizeMode = LabelAutoSizeMode.Vertical,
            Padding = new Padding(0, 6, 0, 0)
        };
        bodyLabel.Appearance.Font = ThemeTypography.Body;
        bodyLabel.Appearance.ForeColor = ThemePalette.TextPrimary;
        bodyLabel.Appearance.Options.UseFont = true;
        bodyLabel.Appearance.Options.UseForeColor = true;

        content.Controls.Add(bodyLabel);
        content.Controls.Add(topRow);
        Controls.Add(content);
        Controls.Add(accent);

        _autoCloseTimer = new System.Windows.Forms.Timer { Interval = durationMs };
        _autoCloseTimer.Tick += (_, _) =>
        {
            _autoCloseTimer.Stop();
            Close();
        };
        _autoCloseTimer.Start();
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _autoCloseTimer.Stop();
        _autoCloseTimer.Dispose();
        base.OnFormClosed(e);
    }
}
