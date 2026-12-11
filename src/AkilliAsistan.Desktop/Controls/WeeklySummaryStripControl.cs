using System.Drawing.Drawing2D;
using AkilliAsistan.Desktop.Theme;
using DevExpress.Utils.Svg;

namespace AkilliAsistan.Desktop.Controls;

public sealed record DaySummaryItem(
    string ShortDay,
    string DateLabel,
    int LessonCount,
    bool IsToday);

/// <summary>
/// 7 günlük Haftalık Program Özeti şerit kartı.
/// </summary>
public sealed class WeeklySummaryStripControl : Control
{
    private IReadOnlyList<DaySummaryItem> _days = Array.Empty<DaySummaryItem>();
    private string _rangeLabel = string.Empty;

    public WeeklySummaryStripControl()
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

    public void SetData(string rangeLabel, IReadOnlyList<DaySummaryItem> days)
    {
        _rangeLabel = rangeLabel;
        _days = days;
        Invalidate();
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

        int pad = 18;

        var chartSvg = SvgIcons.Get("chart", p.Primary);
        using (var bmp = SvgBitmap.Create(chartSvg).Render(new Size(18, 18), null))
        {
            g.DrawImage(bmp, pad, pad + 5, 18, 18);
        }

        TextRenderer.DrawText(
            g,
            "Haftalık Program Özeti",
            ThemeTypography.SectionTitle,
            new Rectangle(pad + 26, pad, Width - 220, 28),
            p.TextPrimary,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

        if (!string.IsNullOrEmpty(_rangeLabel))
        {
            var rangeSize = TextRenderer.MeasureText(_rangeLabel, ThemeTypography.Caption);
            int pillW = rangeSize.Width + 20;
            DesignSystem.DrawPill(g, Width - pad - pillW, pad + 2, pillW, 24, _rangeLabel, p.SurfaceSubtle, p.TextSecondary);
        }

        if (_days.Count == 0)
        {
            return;
        }

        int stripY = pad + 40;
        int stripH = Height - stripY - pad;
        int colW = (Width - pad * 2) / _days.Count;

        for (int i = 0; i < _days.Count; i++)
        {
            var day = _days[i];
            int x = pad + i * colW;
            var colRect = new Rectangle(x + 3, stripY, colW - 6, stripH);

            if (day.IsToday)
            {
                using var hlPath = ModernCardPanel.CreateRoundedPath(
                    new RectangleF(colRect.X, colRect.Y, colRect.Width, colRect.Height), 8f);
                using var hlBrush = new SolidBrush(p.PrimarySoft);
                g.FillPath(hlBrush, hlPath);
            }

            int contentTop = colRect.Y + Math.Max(8, (colRect.Height - 92) / 2);

            TextRenderer.DrawText(
                g,
                day.ShortDay,
                ThemeTypography.BodyStrong,
                new Rectangle(colRect.X, contentTop, colRect.Width, 22),
                day.IsToday ? p.Primary : p.TextPrimary,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);

            TextRenderer.DrawText(
                g,
                day.DateLabel,
                ThemeTypography.Caption,
                new Rectangle(colRect.X, contentTop + 22, colRect.Width, 18),
                day.IsToday ? p.Primary : p.TextSecondary,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);

            // Yatay yoğunluk çubuğu
            int barW = Math.Min(42, colRect.Width - 16);
            int barX = colRect.X + (colRect.Width - barW) / 2;
            int barY = contentTop + 50;
            using (var barPath = ModernCardPanel.CreateRoundedPath(new RectangleF(barX, barY, barW, 8), 4f))
            using (var barBrush = new SolidBrush(day.LessonCount > 0
                ? (day.IsToday ? p.Primary : Color.FromArgb(180, p.Primary))
                : p.SurfaceHover))
            {
                g.FillPath(barBrush, barPath);
            }

            string countText = day.LessonCount > 0 ? $"{day.LessonCount} ders" : "—";
            TextRenderer.DrawText(
                g,
                countText,
                ThemeTypography.Caption,
                new Rectangle(colRect.X, contentTop + 66, colRect.Width, 20),
                day.LessonCount > 0 ? p.TextPrimary : p.TextMuted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
    }
}
