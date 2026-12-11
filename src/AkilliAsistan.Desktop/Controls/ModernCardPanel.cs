using System.ComponentModel;
using System.Drawing.Drawing2D;
using AkilliAsistan.Desktop.Theme;

namespace AkilliAsistan.Desktop.Controls;

/// <summary>
/// Açık ve koyu temaya dinamik uyum sağlayan, anti-aliased 10px köşeli sade kart kapsayıcısı.
/// </summary>
public sealed class ModernCardPanel : Panel
{
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int CornerRadius { get; set; } = ThemeSpacing.CardCornerRadius;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool UseCalloutSurface { get; set; }

    public ModernCardPanel()
    {
        SetStyle(
            ControlStyles.UserPaint |
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw |
            ControlStyles.SupportsTransparentBackColor,
            true);

        Padding = new Padding(ThemeSpacing.CardPadding);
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

    protected override void OnPaint(PaintEventArgs e)
    {
        var p = ThemePalette.Current;
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        e.Graphics.Clear(p.PageBackground);

        var fill = UseCalloutSurface ? p.CalloutBack : p.Surface;
        var border = UseCalloutSurface ? p.CalloutBorder : p.Border;

        var rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
        using var path = CreateRoundedPath(rect, CornerRadius);
        using var fillBrush = new SolidBrush(fill);
        using var borderPen = new Pen(border, 1f);

        e.Graphics.FillPath(fillBrush, path);
        e.Graphics.DrawPath(borderPen, path);
    }

    internal static GraphicsPath CreateRoundedPath(RectangleF rect, float radius)
    {
        float d = radius * 2f;
        var path = new GraphicsPath();
        path.AddArc(rect.X, rect.Y, d, d, 180, 90);
        path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
        path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
        path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }
}
