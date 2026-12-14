using System.Drawing.Drawing2D;
using AkilliAsistan.Desktop.Theme;
using AkilliAsistan.Services.Implementations;
using DevExpress.Utils.Svg;

namespace AkilliAsistan.Desktop.Controls;

public sealed record TimelineLessonItem(
    int ScheduleSlotId,
    string StartTime,
    string CourseName,
    string Classroom,
    DailyLessonStatus Status);

/// <summary>
/// Dikey zaman çizelgesi (Timeline) biçiminde Bugünkü Ders Programı, tıklanabilir yoklama aksiyonu ve "Sonraki ders" şeridi.
/// </summary>
public sealed class DailyTimelineControl : Control
{
    private IReadOnlyList<TimelineLessonItem> _items = Array.Empty<TimelineLessonItem>();
    private string _calloutTitle = "Bugün için kalan ders bulunmuyor.";
    private string _calloutSubtitle = "Programını Haftalık Program sekmesinden düzenleyebilirsin.";
    private bool _showQuickAttendanceAction;
    private Rectangle _linkRect;
    private Rectangle _quickAttendanceBtnRect;
    private readonly List<(Rectangle Rect, TimelineLessonItem Item)> _pendingTargets = new();

    public event EventHandler? ViewAllClicked;
    public event EventHandler<TimelineLessonItem>? PendingAttendanceClicked;
    public event EventHandler? QuickAttendanceClicked;

    public DailyTimelineControl()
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

    public void SetData(IReadOnlyList<TimelineLessonItem> items, string calloutTitle, string calloutSubtitle, bool showQuickAttendanceAction = false)
    {
        _items = items;
        _calloutTitle = calloutTitle;
        _calloutSubtitle = calloutSubtitle;
        _showQuickAttendanceAction = showQuickAttendanceAction;
        Invalidate();
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        bool overInteractive = _linkRect.Contains(e.Location)
            || _quickAttendanceBtnRect.Contains(e.Location)
            || _pendingTargets.Any(t => t.Rect.Contains(e.Location));
        Cursor = overInteractive ? Cursors.Hand : Cursors.Default;
        base.OnMouseMove(e);
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        if (_linkRect.Contains(e.Location))
        {
            ViewAllClicked?.Invoke(this, EventArgs.Empty);
            return;
        }

        if (_quickAttendanceBtnRect.Contains(e.Location))
        {
            QuickAttendanceClicked?.Invoke(this, EventArgs.Empty);
            return;
        }

        foreach (var target in _pendingTargets)
        {
            if (target.Rect.Contains(e.Location))
            {
                PendingAttendanceClicked?.Invoke(this, target.Item);
                return;
            }
        }

        base.OnMouseClick(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        var p = ThemePalette.Current;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(p.PageBackground);
        _pendingTargets.Clear();

        var cardRect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
        using (var path = ModernCardPanel.CreateRoundedPath(cardRect, ThemeSpacing.CardCornerRadius))
        using (var fill = new SolidBrush(p.Surface))
        using (var border = new Pen(p.Border, 1f))
        {
            g.FillPath(fill, path);
            g.DrawPath(border, path);
        }

        int pad = 18;

        var headerIcon = SvgIcons.Get("schedule", p.Primary);
        using (var bmp = SvgBitmap.Create(headerIcon).Render(new Size(18, 18), null))
        {
            g.DrawImage(bmp, pad, pad + 5, 18, 18);
        }

        TextRenderer.DrawText(
            g,
            "Bugünkü Ders Programı",
            ThemeTypography.SectionTitle,
            new Rectangle(pad + 26, pad, Width - 180, 28),
            p.TextPrimary,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

        string linkText = "Tüm Program →";
        var linkSize = TextRenderer.MeasureText(linkText, ThemeTypography.Caption);
        _linkRect = new Rectangle(Width - pad - linkSize.Width - 16, pad + 3, linkSize.Width + 16, 24);
        TextRenderer.DrawText(
            g,
            linkText,
            ThemeTypography.Caption,
            _linkRect,
            p.Primary,
            TextFormatFlags.Right | TextFormatFlags.VerticalCenter);

        // Üstte "Sonraki ders" bilgi şeridi + sağda "Yoklama İşle" aksiyon butonu (Stitch)
        int calloutHeight = 56;
        int calloutY = pad + 38;
        var calloutRect = new RectangleF(pad, calloutY, Width - pad * 2, calloutHeight);
        using (var cPath = ModernCardPanel.CreateRoundedPath(calloutRect, 8f))
        using (var cFill = new SolidBrush(p.CalloutBack))
        using (var cBorder = new Pen(p.CalloutBorder, 1f))
        {
            g.FillPath(cFill, cPath);
            g.DrawPath(cBorder, cPath);
        }

        var clockSvg = SvgIcons.Get("clock", p.Primary);
        using (var clockBmp = SvgBitmap.Create(clockSvg).Render(new Size(18, 18), null))
        {
            g.DrawImage(clockBmp, pad + 14, calloutY + (calloutHeight - 18) / 2, 18, 18);
        }

        int calloutTextW;
        if (_showQuickAttendanceAction)
        {
            int btnW = 104;
            int btnH = 28;
            _quickAttendanceBtnRect = new Rectangle(Width - pad - btnW - 12, calloutY + (calloutHeight - btnH) / 2, btnW, btnH);
            bool isDark = ThemePalette.CurrentMode == AppThemeMode.Dark;
            Color btnTop = isDark ? ColorTranslator.FromHtml("#149689") : ColorTranslator.FromHtml("#0F847A");
            Color btnBottom = isDark ? ColorTranslator.FromHtml("#0D7A70") : ColorTranslator.FromHtml("#0B6B63");
            Color btnBorder = isDark ? ColorTranslator.FromHtml("#1BB2A3") : ColorTranslator.FromHtml("#0B665E");
            using (var btnPath = ModernCardPanel.CreateRoundedPath(_quickAttendanceBtnRect, 7f))
            using (var btnFill = new LinearGradientBrush(_quickAttendanceBtnRect, btnTop, btnBottom, LinearGradientMode.Vertical))
            using (var btnPen = new Pen(btnBorder, 1f))
            {
                g.FillPath(btnFill, btnPath);
                g.DrawPath(btnPen, btnPath);
            }
            TextRenderer.DrawText(
                g,
                "Yoklama İşle",
                ThemeTypography.Caption,
                _quickAttendanceBtnRect,
                Color.White,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);

            calloutTextW = Math.Max(80, _quickAttendanceBtnRect.X - (pad + 44) - 10);
        }
        else
        {
            _quickAttendanceBtnRect = Rectangle.Empty;
            calloutTextW = Math.Max(80, Width - pad * 2 - 56);
        }
        TextRenderer.DrawText(
            g,
            _calloutTitle,
            ThemeTypography.BodyStrong,
            new Rectangle(pad + 44, calloutY + 9, calloutTextW, 20),
            p.CalloutFore,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);

        TextRenderer.DrawText(
            g,
            _calloutSubtitle,
            ThemeTypography.Caption,
            new Rectangle(pad + 44, calloutY + 29, calloutTextW, 18),
            p.TextSecondary,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);

        int startY = calloutY + calloutHeight + 12;
        int availHeight = Math.Max(60, Height - startY - pad);
        int rowHeight = _items.Count > 0 ? Math.Clamp(availHeight / Math.Max(_items.Count, 1), 50, 64) : 52;
        int timelineX = pad + 64;

        if (_items.Count == 0)
        {
            TextRenderer.DrawText(
                g,
                "Bugün planlı ders oturumu bulunmuyor.",
                ThemeTypography.Body,
                new Rectangle(pad, startY + 8, Width - pad * 2, 28),
                p.TextSecondary,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
        }
        else
        {
            for (int i = 0; i < _items.Count; i++)
            {
                var item = _items[i];
                int rowY = startY + i * rowHeight;
                int midY = rowY + rowHeight / 2;

                if (i > 0)
                {
                    using var divPen = new Pen(p.Border, 1f);
                    g.DrawLine(divPen, pad, rowY, Width - pad, rowY);
                }

                Color timeColor = item.Status is DailyLessonStatus.UpcomingSoon or DailyLessonStatus.InProgress
                    ? p.Primary
                    : p.TextSecondary;

                TextRenderer.DrawText(
                    g,
                    item.StartTime,
                    ThemeTypography.BodyStrong,
                    new Rectangle(pad, midY - 11, 52, 22),
                    timeColor,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter);

                Color dotColor = item.Status switch
                {
                    DailyLessonStatus.Completed => p.SafeFore,
                    DailyLessonStatus.InProgress or DailyLessonStatus.UpcomingSoon => p.Primary,
                    DailyLessonStatus.PendingAttendance => p.WarningFore,
                    _ => p.TextMuted
                };
                using (var dotBrush = new SolidBrush(dotColor))
                {
                    g.FillEllipse(dotBrush, timelineX - 4f, midY - 4f, 8f, 8f);
                }

                string label = item.Status == DailyLessonStatus.PendingAttendance
                    ? "Yoklama Gir →"
                    : LessonStatusHelper.ToTurkishLabel(item.Status);

                (Color pillBack, Color pillFore) = item.Status switch
                {
                    DailyLessonStatus.Completed => (p.SafeBack, p.SafeFore),
                    DailyLessonStatus.InProgress or DailyLessonStatus.UpcomingSoon => (p.PrimarySoft, p.Primary),
                    DailyLessonStatus.PendingAttendance => (p.WarningBack, p.WarningFore),
                    _ => (p.InfoBack, p.InfoFore)
                };

                var pillTextSize = TextRenderer.MeasureText(label, ThemeTypography.Caption);
                int pillW = Math.Min(140, pillTextSize.Width + 18);
                int pillX = Width - pad - pillW;
                var pillRect = new Rectangle(pillX, midY - 12, pillW, 24);

                int infoX = timelineX + 18;
                int infoW = Math.Max(80, pillX - infoX - 10);

                TextRenderer.DrawText(
                    g,
                    item.CourseName,
                    ThemeTypography.BodyStrong,
                    new Rectangle(infoX, midY - 20, infoW, 21),
                    p.TextPrimary,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);

                TextRenderer.DrawText(
                    g,
                    item.Classroom,
                    ThemeTypography.Caption,
                    new Rectangle(infoX, midY + 1, infoW, 18),
                    p.TextSecondary,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);

                DesignSystem.DrawPill(g, pillRect.X, pillRect.Y, pillRect.Width, pillRect.Height, label, pillBack, pillFore);

                if (item.Status == DailyLessonStatus.PendingAttendance)
                {
                    _pendingTargets.Add((pillRect, item));
                }
            }
        }
    }
}
