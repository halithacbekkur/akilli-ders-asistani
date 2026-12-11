using AkilliAsistan.Desktop.Theme;
using DevExpress.XtraEditors;

namespace AkilliAsistan.Desktop.Controls;

/// <summary>
/// Aşama 5 ve 6'da geliştirilecek modüller için tutarlı yer tutucu ekran.
/// </summary>
public sealed class PlaceholderPageView : XtraUserControl
{
    public PlaceholderPageView(string title, string description)
    {
        Dock = DockStyle.Fill;
        BackColor = ThemePalette.PageBackground;
        Padding = new Padding(ThemeSpacing.OuterMargin);

        var card = new PanelControl { Dock = DockStyle.Fill };
        DesignSystem.StyleCard(card);

        var container = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 120,
            ColumnCount = 1,
            RowCount = 2,
            BackColor = ThemePalette.Surface
        };
        container.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        container.RowStyles.Add(new RowStyle(SizeType.Absolute, 32f));
        container.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

        var heading = new LabelControl
        {
            Text = title,
            Dock = DockStyle.Fill,
            AutoSizeMode = LabelAutoSizeMode.None
        };
        heading.Appearance.Font = ThemeTypography.SectionTitle;
        heading.Appearance.ForeColor = ThemePalette.TextPrimary;
        heading.Appearance.Options.UseFont = true;
        heading.Appearance.Options.UseForeColor = true;

        var desc = new LabelControl
        {
            Text = description,
            Dock = DockStyle.Fill,
            AutoSizeMode = LabelAutoSizeMode.Vertical
        };
        desc.Appearance.Font = ThemeTypography.Body;
        desc.Appearance.ForeColor = ThemePalette.TextSecondary;
        desc.Appearance.Options.UseFont = true;
        desc.Appearance.Options.UseForeColor = true;

        container.Controls.Add(heading, 0, 0);
        container.Controls.Add(desc, 0, 1);

        card.Controls.Add(container);
        Controls.Add(card);
    }
}
