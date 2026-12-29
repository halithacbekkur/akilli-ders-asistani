using System.Drawing.Drawing2D;
using AkilliAsistan.Desktop.Theme;
using DevExpress.Utils.Svg;

namespace AkilliAsistan.Desktop.Controls;

public enum CompactBadgeTone
{
    None,
    Safe,
    Warning,
    Critical,
    Info
}

public sealed record CompactListItem(
    string Title,
    string Subtitle,
    string? BadgeText = null,
    CompactBadgeTone Tone = CompactBadgeTone.None,
    bool UseDotIndicator = false);

/// <summary>
/// Yaklaşan Sınavlar ve Bildirimler için sade, rozetli kompakt liste kartı.
/// </summary>
public sealed class CompactListCardControl : Control
{
    private string _iconKey = "exams";
    private string _title = string.Empty;
    private string _linkText = "Tümünü Gör →";
    private IReadOnlyList<CompactListItem> _items = Array.Empty<CompactListItem>();
    private Rectangle _linkRect;

    public event EventHandler? ViewAllClicked;

    public CompactListCardControl()
    {
        SetStyle(
            ControlStyles.UserPaint |
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw,
            true);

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

    public void SetData(string iconKey, string title, IReadOnlyList<CompactListItem> items, string linkText = "Tümünü Gör →")
    {
        _iconKey = iconKey;
        _title = title;
        _items = items;
        _linkText = linkText;
        Invalidate();
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        Cursor = _linkRect.Contains(e.Location) ? Cursors.Hand : Cursors.Default;
        base.OnMouseMove(e);
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        if (_linkRect.Contains(e.Location))
        {
            ViewAllClicked?.Invoke(this, EventArgs.Empty);
        }
        base.OnMouseClick(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        var p = ThemePalette.Current;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(p.PageBackground);

        var cardRect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
        using (var path = ModernCardPanel.CreateRoundedPath(cardRect, ThemeSpacing.CardCornerRadius))
        using (var fill = new SolidBrush(p.Surface))
        using (var border = new Pen(p.Border, 1f))
        {
            g.FillPath(fill, path);
            g.DrawPath(border, path);
        }

        int pad = 16;

        var svg = SvgIcons.Get(_iconKey, p.Primary);
        using (var bmp = SvgBitmap.Create(svg).Render(new Size(18, 18), null))
        {
            g.DrawImage(bmp, pad, pad + 5, 18, 18);
        }

        TextRenderer.DrawText(
            g,
            _title,
            ThemeTypography.SectionTitle,
            new Rectangle(pad + 26, pad, Width - 150, 28),
            p.TextPrimary,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

        var linkSize = TextRenderer.MeasureText(_linkText, ThemeTypography.Caption);
        _linkRect = new Rectangle(Width - pad - linkSize.Width - 16, pad + 3, linkSize.Width + 16, 24);
        TextRenderer.DrawText(
            g,
            _linkText,
            ThemeTypography.Caption,
            _linkRect,
            p.Primary,
            TextFormatFlags.Right | TextFormatFlags.VerticalCenter);

        int y = pad + 42;
        if (_items.Count == 0)
        {
            TextRenderer.DrawText(
                g,
                "Gösterilecek kayıt bulunmuyor.",
                ThemeTypography.Caption,
                new Rectangle(pad, y + 6, Width - pad * 2, 22),
                p.TextMuted,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
            return;
        }

        int availH = Math.Max(60, Height - y - pad);
        int rowH = Math.Clamp(availH / Math.Max(_items.Count, 1), 56, 70);
        for (int i = 0; i < _items.Count; i++)
        {
            if (y + rowH > Height - 6)
            {
                break;
            }

            var item = _items[i];
            int midY = y + rowH / 2;

            if (item.UseDotIndicator)
            {
                Color dotColor = item.Tone == CompactBadgeTone.Info ? p.InfoFore : p.Primary;
                using var dotBrush = new SolidBrush(dotColor);
                g.FillEllipse(dotBrush, pad + 2, midY - 10, 7, 7);
            }
            else
            {
                Color barColor = item.Tone switch
                {
                    CompactBadgeTone.Critical => p.CriticalFore,
                    CompactBadgeTone.Warning => p.WarningFore,
                    CompactBadgeTone.Info => p.InfoFore,
                    _ => p.Primary
                };
                using var barPath = ModernCardPanel.CreateRoundedPath(new RectangleF(pad + 2, midY - 17, 3.5f, 34), 1.5f);
                using var barBrush = new SolidBrush(barColor);
                g.FillPath(barBrush, barPath);
            }

            int badgeReserve = string.IsNullOrEmpty(item.BadgeText) ? 0 : 118;
            int textX = pad + 16;
            int textW = Math.Max(60, Width - textX - badgeReserve - pad);

            TextRenderer.DrawText(
                g,
                item.Title,
                ThemeTypography.BodyStrong,
                new Rectangle(textX, midY - 21, textW, 22),
                p.TextPrimary,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);

            TextRenderer.DrawText(
                g,
                item.Subtitle,
                ThemeTypography.Caption,
                new Rectangle(textX, midY + 3, textW, 19),
                p.TextSecondary,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);

            if (!string.IsNullOrEmpty(item.BadgeText))
            {
                (Color bBack, Color bFore) = item.Tone switch
                {
                    CompactBadgeTone.Safe => (p.SafeBack, p.SafeFore),
                    CompactBadgeTone.Warning => (p.WarningBack, p.WarningFore),
                    CompactBadgeTone.Critical => (p.CriticalBack, p.CriticalFore),
                    CompactBadgeTone.Info => (p.InfoBack, p.InfoFore),
                    _ => (p.SurfaceSubtle, p.TextSecondary)
                };
                var bSize = TextRenderer.MeasureText(item.BadgeText, ThemeTypography.Caption);
                int pillW = Math.Min(116, bSize.Width + 16);
                DesignSystem.DrawPill(g, Width - pad - pillW, midY - 11, pillW, 22, item.BadgeText, bBack, bFore);
            }

            y += rowH;
        }
    }
}
