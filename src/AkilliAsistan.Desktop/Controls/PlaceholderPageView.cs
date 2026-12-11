using AkilliAsistan.Desktop.Theme;
using DevExpress.XtraEditors;

namespace AkilliAsistan.Desktop.Controls;

/// <summary>
/// Aşama 5 ve 6'da geliştirilecek modüller için Açık/Koyu tema uyumlu yer tutucu ekran.
/// </summary>
public sealed class PlaceholderPageView : XtraUserControl
{
    private readonly TableLayoutPanel _container;
    private readonly LabelControl _heading;
    private readonly LabelControl _desc;

    public PlaceholderPageView(string title, string description)
    {
        Dock = DockStyle.Fill;
        Padding = new Padding(ThemeSpacing.OuterMargin);

        var card = new ModernCardPanel { Dock = DockStyle.Fill };

        _container = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 120,
            ColumnCount = 1,
            RowCount = 2
        };
        _container.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        _container.RowStyles.Add(new RowStyle(SizeType.Absolute, 32f));
        _container.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

        _heading = new LabelControl
        {
            Text = title,
            Dock = DockStyle.Fill,
            AutoSizeMode = LabelAutoSizeMode.None
        };
        _heading.Appearance.Font = ThemeTypography.SectionTitle;
        _heading.Appearance.Options.UseFont = true;
        _heading.Appearance.Options.UseForeColor = true;

        _desc = new LabelControl
        {
            Text = description,
            Dock = DockStyle.Fill,
            AutoSizeMode = LabelAutoSizeMode.Vertical
        };
        _desc.Appearance.Font = ThemeTypography.Body;
        _desc.Appearance.Options.UseFont = true;
        _desc.Appearance.Options.UseForeColor = true;

        _container.Controls.Add(_heading, 0, 0);
        _container.Controls.Add(_desc, 0, 1);

        card.Controls.Add(_container);
        Controls.Add(card);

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
        _container.BackColor = p.Surface;
        _heading.Appearance.ForeColor = p.TextPrimary;
        _desc.Appearance.ForeColor = p.TextSecondary;
    }
}
