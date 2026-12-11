using AkilliAsistan.Desktop.Theme;
using DevExpress.XtraEditors;

namespace AkilliAsistan.Desktop.Controls;

/// <summary>
/// Merkezi Design System kurallarına uygun, tek çerçeveli sade KPI özet kartı.
/// </summary>
public sealed class KpiCardControl : XtraUserControl
{
    private readonly ModernCardPanel _card;
    private readonly LabelControl _titleLabel;
    private readonly LabelControl _valueLabel;
    private readonly LabelControl _subtitleLabel;

    public KpiCardControl()
    {
        BackColor = ThemePalette.PageBackground;
        Margin = Padding.Empty;
        Padding = Padding.Empty;

        _card = new ModernCardPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(ThemeSpacing.CardPadding, 14, ThemeSpacing.CardPadding, 14)
        };

        var stack = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            BackColor = ThemePalette.Surface,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        stack.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        stack.RowStyles.Add(new RowStyle(SizeType.Absolute, 20f));
        stack.RowStyles.Add(new RowStyle(SizeType.Absolute, 42f));
        stack.RowStyles.Add(new RowStyle(SizeType.Absolute, 22f));

        _titleLabel = new LabelControl
        {
            Dock = DockStyle.Fill,
            AutoSizeMode = LabelAutoSizeMode.None
        };
        _titleLabel.Appearance.Font = ThemeTypography.Caption;
        _titleLabel.Appearance.ForeColor = ThemePalette.TextSecondary;
        _titleLabel.Appearance.Options.UseFont = true;
        _titleLabel.Appearance.Options.UseForeColor = true;
        _titleLabel.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;

        _valueLabel = new LabelControl
        {
            Dock = DockStyle.Fill,
            AutoSizeMode = LabelAutoSizeMode.None
        };
        _valueLabel.Appearance.Font = ThemeTypography.KpiValue;
        _valueLabel.Appearance.ForeColor = ThemePalette.TextPrimary;
        _valueLabel.Appearance.Options.UseFont = true;
        _valueLabel.Appearance.Options.UseForeColor = true;
        _valueLabel.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;

        _subtitleLabel = new LabelControl
        {
            Dock = DockStyle.Fill,
            AutoSizeMode = LabelAutoSizeMode.None
        };
        _subtitleLabel.Appearance.Font = ThemeTypography.Caption;
        _subtitleLabel.Appearance.ForeColor = ThemePalette.TextMuted;
        _subtitleLabel.Appearance.Options.UseFont = true;
        _subtitleLabel.Appearance.Options.UseForeColor = true;
        _subtitleLabel.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;

        stack.Controls.Add(_titleLabel, 0, 0);
        stack.Controls.Add(_valueLabel, 0, 1);
        stack.Controls.Add(_subtitleLabel, 0, 2);

        _card.Controls.Add(stack);
        Controls.Add(_card);
    }

    public void SetData(string title, string value, string subtitle, Color? valueColor = null)
    {
        _titleLabel.Text = title;
        _valueLabel.Text = value;
        _subtitleLabel.Text = subtitle;
        _valueLabel.Appearance.ForeColor = valueColor ?? ThemePalette.TextPrimary;
    }
}
