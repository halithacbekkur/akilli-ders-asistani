using System.Drawing.Drawing2D;
using System.Drawing.Text;
using AkilliAsistan.Desktop.Theme;

namespace AkilliAsistan.Desktop.Controls;

/// <summary>
/// Renkli durum noktalı, yuvarlatılmış Linear/Raycast tarzı risk filtre segmented kontrolü.
/// </summary>
public sealed class RiskFilterSegmentBar : Control
{
    private static readonly Font CountFont = new(ThemeTypography.Caption.FontFamily, 7.8f, FontStyle.Bold);

    private sealed class SegmentItem
    {
        public required string Key { get; init; }
        public required string Label { get; init; }
        public int Count { get; set; }
        public RectangleF Bounds { get; set; }
    }

    private readonly SegmentItem[] _items =
    {
        new() { Key = "all", Label = "Tümü" },
        new() { Key = "safe", Label = "Güvenli" },
        new() { Key = "warning", Label = "Son Sınır" },
        new() { Key = "exceeded", Label = "Sınır Aşıldı" }
    };

    private string _selectedKey = "all";
    private int _hoveredIndex = -1;

    public string SelectedKey => _selectedKey;

    public event EventHandler<string>? SelectionChanged;

    public RiskFilterSegmentBar()
    {
        SetStyle(
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.UserPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw,
            true);

        Height = 36;
        Cursor = Cursors.Hand;
        RecalculateLayout();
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

    private void OnThemeChanged(object? sender, EventArgs e)
    {
        BackColor = ThemePalette.PageBackground;
        Invalidate();
    }

    public void SetCounts(int total, int safe, int warningOrCritical, int exceeded)
    {
        _items[0].Count = total;
        _items[1].Count = safe;
        _items[2].Count = warningOrCritical;
        _items[3].Count = exceeded;
        RecalculateLayout();
        Invalidate();
    }

    private void RecalculateLayout()
    {
        const float outerPad = 4f;
        const float segGap = 3f;
        float x = outerPad;
        float segH = Math.Max(26f, Height - outerPad * 2f);

        foreach (var item in _items)
        {
            bool hasDot = item.Key != "all";
            var labelSize = TextRenderer.MeasureText(item.Label, ThemeTypography.Caption, Size.Empty, TextFormatFlags.NoPadding);
            var countSize = TextRenderer.MeasureText(item.Count.ToString(), CountFont, Size.Empty, TextFormatFlags.NoPadding);
            float pillW = Math.Max(20f, countSize.Width + 10f);
            float segW = 10f + (hasDot ? 13f : 0f) + labelSize.Width + 6f + pillW + 8f;

            item.Bounds = new RectangleF(x, outerPad, segW, segH);
            x += segW + segGap;
        }

        int totalW = (int)Math.Ceiling(x - segGap + outerPad);
        if (Width != totalW)
        {
            Width = totalW;
        }
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        RecalculateLayout();
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        int idx = HitTest(e.Location);
        if (idx != _hoveredIndex)
        {
            _hoveredIndex = idx;
            Invalidate();
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (_hoveredIndex != -1)
        {
            _hoveredIndex = -1;
            Invalidate();
        }
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left) return;

        int idx = HitTest(e.Location);
        if (idx >= 0 && !string.Equals(_items[idx].Key, _selectedKey, StringComparison.Ordinal))
        {
            _selectedKey = _items[idx].Key;
            Invalidate();
            SelectionChanged?.Invoke(this, _selectedKey);
        }
    }

    private int HitTest(Point pt)
    {
        for (int i = 0; i < _items.Length; i++)
        {
            if (_items[i].Bounds.Contains(pt))
            {
                return i;
            }
        }
        return -1;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        var p = ThemePalette.Current;
        bool isDark = ThemePalette.CurrentMode == AppThemeMode.Dark;

        g.Clear(p.PageBackground);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

        // Dış yuvarlatılmış çerçeve
        var outerRect = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
        using (var outerPath = ModernCardPanel.CreateRoundedPath(outerRect, 8f))
        using (var outerFill = new SolidBrush(p.SurfaceSubtle))
        using (var outerPen = new Pen(p.Border, 1f))
        {
            g.FillPath(outerFill, outerPath);
            g.DrawPath(outerPen, outerPath);
        }

        for (int i = 0; i < _items.Length; i++)
        {
            var item = _items[i];
            bool active = string.Equals(item.Key, _selectedKey, StringComparison.Ordinal);
            bool hovered = i == _hoveredIndex;
            bool muted = !active && item.Count == 0 && !hovered;

            var rect = item.Bounds;
            var (toneFg, toneBg) = GetToneColors(item.Key);

            // Aktif veya hover yuvarlatılmış segment zemini
            if (active)
            {
                Color activeFillColor = isDark ? p.Surface : p.Surface;
                Color activeBorderColor = isDark ? p.CalloutBorder : p.Border;

                if (!isDark)
                {
                    var shadowRect = new RectangleF(rect.X, rect.Y + 1f, rect.Width, rect.Height);
                    using var shPath = ModernCardPanel.CreateRoundedPath(shadowRect, 6f);
                    using var shBrush = new SolidBrush(Color.FromArgb(14, 15, 23, 42));
                    g.FillPath(shBrush, shPath);
                }

                using var segPath = ModernCardPanel.CreateRoundedPath(rect, 6f);
                using var segFill = new SolidBrush(activeFillColor);
                using var segPen = new Pen(activeBorderColor, 1f);
                g.FillPath(segFill, segPath);
                g.DrawPath(segPen, segPath);
            }
            else if (hovered)
            {
                using var hovPath = ModernCardPanel.CreateRoundedPath(rect, 6f);
                using var hovFill = new SolidBrush(p.SurfaceHover);
                g.FillPath(hovFill, hovPath);
            }

            float curX = rect.X + 10f;

            // Renkli durum noktası (Tümü hariç)
            if (item.Key != "all")
            {
                Color dotColor = muted ? Color.FromArgb(125, toneFg) : toneFg;
                float dotSize = 7f;
                float dotY = rect.Y + (rect.Height - dotSize) / 2f;
                using var dotBrush = new SolidBrush(dotColor);
                g.FillEllipse(dotBrush, curX, dotY, dotSize, dotSize);
                curX += 13f;
            }

            // Etiket metni
            Color labelColor = active
                ? p.TextPrimary
                : (hovered ? p.TextPrimary : (muted ? p.TextMuted : p.TextSecondary));
            Font labelFont = active ? ThemeTypography.Button : ThemeTypography.Caption;
            var labelSize = TextRenderer.MeasureText(item.Label, ThemeTypography.Caption, Size.Empty, TextFormatFlags.NoPadding);
            var labelRect = new Rectangle((int)curX, (int)rect.Y, labelSize.Width + 4, (int)rect.Height);
            TextRenderer.DrawText(
                g,
                item.Label,
                labelFont,
                labelRect,
                labelColor,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

            curX += labelSize.Width + 6f;

            // Sayı rozeti (aktifken durum renginde yumuşak hap)
            string countText = item.Count.ToString();
            var countSize = TextRenderer.MeasureText(countText, CountFont, Size.Empty, TextFormatFlags.NoPadding);
            float pillW = Math.Max(20f, countSize.Width + 10f);
            float pillH = 18f;
            var pillRect = new RectangleF(curX, rect.Y + (rect.Height - pillH) / 2f, pillW, pillH);

            if (active)
            {
                using var pillPath = ModernCardPanel.CreateRoundedPath(pillRect, pillH / 2f);
                using var pillFill = new SolidBrush(toneBg);
                g.FillPath(pillFill, pillPath);
            }

            Color countColor = active ? toneFg : (muted ? p.TextMuted : p.TextSecondary);
            TextRenderer.DrawText(
                g,
                countText,
                CountFont,
                Rectangle.Round(pillRect),
                countColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }
    }

    private static (Color Fg, Color Bg) GetToneColors(string key)
    {
        var p = ThemePalette.Current;
        bool isDark = ThemePalette.CurrentMode == AppThemeMode.Dark;
        return key switch
        {
            "safe" => isDark
                ? (ColorTranslator.FromHtml("#6EE7B7"), ColorTranslator.FromHtml("#143326"))
                : (ColorTranslator.FromHtml("#067647"), ColorTranslator.FromHtml("#E4F8F0")),
            "warning" => isDark
                ? (ColorTranslator.FromHtml("#FDBA74"), ColorTranslator.FromHtml("#3B2814"))
                : (ColorTranslator.FromHtml("#B54708"), ColorTranslator.FromHtml("#FEF3E2")),
            "exceeded" => isDark
                ? (ColorTranslator.FromHtml("#FCA5A5"), ColorTranslator.FromHtml("#3B1C1D"))
                : (ColorTranslator.FromHtml("#B42318"), ColorTranslator.FromHtml("#FDECEC")),
            _ => (p.Primary, p.PrimarySoft)
        };
    }
}
