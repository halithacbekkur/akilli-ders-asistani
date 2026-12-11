using System.Drawing.Drawing2D;
using AkilliAsistan.Core.Enums;
using AkilliAsistan.Desktop.Theme;
using DevExpress.Utils.Svg;

namespace AkilliAsistan.Desktop.Controls;

public sealed record AbsenceRiskItem(
    int CourseId,
    string CourseName,
    int AbsentCount,
    int MaxAllowedAbsences,
    int RemainingAbsences,
    AbsenceRiskLevel RiskLevel);

/// <summary>
/// Ders bazlı devamsızlık haklarını segmentli ilerleme çubuğu ve risk rozetleriyle gösteren kart.
/// </summary>
public sealed class AbsenceRiskCardControl : Control
{
    private IReadOnlyList<AbsenceRiskItem> _items = Array.Empty<AbsenceRiskItem>();
    private Rectangle _linkRect;

    public event EventHandler? ViewAllClicked;

    public AbsenceRiskCardControl()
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

    public void SetData(IReadOnlyList<AbsenceRiskItem> items)
    {
        _items = items;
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

        var icon = SvgIcons.Get("attendance", p.Primary);
        using (var bmp = SvgBitmap.Create(icon).Render(new Size(18, 18), null))
        {
            g.DrawImage(bmp, pad, pad + 5, 18, 18);
        }

        TextRenderer.DrawText(
            g,
            "Devamsızlık Riski",
            ThemeTypography.SectionTitle,
            new Rectangle(pad + 26, pad, Width - 160, 28),
            p.TextPrimary,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

        string linkText = "Detaylar →";
        var linkSize = TextRenderer.MeasureText(linkText, ThemeTypography.Caption);
        _linkRect = new Rectangle(Width - pad - linkSize.Width - 6, pad + 3, linkSize.Width + 6, 24);
        TextRenderer.DrawText(
            g,
            linkText,
            ThemeTypography.Caption,
            _linkRect,
            p.Primary,
            TextFormatFlags.Right | TextFormatFlags.VerticalCenter);

        int y = pad + 42;
        if (_items.Count == 0)
        {
            TextRenderer.DrawText(
                g,
                "Henüz ders kaydı bulunmuyor.",
                ThemeTypography.Caption,
                new Rectangle(pad, y + 6, Width - pad * 2, 22),
                p.TextMuted,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
            return;
        }

        int availH = Math.Max(60, Height - y - pad);
        int rowH = Math.Clamp(availH / Math.Max(_items.Count, 1), 50, 62);

        for (int i = 0; i < _items.Count; i++)
        {
            if (y + rowH > Height - 6)
            {
                break;
            }

            var item = _items[i];
            string riskLabel = DesignSystem.GetRiskLabel(item.RiskLevel);
            var (pillBack, pillFore) = DesignSystem.GetRiskColors(item.RiskLevel);

            var pillSize = TextRenderer.MeasureText(riskLabel, ThemeTypography.Caption);
            int pillW = Math.Min(92, pillSize.Width + 16);
            int pillX = Width - pad - pillW;

            string ratioText = $"{item.AbsentCount} / {item.MaxAllowedAbsences}";
            int ratioW = 46;
            int ratioX = pillX - ratioW - 6;

            int nameW = Math.Max(60, ratioX - pad - 6);
            TextRenderer.DrawText(
                g,
                item.CourseName,
                ThemeTypography.BodyStrong,
                new Rectangle(pad, y + 2, nameW, 22),
                p.TextPrimary,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);

            TextRenderer.DrawText(
                g,
                ratioText,
                ThemeTypography.Caption,
                new Rectangle(ratioX, y + 2, ratioW, 22),
                p.TextSecondary,
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter);

            DesignSystem.DrawPill(g, pillX, y + 2, pillW, 22, riskLabel, pillBack, pillFore);

            // Segmentli devamsızlık barı + kalan hak metni
            string remainText = item.RemainingAbsences < 0
                ? $"Sınır {Math.Abs(item.RemainingAbsences)} aşıldı"
                : (item.RemainingAbsences == 0 ? "Hak kalmadı" : $"{item.RemainingAbsences} hak kaldı");

            int remainW = 92;
            int barTotalW = Math.Max(60, Width - pad * 2 - remainW - 10);
            int barY = y + 31;
            int barH = 7;

            int totalSegments = Math.Clamp(item.MaxAllowedAbsences, 1, 10);
            int filledSegments = item.MaxAllowedAbsences > 0
                ? Math.Min(totalSegments, (int)Math.Round((double)item.AbsentCount / item.MaxAllowedAbsences * totalSegments))
                : (item.AbsentCount > 0 ? totalSegments : 0);

            int gap = 4;
            float segW = Math.Max(6f, (barTotalW - gap * (totalSegments - 1)) / (float)totalSegments);
            Color fillColor = item.RiskLevel switch
            {
                AbsenceRiskLevel.Exceeded or AbsenceRiskLevel.Critical => p.CriticalFore,
                AbsenceRiskLevel.Warning => p.WarningFore,
                _ => p.Primary
            };

            for (int s = 0; s < totalSegments; s++)
            {
                float sx = pad + s * (segW + gap);
                using var segPath = ModernCardPanel.CreateRoundedPath(new RectangleF(sx, barY, segW, barH), 3f);
                using var segBrush = new SolidBrush(s < filledSegments ? fillColor : p.RingTrack);
                g.FillPath(segBrush, segPath);
            }

            TextRenderer.DrawText(
                g,
                remainText,
                ThemeTypography.Caption,
                new Rectangle(Width - pad - remainW, barY - 5, remainW, 18),
                item.RemainingAbsences <= 0 ? p.CriticalFore : p.TextSecondary,
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter);

            y += rowH;
        }
    }
}
