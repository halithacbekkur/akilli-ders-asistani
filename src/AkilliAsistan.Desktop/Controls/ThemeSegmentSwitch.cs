using System.Drawing.Drawing2D;
using AkilliAsistan.Desktop.Theme;
using DevExpress.Utils.Svg;

namespace AkilliAsistan.Desktop.Controls;

/// <summary>
/// Güneş (Açık Tema) ve Ay (Koyu Tema) ikonlarını yan yana gösteren, anti-aliased ikili segment tema değiştirici.
/// </summary>
public sealed class ThemeSegmentSwitch : Control
{
    private readonly ToolTip _toolTip = new();
    private bool _hovered;
    private bool _hoverRightHalf;

    public ThemeSegmentSwitch()
    {
        SetStyle(
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.UserPaint |
            ControlStyles.ResizeRedraw,
            true);

        Size = new Size(66, 32);
        Cursor = Cursors.Hand;
        TabStop = false;

        UpdateToolTip();
        ThemePalette.ThemeChanged += OnThemeChanged;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            ThemePalette.ThemeChanged -= OnThemeChanged;
            _toolTip.Dispose();
        }
        base.Dispose(disposing);
    }

    private void OnThemeChanged(object? sender, EventArgs e)
    {
        UpdateToolTip();
        Invalidate();
    }

    private void UpdateToolTip()
    {
        string tip = ThemePalette.CurrentMode == AppThemeMode.Dark
            ? "Açık temaya geç"
            : "Koyu temaya geç";
        _toolTip.SetToolTip(this, tip);
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        _hovered = true;
        Invalidate();
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        bool right = e.X >= Width / 2;
        if (right != _hoverRightHalf)
        {
            _hoverRightHalf = right;
            Invalidate();
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hovered = false;
        Invalidate();
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        if (e.Button != MouseButtons.Left)
        {
            return;
        }

        ThemePalette.ToggleMode();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Color outerBg = GetEffectiveParentBackColor();
        using (var clearBrush = new SolidBrush(outerBg))
        {
            g.FillRectangle(clearBrush, 0, 0, Width, Height);
        }

        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;

        bool isDark = ThemePalette.CurrentMode == AppThemeMode.Dark;

        // Dış kapsül
        var trackRect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
        Color trackFill = isDark
            ? ColorTranslator.FromHtml("#1B1F25")
            : ColorTranslator.FromHtml("#E2E8F0");
        Color trackBorder = isDark
            ? (_hovered ? ColorTranslator.FromHtml("#3A414D") : ColorTranslator.FromHtml("#2C313A"))
            : (_hovered ? ColorTranslator.FromHtml("#94A3B8") : ColorTranslator.FromHtml("#CBD5E1"));

        using (var trackPath = ModernCardPanel.CreateRoundedPath(trackRect, 9f))
        using (var trackBrush = new SolidBrush(trackFill))
        using (var trackPen = new Pen(trackBorder, 1f))
        {
            g.FillPath(trackBrush, trackPath);
            g.DrawPath(trackPen, trackPath);
        }

        // Sol (Güneş) ve Sağ (Ay) segment kutuları
        const float pad = 3f;
        const float gap = 2f;
        float segW = (Width - pad * 2f - gap) / 2f;
        float segH = Height - pad * 2f;
        var sunRect = new RectangleF(pad, pad, segW, segH);
        var moonRect = new RectangleF(pad + segW + gap, pad, segW, segH);

        // Pasif segmente hafif hover dolgusu
        if (_hovered)
        {
            bool hoveringInactive = (isDark && !_hoverRightHalf) || (!isDark && _hoverRightHalf);
            if (hoveringInactive)
            {
                var hoverRect = isDark ? sunRect : moonRect;
                Color hoverTint = isDark
                    ? Color.FromArgb(20, 255, 255, 255)
                    : Color.FromArgb(22, 15, 23, 42);
                using var hoverPath = ModernCardPanel.CreateRoundedPath(hoverRect, 6f);
                using var hoverBrush = new SolidBrush(hoverTint);
                g.FillPath(hoverBrush, hoverPath);
            }
        }

        // Aktif segment hapı
        var activeRect = isDark ? moonRect : sunRect;
        using (var activePath = ModernCardPanel.CreateRoundedPath(activeRect, 6f))
        {
            if (isDark)
            {
                using var activeFill = new LinearGradientBrush(
                    activeRect,
                    ColorTranslator.FromHtml("#12887E"),
                    ColorTranslator.FromHtml("#0D6F67"),
                    LinearGradientMode.Vertical);
                g.FillPath(activeFill, activePath);

                using var activeBorder = new Pen(ColorTranslator.FromHtml("#1AA397"), 1f);
                g.DrawPath(activeBorder, activePath);
            }
            else
            {
                using var activeFill = new SolidBrush(Color.White);
                g.FillPath(activeFill, activePath);

                using var activeBorder = new Pen(Color.FromArgb(115, 148, 163, 184), 1f);
                g.DrawPath(activeBorder, activePath);
            }
        }

        // İkon renkleri (Açık temada ay ikonu net koyu/siyah #1E293B)
        Color sunColor = isDark
            ? (_hovered && !_hoverRightHalf ? Color.White : ColorTranslator.FromHtml("#CBD5E1"))
            : ColorTranslator.FromHtml("#0F766E");
        Color moonColor = isDark
            ? Color.White
            : (_hovered && _hoverRightHalf ? ColorTranslator.FromHtml("#0F172A") : ColorTranslator.FromHtml("#1E293B"));

        DrawCenteredSvg(g, "sun", sunColor, sunRect, 14);
        DrawCenteredSvg(g, "moon", moonColor, moonRect, 13);
    }

    private static void DrawCenteredSvg(Graphics g, string iconName, Color color, RectangleF bounds, int size)
    {
        var svg = SvgIcons.Get(iconName, color);
        using var bmp = SvgBitmap.Create(svg).Render(new Size(size, size), null);
        float x = bounds.X + (bounds.Width - size) / 2f;
        float y = bounds.Y + (bounds.Height - size) / 2f;
        g.DrawImage(bmp, x, y, size, size);
    }

    private Color GetEffectiveParentBackColor()
    {
        Control? cursor = Parent;
        while (cursor is not null)
        {
            if (cursor is ModernCardPanel)
            {
                return ThemePalette.Surface;
            }

            if (cursor.BackColor != Color.Transparent && cursor.BackColor.A == 255)
            {
                return cursor.BackColor;
            }

            cursor = cursor.Parent;
        }

        return ThemePalette.PageBackground;
    }
}
