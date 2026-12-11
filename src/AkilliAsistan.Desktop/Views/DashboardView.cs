using System.Drawing.Drawing2D;
using System.Globalization;
using AkilliAsistan.Core.Enums;
using AkilliAsistan.Core.Interfaces;
using AkilliAsistan.Desktop.Controls;
using AkilliAsistan.Desktop.Theme;
using AkilliAsistan.Services.Interfaces;
using DevExpress.Utils.Svg;
using DevExpress.XtraEditors;

namespace AkilliAsistan.Desktop.Views;

/// <summary>
/// Çift temalı (Açık & Koyu) modern Genel Bakış ekranı.
/// </summary>
public sealed class DashboardView : XtraUserControl
{
    private readonly IUserSession _session;
    private readonly IDashboardService? _dashboardService;
    private readonly ICourseService? _courseService;
    private readonly IScheduleService? _scheduleService;

    private readonly TableLayoutPanel _root;
    private readonly TableLayoutPanel _kpiRow;
    private readonly TableLayoutPanel _bodyRow;
    private readonly TableLayoutPanel _leftColumn;
    private readonly TableLayoutPanel _rightColumn;

    private readonly KpiCardControl _todayLessonsCard;
    private readonly KpiCardControl _upcomingExamsCard;
    private readonly KpiCardControl _pendingAssignmentsCard;
    private readonly KpiCardControl _attendanceRateCard;

    private readonly DailyTimelineControl _timelineControl;
    private readonly WeeklySummaryStripControl _weeklyStrip;
    private readonly CompactListCardControl _examsCard;
    private readonly CompactListCardControl _notificationsCard;
    private readonly StudySuggestionCard _suggestionCard;

    public event EventHandler<string>? NavigationRequested;

    public DashboardView(
        IUserSession session,
        IDashboardService? dashboardService = null,
        ICourseService? courseService = null,
        IScheduleService? scheduleService = null)
    {
        _session = session;
        _dashboardService = dashboardService;
        _courseService = courseService;
        _scheduleService = scheduleService;

        Dock = DockStyle.Fill;
        Padding = new Padding(ThemeSpacing.OuterMargin, 8, ThemeSpacing.OuterMargin, ThemeSpacing.OuterMargin);

        _root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        _root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        _root.RowStyles.Add(new RowStyle(SizeType.Absolute, 112f));
        _root.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

        // 1) Üst 4 KPI Kartı
        _kpiRow = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 4,
            RowCount = 1,
            Margin = new Padding(0, 0, 0, ThemeSpacing.ItemGap),
            Padding = Padding.Empty
        };
        for (int i = 0; i < 4; i++)
        {
            _kpiRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25f));
        }
        _kpiRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

        _todayLessonsCard = new KpiCardControl { Dock = DockStyle.Fill, Margin = new Padding(0, 0, ThemeSpacing.ItemGap, 0) };
        _upcomingExamsCard = new KpiCardControl { Dock = DockStyle.Fill, Margin = new Padding(0, 0, ThemeSpacing.ItemGap, 0) };
        _pendingAssignmentsCard = new KpiCardControl { Dock = DockStyle.Fill, Margin = new Padding(0, 0, ThemeSpacing.ItemGap, 0) };
        _attendanceRateCard = new KpiCardControl { Dock = DockStyle.Fill, Margin = Padding.Empty };

        _todayLessonsCard.CardClicked += (_, _) => NavigationRequested?.Invoke(this, "schedule");
        _upcomingExamsCard.CardClicked += (_, _) => NavigationRequested?.Invoke(this, "exams");
        _pendingAssignmentsCard.CardClicked += (_, _) => NavigationRequested?.Invoke(this, "assignments");
        _attendanceRateCard.CardClicked += (_, _) => NavigationRequested?.Invoke(this, "attendance");

        _kpiRow.Controls.Add(_todayLessonsCard, 0, 0);
        _kpiRow.Controls.Add(_upcomingExamsCard, 1, 0);
        _kpiRow.Controls.Add(_pendingAssignmentsCard, 2, 0);
        _kpiRow.Controls.Add(_attendanceRateCard, 3, 0);
        _root.Controls.Add(_kpiRow, 0, 0);

        // 2) Alt 2 Sütun (%62 Sol / %38 Sağ)
        _bodyRow = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        _bodyRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 62f));
        _bodyRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38f));
        _bodyRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

        // Sol Sütun: Bugünkü Ders Programı (%63) + Haftalık Program Özeti (%37)
        _leftColumn = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            Margin = new Padding(0, 0, ThemeSpacing.ItemGap, 0),
            Padding = Padding.Empty
        };
        _leftColumn.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        _leftColumn.RowStyles.Add(new RowStyle(SizeType.Percent, 63f));
        _leftColumn.RowStyles.Add(new RowStyle(SizeType.Percent, 37f));

        _timelineControl = new DailyTimelineControl
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 0, 0, ThemeSpacing.ItemGap)
        };
        _timelineControl.ViewAllClicked += (_, _) => NavigationRequested?.Invoke(this, "schedule");

        _weeklyStrip = new WeeklySummaryStripControl
        {
            Dock = DockStyle.Fill,
            Margin = Padding.Empty
        };

        _leftColumn.Controls.Add(_timelineControl, 0, 0);
        _leftColumn.Controls.Add(_weeklyStrip, 0, 1);

        // Sağ Sütun: Yaklaşan Sınavlar (%38) + Bildirimler (%37) + Haftalık Çalışma Önerisi (%25)
        _rightColumn = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        _rightColumn.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        _rightColumn.RowStyles.Add(new RowStyle(SizeType.Percent, 37f));
        _rightColumn.RowStyles.Add(new RowStyle(SizeType.Percent, 36f));
        _rightColumn.RowStyles.Add(new RowStyle(SizeType.Percent, 27f));

        _examsCard = new CompactListCardControl
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 0, 0, ThemeSpacing.ItemGap)
        };
        _examsCard.ViewAllClicked += (_, _) => NavigationRequested?.Invoke(this, "exams");

        _notificationsCard = new CompactListCardControl
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 0, 0, ThemeSpacing.ItemGap)
        };
        _notificationsCard.ViewAllClicked += (_, _) => NavigationRequested?.Invoke(this, "attendance");

        _suggestionCard = new StudySuggestionCard
        {
            Dock = DockStyle.Fill,
            Margin = Padding.Empty
        };
        _suggestionCard.DetailsClicked += (_, _) => NavigationRequested?.Invoke(this, "ai-import");

        _rightColumn.Controls.Add(_examsCard, 0, 0);
        _rightColumn.Controls.Add(_notificationsCard, 0, 1);
        _rightColumn.Controls.Add(_suggestionCard, 0, 2);

        _bodyRow.Controls.Add(_leftColumn, 0, 0);
        _bodyRow.Controls.Add(_rightColumn, 1, 0);
        _root.Controls.Add(_bodyRow, 0, 1);

        Controls.Add(_root);

        ApplyTheme();
        LoadPreviewData();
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

    private void OnThemeChanged(object? sender, EventArgs e) => ApplyTheme();

    private void ApplyTheme()
    {
        var bg = ThemePalette.PageBackground;
        BackColor = bg;
        _root.BackColor = bg;
        _kpiRow.BackColor = bg;
        _bodyRow.BackColor = bg;
        _leftColumn.BackColor = bg;
        _rightColumn.BackColor = bg;
    }

    public async Task RefreshDataAsync()
    {
        if (!_session.IsAuthenticated || _dashboardService is null || _courseService is null || _scheduleService is null)
        {
            LoadPreviewData();
            return;
        }

        int userId = _session.CurrentUserId!.Value;
        var now = DateTime.Now;
        var summary = await _dashboardService.GetSummaryAsync(userId, now);
        var courses = await _courseService.GetAllForUserAsync(userId);
        var weeklySlots = await _scheduleService.GetWeeklyScheduleAsync(userId);

        int totalAttended = courses.Sum(c => c.Stats.AttendedCount);
        int totalAbsent = courses.Sum(c => c.Stats.AbsentCount);
        double rate = (totalAttended + totalAbsent) > 0
            ? Math.Round(totalAttended * 100.0 / (totalAttended + totalAbsent), 0)
            : 100;

        _todayLessonsCard.SetIconKpi("schedule", summary.TodaySlots.Count.ToString(), "Bugünkü Ders");
        _upcomingExamsCard.SetIconKpi("exams", summary.UpcomingExams.Count.ToString(), "Yaklaşan Sınav");
        _pendingAssignmentsCard.SetIconKpi("assignments", summary.PendingAssignments.Count.ToString(), "Bekleyen Ödev");
        _attendanceRateCard.SetRingKpi(rate, "Devam Oranı");

        var nowTime = TimeOnly.FromDateTime(now);
        var timelineItems = summary.TodaySlots.Select(s =>
        {
            if (nowTime >= s.EndTime)
            {
                return new TimelineLessonItem($"{s.StartTime:HH\\:mm}", s.CourseName, s.Classroom ?? "Derslik belirtilmedi", "Tamamlandı", TimelineLessonState.Completed);
            }
            if (nowTime >= s.StartTime || (s.StartTime - nowTime).TotalMinutes <= s.EffectiveReminderMinutes)
            {
                return new TimelineLessonItem($"{s.StartTime:HH\\:mm}", s.CourseName, s.Classroom ?? "Derslik belirtilmedi", "Yaklaşıyor", TimelineLessonState.UpcomingSoon);
            }
            return new TimelineLessonItem($"{s.StartTime:HH\\:mm}", s.CourseName, s.Classroom ?? "Derslik belirtilmedi", "Planlandı", TimelineLessonState.Planned);
        }).ToList();

        var nextSlot = summary.TodaySlots.FirstOrDefault(s => s.StartTime > nowTime);
        string calloutTitle = nextSlot is not null
            ? $"Sonraki dersine {Math.Max(1, (int)Math.Ceiling((nextSlot.StartTime - nowTime).TotalMinutes))} dakika kaldı."
            : "Bugün için kalan ders bulunmuyor.";
        string calloutSub = nextSlot is not null
            ? $"{nextSlot.CourseName} — {nextSlot.Classroom ?? "Derslik"} ({nextSlot.StartTime:HH\\:mm})"
            : "Yarınki programını Haftalık Program sekmesinden inceleyebilirsin.";

        _timelineControl.SetData(timelineItems, calloutTitle, calloutSub);
        BindWeeklyStrip(now, weeklySlots.GroupBy(s => s.DayOfWeek).ToDictionary(g => g.Key, g => g.Count()));

        var tr = new CultureInfo("tr-TR");
        var examItems = summary.UpcomingExams.Take(3).Select(e =>
        {
            int daysLeft = Math.Max(0, (e.ExamDate.Date - now.Date).Days);
            return new CompactListItem(
                e.Title,
                e.ExamDate.ToString("dd MMMM yyyy • HH:mm", tr),
                $"{daysLeft} gün kaldı",
                daysLeft <= 7 ? CompactBadgeTone.Critical : CompactBadgeTone.Info);
        }).ToList();
        _examsCard.SetData("exams", "Yaklaşan Sınavlar", examItems);

        var notifItems = summary.PendingAttendances.Take(2).Select(p =>
            new CompactListItem(
                $"{p.CourseName} yoklaması bekleniyor.",
                $"{p.SessionDate:dd MMM} • {p.StartTime:HH\\:mm}",
                Tone: CompactBadgeTone.Safe,
                UseDotIndicator: true)).ToList();
        _notificationsCard.SetData("bell", "Bildirimler", notifItems);
    }

    private void LoadPreviewData()
    {
        var now = DateTime.Now;

        _todayLessonsCard.SetIconKpi("schedule", "4", "Bugünkü Ders");
        _upcomingExamsCard.SetIconKpi("exams", "2", "Yaklaşan Sınav");
        _pendingAssignmentsCard.SetIconKpi("assignments", "1", "Bekleyen Ödev");
        _attendanceRateCard.SetRingKpi(92, "Devam Oranı");

        _timelineControl.SetData(
            new List<TimelineLessonItem>
            {
                new("09:00", "Veritabanı Yönetim Sistemleri", "Derslik 204", "Tamamlandı", TimelineLessonState.Completed),
                new("11:00", "Nesne Tabanlı Programlama", "Laboratuvar 2", "Yaklaşıyor", TimelineLessonState.UpcomingSoon),
                new("14:00", "Lineer Cebir", "Derslik 105", "Planlandı", TimelineLessonState.Planned)
            },
            "Sonraki dersine 45 dakika kaldı.",
            "Nesne Tabanlı Programlama — Laboratuvar 2 • Hazırlanmayı unutma.");

        var sampleCounts = new Dictionary<IsoDayOfWeek, int>
        {
            [IsoDayOfWeek.Monday] = 4,
            [IsoDayOfWeek.Tuesday] = 4,
            [IsoDayOfWeek.Wednesday] = 3,
            [IsoDayOfWeek.Thursday] = 4,
            [IsoDayOfWeek.Friday] = 2,
            [IsoDayOfWeek.Saturday] = 0,
            [IsoDayOfWeek.Sunday] = 0
        };
        BindWeeklyStrip(now, sampleCounts);

        _examsCard.SetData("exams", "Yaklaşan Sınavlar", new List<CompactListItem>
        {
            new("Matematik", "18 Aralık 2026 • 10:00", "7 gün kaldı", CompactBadgeTone.Critical),
            new("Algoritmalar", "25 Aralık 2026 • 14:00", "14 gün kaldı", CompactBadgeTone.Info)
        });

        _notificationsCard.SetData("bell", "Bildirimler", new List<CompactListItem>
        {
            new("Yarın 09:00'da Nesne Tabanlı Programlama dersi var.", "1 saat önce", Tone: CompactBadgeTone.Safe, UseDotIndicator: true),
            new("Matematik sınavı için çalışma planını gözden geçir.", "2 saat önce", Tone: CompactBadgeTone.Info, UseDotIndicator: true)
        });

        _suggestionCard.SetContent(
            "Haftalık Çalışma Önerisi",
            "Devamsızlık riski artan derslerini ve yaklaşan sınavını bu hafta önceliklendir.");
    }

    private void BindWeeklyStrip(DateTime now, Dictionary<IsoDayOfWeek, int> counts)
    {
        var tr = new CultureInfo("tr-TR");
        int offsetToMonday = ((int)now.DayOfWeek + 6) % 7;
        var monday = now.Date.AddDays(-offsetToMonday);
        var sunday = monday.AddDays(6);

        string[] shortNames = { "Pzt", "Sal", "Çar", "Per", "Cum", "Cmt", "Paz" };
        var days = new List<DaySummaryItem>(7);
        for (int i = 0; i < 7; i++)
        {
            var date = monday.AddDays(i);
            var iso = (IsoDayOfWeek)(i + 1);
            counts.TryGetValue(iso, out int count);
            days.Add(new DaySummaryItem(
                shortNames[i],
                date.ToString("d MMM", tr),
                count,
                date == now.Date));
        }

        string range = $"{monday.Day} – {sunday.ToString("d MMMM yyyy", tr)}";
        _weeklyStrip.SetData(range, days);
    }

    private sealed class StudySuggestionCard : Control
    {
        private string _title = "Haftalık Çalışma Önerisi";
        private string _body = string.Empty;
        private Rectangle _buttonRect;
        private bool _btnHovered;

        public event EventHandler? DetailsClicked;

        public StudySuggestionCard()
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

        public void SetContent(string title, string body)
        {
            _title = title;
            _body = body;
            Invalidate();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            bool hit = _buttonRect.Contains(e.Location);
            if (hit != _btnHovered)
            {
                _btnHovered = hit;
                Cursor = hit ? Cursors.Hand : Cursors.Default;
                Invalidate();
            }
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            if (_btnHovered)
            {
                _btnHovered = false;
                Cursor = Cursors.Default;
                Invalidate();
            }
            base.OnMouseLeave(e);
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            if (_buttonRect.Contains(e.Location))
            {
                DetailsClicked?.Invoke(this, EventArgs.Empty);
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
            using (var fill = new SolidBrush(p.CalloutBack))
            using (var border = new Pen(p.CalloutBorder, 1f))
            {
                g.FillPath(fill, path);
                g.DrawPath(border, path);
            }

            int pad = 16;
            int btnW = 116;
            int btnH = 32;
            _buttonRect = new Rectangle(Width - pad - btnW, (Height - btnH) / 2, btnW, btnH);

            var svg = SvgIcons.Get("chart", p.Primary);
            using (var bmp = SvgBitmap.Create(svg).Render(new Size(18, 18), null))
            {
                g.DrawImage(bmp, pad, Math.Max(14, Height / 2 - 22), 18, 18);
            }

            int textX = pad + 26;
            int textW = Math.Max(80, _buttonRect.Left - textX - 10);

            TextRenderer.DrawText(
                g,
                _title,
                ThemeTypography.BodyStrong,
                new Rectangle(textX, Math.Max(10, Height / 2 - 28), textW, 22),
                p.CalloutFore,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);

            TextRenderer.DrawText(
                g,
                _body,
                ThemeTypography.Caption,
                new Rectangle(textX, Math.Max(32, Height / 2 - 4), textW, 40),
                p.TextSecondary,
                TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis);

            using (var btnPath = ModernCardPanel.CreateRoundedPath(new RectangleF(_buttonRect.X, _buttonRect.Y, _buttonRect.Width, _buttonRect.Height), 6f))
            using (var btnFill = new SolidBrush(_btnHovered ? p.Primary : p.Surface))
            using (var btnBorder = new Pen(p.Primary, 1f))
            {
                g.FillPath(btnFill, btnPath);
                g.DrawPath(btnBorder, btnPath);
            }

            TextRenderer.DrawText(
                g,
                "Detayları Gör →",
                ThemeTypography.Caption,
                _buttonRect,
                _btnHovered ? p.PrimaryTextOnAccent : p.Primary,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
    }
}
