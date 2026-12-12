using System.Drawing.Drawing2D;
using AkilliAsistan.Core.Enums;
using AkilliAsistan.Desktop.Theme;
using AkilliAsistan.Services.DTOs;

namespace AkilliAsistan.Desktop.Controls;

/// <summary>
/// 7 günlük modern haftalık ders programı zaman ızgarası (08:00 - 20:00).
/// </summary>
public sealed class WeeklyScheduleGridControl : Control
{
    private const int StartHour = 8;
    private const int EndHour = 20;

    private IReadOnlyList<ScheduleSlotDto> _slots = Array.Empty<ScheduleSlotDto>();
    private readonly List<(RectangleF Rect, ScheduleSlotDto Slot)> _hitBoxes = new();

    public ScheduleSlotDto? SelectedSlot { get; private set; }
    public event EventHandler<ScheduleSlotDto?>? SelectionChanged;
    public event EventHandler<ScheduleSlotDto>? SlotDoubleClicked;

    private static readonly string[] DayNames = { "Pazartesi", "Salı", "Çarşamba", "Perşembe", "Cuma", "Cumartesi", "Pazar" };

    public WeeklyScheduleGridControl()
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

    public void SetSlots(IReadOnlyList<ScheduleSlotDto> slots)
    {
        _slots = slots;
        if (SelectedSlot is not null)
        {
            SelectedSlot = slots.FirstOrDefault(s => s.Id == SelectedSlot.Id);
        }
        Invalidate();
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        bool overSlot = _hitBoxes.Any(h => h.Rect.Contains(e.Location));
        Cursor = overSlot ? Cursors.Hand : Cursors.Default;
        base.OnMouseMove(e);
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        var hit = _hitBoxes.FirstOrDefault(h => h.Rect.Contains(e.Location));
        SelectedSlot = hit.Slot;
        SelectionChanged?.Invoke(this, SelectedSlot);
        Invalidate();
        base.OnMouseClick(e);
    }

    protected override void OnMouseDoubleClick(MouseEventArgs e)
    {
        var hit = _hitBoxes.FirstOrDefault(h => h.Rect.Contains(e.Location));
        if (hit.Slot is not null)
        {
            SelectedSlot = hit.Slot;
            SlotDoubleClicked?.Invoke(this, hit.Slot);
        }
        base.OnMouseDoubleClick(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        var p = ThemePalette.Current;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(p.Surface);
        _hitBoxes.Clear();

        int timeRailW = 58;
        int headerH = 38;
        int totalHours = EndHour - StartHour;
        float colW = (Width - timeRailW) / 7f;
        float hourH = Math.Max(28f, (Height - headerH - 8) / (float)totalHours);

        var todayIso = (IsoDayOfWeek)(DateTime.Now.DayOfWeek == DayOfWeek.Sunday ? 7 : (int)DateTime.Now.DayOfWeek);

        // Üst gün başlıkları ve dikey çizgiler
        using var gridPen = new Pen(p.Border, 1f);
        using var softGridPen = new Pen(Color.FromArgb(110, p.Border), 1f);

        g.DrawLine(gridPen, 0, headerH, Width, headerH);

        for (int d = 0; d < 7; d++)
        {
            float x = timeRailW + d * colW;
            var iso = (IsoDayOfWeek)(d + 1);
            bool isToday = iso == todayIso;

            if (isToday)
            {
                using var todayBg = new SolidBrush(Color.FromArgb(40, p.PrimarySoft));
                g.FillRectangle(todayBg, x, 0, colW, Height);
            }

            g.DrawLine(softGridPen, x, 0, x, Height);

            if (isToday)
            {
                int badgeW = 46;
                int dayW = Math.Max(40, (int)colW - badgeW - 14);
                TextRenderer.DrawText(
                    g,
                    DayNames[d],
                    ThemeTypography.BodyStrong,
                    new Rectangle((int)x + 8, 0, dayW, headerH),
                    p.TextPrimary,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);

                DesignSystem.DrawPill(
                    g,
                    (int)(x + colW - badgeW - 6),
                    (headerH - 20) / 2,
                    badgeW,
                    20,
                    "Bugün",
                    p.PrimarySoft,
                    p.Primary);
            }
            else
            {
                TextRenderer.DrawText(
                    g,
                    DayNames[d],
                    ThemeTypography.Caption,
                    new Rectangle((int)x, 0, (int)colW, headerH),
                    p.TextSecondary,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            }
        }

        // Yatay saat çizgileri
        for (int h = 0; h <= totalHours; h++)
        {
            float y = headerH + h * hourH;
            g.DrawLine(softGridPen, timeRailW, y, Width, y);

            if (h < totalHours)
            {
                TextRenderer.DrawText(
                    g,
                    $"{StartHour + h:00}:00",
                    ThemeTypography.Caption,
                    new Rectangle(4, (int)y - 8, timeRailW - 10, 18),
                    p.TextMuted,
                    TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
            }
        }

        // Ders blokları
        bool isDark = ThemePalette.CurrentMode == AppThemeMode.Dark;
        Color cardFillColor = isDark ? p.SurfaceHover : p.SurfaceSubtle;

        foreach (var slot in _slots)
        {
            int dayIndex = (int)slot.DayOfWeek - 1;
            if (dayIndex < 0 || dayIndex > 6)
            {
                continue;
            }

            double startOffset = Math.Clamp(slot.StartTime.Hour + slot.StartTime.Minute / 60.0 - StartHour, 0, totalHours);
            double endOffset = Math.Clamp(slot.EndTime.Hour + slot.EndTime.Minute / 60.0 - StartHour, startOffset + 0.5, totalHours);

            float bx = timeRailW + dayIndex * colW + 4f;
            float by = headerH + (float)(startOffset * hourH) + 2f;
            float bw = Math.Max(30f, colW - 8f);
            float bh = Math.Max(28f, (float)((endOffset - startOffset) * hourH) - 4f);

            var rect = new RectangleF(bx, by, bw, bh);
            bool isSelected = SelectedSlot?.Id == slot.Id;
            Color accentColor = ThemePalette.GetCourseAccentColor(slot.CourseId);

            using (var path = ModernCardPanel.CreateRoundedPath(rect, 7f))
            using (var fill = new SolidBrush(cardFillColor))
            using (var border = new Pen(isSelected ? p.Primary : p.Border, isSelected ? 1.8f : 1f))
            {
                g.FillPath(fill, path);
                g.DrawPath(border, path);
            }

            // Sol 3px ders vurgu şeridi
            using (var barPath = ModernCardPanel.CreateRoundedPath(new RectangleF(bx + 2, by + 4, 3f, bh - 8), 1.5f))
            using (var barBrush = new SolidBrush(accentColor))
            {
                g.FillPath(barBrush, barPath);
            }

            // Üst solda 6x6 renk noktası
            using (var dotBrush = new SolidBrush(accentColor))
            {
                g.FillEllipse(dotBrush, bx + 10, by + 9, 6f, 6f);
            }

            int tx = (int)bx + 20;
            int tw = Math.Max(20, (int)bw - 24);

            TextRenderer.DrawText(
                g,
                slot.CourseName,
                ThemeTypography.BodyStrong,
                new Rectangle(tx, (int)by + 4, tw, 18),
                p.TextPrimary,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);

            if (bh >= 40)
            {
                string sub = string.IsNullOrWhiteSpace(slot.Classroom)
                    ? $"{slot.StartTime:HH\\:mm}–{slot.EndTime:HH\\:mm}"
                    : $"{slot.StartTime:HH\\:mm} • {slot.Classroom}";

                TextRenderer.DrawText(
                    g,
                    sub,
                    ThemeTypography.Caption,
                    new Rectangle(tx, (int)by + 22, tw, 16),
                    p.TextSecondary,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            }

            if (bh >= 60)
            {
                TextRenderer.DrawText(
                    g,
                    $"Hatırlatma: {slot.EffectiveReminderMinutes} dk",
                    ThemeTypography.Caption,
                    new Rectangle(tx, (int)by + 39, tw, 16),
                    p.Primary,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            }

            _hitBoxes.Add((rect, slot));
        }
    }
}
