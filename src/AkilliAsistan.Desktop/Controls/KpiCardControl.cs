using System.Drawing.Drawing2D;
using AkilliAsistan.Desktop.Theme;
using AkilliAsistan.Services.Implementations;
using DevExpress.Utils.Svg;

namespace AkilliAsistan.Desktop.Controls;

public enum KpiCardTone
{
    Primary,
    NeutralInLight,
    Error
}

/// <summary>
/// İkonlu veya dairesel devam halkalı (donut) modern KPI kartı (Stitch koyu/açık tema).
/// </summary>
public sealed class KpiCardControl : Control
{
    private string _iconKey = "schedule";
    private string _valueText = "0";
    private string _labelText = string.Empty;
    private KpiCardTone _tone = KpiCardTone.Primary;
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

    public void SetIconKpi(string iconKey, string valueText, string labelText, KpiCardTone tone = KpiCardTone.Primary)
    {
        _isRingMode = false;
        _iconKey = iconKey;
        _valueText = valueText;
        _labelText = labelText;
        _tone = tone;
        Invalidate();
    }

    public void SetRingKpi(double percent, string labelText)
    {
        _isRingMode = true;
        _ringPercent = Math.Clamp(percent, 0, 100);
        _valueText = LessonStatusHelper.FormatAttendanceRatePercent(_ringPercent);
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

        bool isDark = ThemePalette.CurrentMode == AppThemeMode.Dark;
        bool ringLightHighlight = _isRingMode && !isDark;

        var cardRect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
        Color cardFillColor = ringLightHighlight
            ? p.PrimarySoft
            : (_hovered ? p.SurfaceSubtle : p.Surface);
        Color cardBorderColor = ringLightHighlight
            ? (_hovered ? p.Primary : p.CalloutBorder)
            : (_hovered ? p.Primary : p.Border);

        using (var path = ModernCardPanel.CreateRoundedPath(cardRect, ThemeSpacing.CardCornerRadius))
        using (var fill = new SolidBrush(cardFillColor))
        using (var border = new Pen(cardBorderColor, 1f))
        {
            g.FillPath(fill, path);
            g.DrawPath(border, path);
        }

        int leftPad = 16;
        int centerY = Height / 2;

        if (_isRingMode)
        {
            int ringSize = 40;
            var ringRect = new RectangleF(leftPad, centerY - ringSize / 2f, ringSize, ringSize);
            Color trackColor = ringLightHighlight ? p.Surface : p.RingTrack;
            using var trackPen = new Pen(trackColor, 4.5f);
            using var progPen = new Pen(p.RingProgress, 4.5f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
            g.DrawEllipse(trackPen, ringRect);
            float sweep = (float)(360.0 * (_ringPercent / 100.0));
            if (sweep > 0.5f)
            {
                g.DrawArc(progPen, ringRect, -90f, sweep);
            }
        }
        else
        {
            int boxSize = 40;
            var boxRect = new RectangleF(leftPad, centerY - boxSize / 2f, boxSize, boxSize);

            (Color tileBack, Color tileBorder, Color iconFore) = _tone switch
            {
                KpiCardTone.Error => (p.CriticalBack, Color.FromArgb(90, p.CriticalFore), p.CriticalFore),
                KpiCardTone.NeutralInLight when !isDark => (p.SurfaceSubtle, p.Border, p.TextSecondary),
                _ => (p.PrimarySoft, p.CalloutBorder, p.Primary)
            };

            using var boxPath = ModernCardPanel.CreateRoundedPath(boxRect, 8f);
            using var boxBrush = new SolidBrush(tileBack);
            using var boxPen = new Pen(tileBorder, 1f);
            g.FillPath(boxBrush, boxPath);
            g.DrawPath(boxPen, boxPath);

            var svg = SvgIcons.Get(_iconKey, iconFore);
            using var bmp = SvgBitmap.Create(svg).Render(new Size(20, 20), null);
            g.DrawImage(bmp, leftPad + (boxSize - 20) / 2, centerY - 10, 20, 20);
        }

        int textX = leftPad + 52;
        int rightArrowSpace = 34;
        int textWidth = Math.Max(40, Width - textX - rightArrowSpace);

        Color valueColor = _tone == KpiCardTone.Error && !_isRingMode
            ? p.CriticalFore
            : (ringLightHighlight ? p.Primary : p.TextPrimary);
        Color labelColor = ringLightHighlight ? Color.FromArgb(19, 78, 74) : p.TextSecondary;
        Color arrowColor = ringLightHighlight ? Color.FromArgb(19, 78, 74) : (_hovered ? p.Primary : p.TextMuted);

        TextRenderer.DrawText(
            g,
            _valueText,
            ThemeTypography.KpiValue,
            new Rectangle(textX, centerY - 31, textWidth, 44),
            valueColor,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);

        TextRenderer.DrawText(
            g,
            _labelText,
            ThemeTypography.Caption,
            new Rectangle(textX, centerY + 13, textWidth, 20),
            labelColor,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);

        TextRenderer.DrawText(
            g,
            "→",
            ThemeTypography.SectionTitle,
            new Rectangle(Width - 32, centerY - 12, 20, 24),
            arrowColor,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
    }
}
