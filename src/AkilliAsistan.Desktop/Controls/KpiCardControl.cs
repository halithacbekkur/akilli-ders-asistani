using System.Drawing.Drawing2D;
using AkilliAsistan.Desktop.Theme;
using DevExpress.Utils.Svg;

namespace AkilliAsistan.Desktop.Controls;

/// <summary>
/// İkonlu veya dairesel devam halkalı (donut) modern KPI kartı.
/// </summary>
public sealed class KpiCardControl : Control
{
    private string _iconKey = "schedule";
    private string _valueText = "0";
    private string _labelText = string.Empty;
    private bool _isRingMode;
    private double _ringPercent;
    private bool _hovered;

    public event EventHandler? CardClicked;

    public KpiCardControl()
    {
        SetStyle(
            ControlStyles.UserPaint |
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw,
            true);

        Cursor = Cursors.Hand;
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

    private void OnThemeChanged(object? sender, EventArgs e) => Invalidate();

    public void SetIconKpi(string iconKey, string valueText, string labelText)
    {
        _isRingMode = false;
        _iconKey = iconKey;
        _valueText = valueText;
        _labelText = labelText;
        Invalidate();
    }

    public void SetRingKpi(double percent, string labelText)
    {
        _isRingMode = true;
        _ringPercent = Math.Clamp(percent, 0, 100);
        _valueText = $"%{Math.Round(_ringPercent)}";
        _labelText = labelText;
        Invalidate();
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        _hovered = true;
        Invalidate();
        base.OnMouseEnter(e);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        _hovered = false;
        Invalidate();
        base.OnMouseLeave(e);
    }

    protected override void OnClick(EventArgs e)
    {
        base.OnClick(e);
        CardClicked?.Invoke(this, EventArgs.Empty);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        var p = ThemePalette.Current;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(p.PageBackground);

        var cardRect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
        using (var path = ModernCardPanel.CreateRoundedPath(cardRect, ThemeSpacing.CardCornerRadius))
        using (var fill = new SolidBrush(_hovered ? p.SurfaceSubtle : p.Surface))
        using (var border = new Pen(_hovered ? p.Primary : p.Border, 1f))
        {
            g.FillPath(fill, path);
            g.DrawPath(border, path);
        }

        int leftPad = 16;
        int centerY = Height / 2;

        if (_isRingMode)
        {
            int ringSize = 48;
            var ringRect = new RectangleF(leftPad, centerY - ringSize / 2f, ringSize, ringSize);
            using var trackPen = new Pen(p.RingTrack, 5.5f);
            using var progPen = new Pen(p.RingProgress, 5.5f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
            g.DrawEllipse(trackPen, ringRect);
            float sweep = (float)(360.0 * (_ringPercent / 100.0));
            if (sweep > 0.5f)
            {
                g.DrawArc(progPen, ringRect, -90f, sweep);
            }
        }
        else
        {
            int boxSize = 44;
            var boxRect = new RectangleF(leftPad, centerY - boxSize / 2f, boxSize, boxSize);
            using var boxPath = ModernCardPanel.CreateRoundedPath(boxRect, 9f);
            using var boxBrush = new SolidBrush(p.PrimarySoft);
            g.FillPath(boxBrush, boxPath);

            var svg = SvgIcons.Get(_iconKey, p.Primary);
            using var bmp = SvgBitmap.Create(svg).Render(new Size(22, 22), null);
            g.DrawImage(bmp, leftPad + (boxSize - 22) / 2, centerY - 11, 22, 22);
        }

        int textX = leftPad + (_isRingMode ? 62 : 58);
        int rightArrowSpace = _isRingMode ? 12 : 34;
        int textWidth = Math.Max(40, Width - textX - rightArrowSpace);

        TextRenderer.DrawText(
            g,
            _valueText,
            ThemeTypography.KpiValue,
            new Rectangle(textX, centerY - 30, textWidth, 40),
            p.TextPrimary,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);

        TextRenderer.DrawText(
            g,
            _labelText,
            ThemeTypography.Caption,
            new Rectangle(textX, centerY + 10, textWidth, 22),
            p.TextSecondary,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);

        if (!_isRingMode)
        {
            TextRenderer.DrawText(
                g,
                "→",
                ThemeTypography.SectionTitle,
                new Rectangle(Width - 32, centerY - 12, 20, 24),
                _hovered ? p.Primary : p.TextMuted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
    }
}
