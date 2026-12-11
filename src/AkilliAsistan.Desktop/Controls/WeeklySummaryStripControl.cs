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
        int maxLessons = Math.Max(1, _days.Max(d => d.LessonCount));

        for (int i = 0; i < _days.Count; i++)
        {
            var day = _days[i];
            int x = pad + i * colW;
            int boxH = Math.Min(stripH, 108);
            int boxY = stripY + Math.Max(0, (stripH - boxH) / 2);
            var colRect = new Rectangle(x + 3, boxY, colW - 6, boxH);

            if (day.IsToday)
            {
                using var hlPath = ModernCardPanel.CreateRoundedPath(
                    new RectangleF(colRect.X, colRect.Y, colRect.Width, colRect.Height), 8f);
                using var hlBrush = new SolidBrush(p.PrimarySoft);
                g.FillPath(hlBrush, hlPath);
            }

            TextRenderer.DrawText(
                g,
                day.ShortDay,
                ThemeTypography.BodyStrong,
                new Rectangle(colRect.X, colRect.Y + 8, colRect.Width, 20),
                day.IsToday ? p.Primary : p.TextPrimary,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);

            TextRenderer.DrawText(
                g,
                day.DateLabel,
                ThemeTypography.Caption,
                new Rectangle(colRect.X, colRect.Y + 28, colRect.Width, 16),
                day.IsToday ? p.Primary : p.TextSecondary,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);

            // Ders sayısıyla orantılı yatay yoğunluk çubuğu
            int maxBarW = Math.Min(54, colRect.Width - 14);
            int trackX = colRect.X + (colRect.Width - maxBarW) / 2;
            int barY = colRect.Y + 56;

            using (var trackPath = ModernCardPanel.CreateRoundedPath(new RectangleF(trackX, barY, maxBarW, 8), 4f))
            using (var trackBrush = new SolidBrush(p.RingTrack))
            {
                g.FillPath(trackBrush, trackPath);
            }

            if (day.LessonCount > 0)
            {
                int filledW = Math.Max(10, (int)Math.Round(maxBarW * (day.LessonCount / (double)maxLessons)));
                using var barPath = ModernCardPanel.CreateRoundedPath(new RectangleF(trackX, barY, filledW, 8), 4f);
                using var barBrush = new SolidBrush(day.IsToday ? p.Primary : Color.FromArgb(185, p.Primary));
                g.FillPath(barBrush, barPath);
            }

            string countText = day.LessonCount > 0 ? $"{day.LessonCount} ders" : "—";
            TextRenderer.DrawText(
                g,
                countText,
                ThemeTypography.Caption,
                new Rectangle(colRect.X, colRect.Y + 72, colRect.Width, 20),
                day.LessonCount > 0 ? p.TextPrimary : p.TextMuted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
    }
}
