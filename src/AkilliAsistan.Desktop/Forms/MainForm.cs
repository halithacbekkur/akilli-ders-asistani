using System.Drawing.Drawing2D;
using System.Globalization;
using AkilliAsistan.Core.Enums;
using AkilliAsistan.Core.Interfaces;
using AkilliAsistan.Core.Models;
using AkilliAsistan.Desktop.Controls;
using AkilliAsistan.Desktop.Infrastructure;
using AkilliAsistan.Desktop.Theme;
using AkilliAsistan.Desktop.Views;
using AkilliAsistan.Services.DTOs;
using AkilliAsistan.Services.Interfaces;
using DevExpress.Utils;
using DevExpress.Utils.Svg;
using DevExpress.XtraBars.Navigation;
using DevExpress.XtraEditors;

namespace AkilliAsistan.Desktop.Forms;

/// <summary>
/// Deep Teal sol AccordionControl + Açık/Koyu tema geçişli ana uygulama penceresi.
/// </summary>
public sealed class MainForm : XtraForm
{
    private readonly DashboardView _dashboardView;
    private readonly CoursesView _coursesView;
    private readonly ScheduleView _scheduleView;
    private readonly AttendanceView _attendanceView;
    private readonly ExamsAndAssignmentsView _examsAndAssignmentsView;
    private readonly AiAssistantView _aiAssistantView;
    private readonly SettingsView _settingsView;
    private readonly IUserSession _session;
    private readonly DesktopNotificationChannel _desktopChannel;
    private readonly INotificationCoordinator? _notificationCoordinator;
    private readonly IAttendanceService? _attendanceService;
    private readonly IScheduleService? _scheduleService;

    private int _pendingBellCount;
    private bool _forceExit;
    private bool _trayHintShown;

    public bool LogoutRequested { get; private set; }

    private readonly Panel _leftContainer;
    private readonly Panel _brandPanel;
    private readonly Panel _brandIconBox;
    private readonly TableLayoutPanel _brandTextStack;
    private readonly LabelControl _brandTitle;
    private readonly LabelControl _brandSubtitle;
    private readonly Panel _statusFooter;
    private readonly Panel _verticalDivider;
    private readonly Panel _rightContainer;
    private readonly Panel _headerPanel;
    private readonly TableLayoutPanel _titleStack;
    private readonly LabelControl _pageTitleLabel;
    private readonly LabelControl _pageSubtitleLabel;
    private readonly FlowLayoutPanel _headerRightFlow;
    private readonly Panel _dateChip;
    private readonly SimpleButton _themeToggleButton;
    private readonly Panel _bellPanel;
    private readonly Panel _avatarPanel;

    private readonly AccordionControl _sidebar;
    private readonly NavigationFrame _navigationFrame;
    private readonly NotifyIcon _trayIcon;
    private readonly Icon _appIcon;
    private readonly System.Windows.Forms.Timer _clockTimer;

    private string _activeKey = "dashboard";
    private readonly Dictionary<string, (NavigationPage Page, AccordionControlElement NavItem, string IconKey, string Title, string Subtitle)> _pages = new();

    public MainForm(
        DashboardView dashboardView,
        CoursesView coursesView,
        ScheduleView scheduleView,
        AttendanceView attendanceView,
        ExamsAndAssignmentsView examsAndAssignmentsView,
        AiAssistantView aiAssistantView,
        SettingsView settingsView,
        IUserSession session,
        DesktopNotificationChannel desktopChannel,
        INotificationCoordinator? notificationCoordinator = null,
        IAttendanceService? attendanceService = null,
        IScheduleService? scheduleService = null)
    {
        _dashboardView = dashboardView;
        _coursesView = coursesView;
        _scheduleView = scheduleView;
        _attendanceView = attendanceView;
        _examsAndAssignmentsView = examsAndAssignmentsView;
        _aiAssistantView = aiAssistantView;
        _settingsView = settingsView;
        _session = session;
        _desktopChannel = desktopChannel;
        _notificationCoordinator = notificationCoordinator;
        _attendanceService = attendanceService;
        _scheduleService = scheduleService;

        Text = "Akıllı Asistan — Ders ve Devamsızlık";
        MinimumSize = new Size(1120, 720);
        Size = new Size(1320, 800);
        StartPosition = FormStartPosition.CenterScreen;
        _appIcon = DesignSystem.CreateAppIcon();
        Icon = _appIcon;
        DesignSystem.StyleForm(this);

        // Sol Deep Teal Menü
        _leftContainer = new Panel
        {
            Dock = DockStyle.Left,
            Width = ThemeSpacing.SidebarWidth
        };

        _brandPanel = new Panel
        {
            Dock = DockStyle.Top,
            Height = ThemeSpacing.HeaderHeight,
            Padding = new Padding(16, 16, 16, 12)
        };

        _brandIconBox = new Panel
        {
            Dock = DockStyle.Left,
            Width = 34
        };
        _brandIconBox.Paint += (_, e) =>
        {
            var p = ThemePalette.Current;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            if (ThemePalette.CurrentMode == AppThemeMode.Light)
            {
                using var tilePath = ModernCardPanel.CreateRoundedPath(new RectangleF(1, (_brandIconBox.Height - 32) / 2f, 32, 32), 7f);
                using var tileFill = new SolidBrush(p.PrimarySoft);
                using var tileBorder = new Pen(p.CalloutBorder, 1f);
                e.Graphics.FillPath(tileFill, tilePath);
                e.Graphics.DrawPath(tileBorder, tilePath);

                var svg = SvgIcons.Get("grad-cap", p.Primary);
                using var bmp = SvgBitmap.Create(svg).Render(new Size(20, 20), null);
                e.Graphics.DrawImage(bmp, 7, (_brandIconBox.Height - 20) / 2, 20, 20);
            }
            else
            {
                var svg = SvgIcons.Get("grad-cap", p.TextPrimary);
                using var bmp = SvgBitmap.Create(svg).Render(new Size(24, 24), null);
                e.Graphics.DrawImage(bmp, 4, (_brandIconBox.Height - 24) / 2, 24, 24);
            }
        };

        _brandTextStack = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            Padding = new Padding(8, 2, 0, 0),
            Margin = Padding.Empty
        };
        _brandTextStack.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        _brandTextStack.RowStyles.Add(new RowStyle(SizeType.Absolute, 22f));
        _brandTextStack.RowStyles.Add(new RowStyle(SizeType.Absolute, 16f));

        _brandTitle = new LabelControl
        {
            Text = "Akıllı Asistan",
            Dock = DockStyle.Fill,
            AutoSizeMode = LabelAutoSizeMode.None
        };
        _brandTitle.Appearance.Font = ThemeTypography.SectionTitle;
        _brandTitle.Appearance.ForeColor = Color.White;
        _brandTitle.Appearance.Options.UseFont = true;
        _brandTitle.Appearance.Options.UseForeColor = true;

        _brandSubtitle = new LabelControl
        {
            Text = "Ders & Devamsızlık",
            Dock = DockStyle.Fill,
            AutoSizeMode = LabelAutoSizeMode.None
        };
        _brandSubtitle.Appearance.Font = ThemeTypography.Caption;
        _brandSubtitle.Appearance.Options.UseFont = true;
        _brandSubtitle.Appearance.Options.UseForeColor = true;
        _brandSubtitle.Appearance.TextOptions.HotkeyPrefix = HKeyPrefix.None;

        _brandTextStack.Controls.Add(_brandTitle, 0, 0);
        _brandTextStack.Controls.Add(_brandSubtitle, 0, 1);
        _brandPanel.Controls.Add(_brandTextStack);
        _brandPanel.Controls.Add(_brandIconBox);

        // Alt Kullanıcı Profili + Çıkış Kartı
        _statusFooter = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 76,
            Padding = new Padding(12, 8, 12, 12)
        };
        _statusFooter.Paint += (_, e) =>
        {
            var p = ThemePalette.Current;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            var boxRect = new RectangleF(12, 8, _statusFooter.Width - 24, _statusFooter.Height - 20);
            using var path = ModernCardPanel.CreateRoundedPath(boxRect, 8f);
            using var fill = new SolidBrush(p.SurfaceSubtle);
            using var border = new Pen(p.Border, 1f);
            e.Graphics.FillPath(fill, path);
            e.Graphics.DrawPath(border, path);

            var avatarRect = new RectangleF(22, 21, 28, 28);
            using var avatarFill = new SolidBrush(p.PrimarySoft);
            using var avatarPen = new Pen(p.Primary, 1f);
            e.Graphics.FillEllipse(avatarFill, avatarRect);
            e.Graphics.DrawEllipse(avatarPen, avatarRect);

            TextRenderer.DrawText(
                e.Graphics,
                GetUserInitials(),
                ThemeTypography.Caption,
                new Rectangle(22, 21, 28, 28),
                p.Primary,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);

            string displayName = _session.IsAuthenticated && !string.IsNullOrWhiteSpace(_session.CurrentUserFullName)
                ? _session.CurrentUserFullName.Split(' ')[0]
                : "Halit";

            TextRenderer.DrawText(
                e.Graphics,
                displayName,
                ThemeTypography.BodyStrong,
                new Rectangle(58, 16, _statusFooter.Width - 104, 18),
                p.TextPrimary,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);

            TextRenderer.DrawText(
                e.Graphics,
                "v1.0.0 · Çevrimiçi",
                ThemeTypography.Caption,
                new Rectangle(58, 34, _statusFooter.Width - 104, 16),
                p.TextSecondary,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);

            var logoutSvg = SvgIcons.Get("logout", p.TextSecondary);
            using var logoutBmp = SvgBitmap.Create(logoutSvg).Render(new Size(16, 16), null);
            e.Graphics.DrawImage(logoutBmp, _statusFooter.Width - 38, 27, 16, 16);
        };
        _statusFooter.MouseMove += (_, e) =>
        {
            _statusFooter.Cursor = e.X >= _statusFooter.Width - 46 ? Cursors.Hand : Cursors.Default;
        };
        _statusFooter.MouseClick += (_, e) =>
        {
            if (e.X >= _statusFooter.Width - 46)
            {
                PerformLogout();
            }
        };

        _sidebar = new AccordionControl
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(4, 4, 4, 4)
        };
        _sidebar.ElementClick += Sidebar_ElementClick;

        _leftContainer.Controls.Add(_sidebar);
        _leftContainer.Controls.Add(_statusFooter);
        _leftContainer.Controls.Add(_brandPanel);

        _verticalDivider = new Panel
        {
            Dock = DockStyle.Left,
            Width = 1
        };

        // Sağ Ana Alan
        _rightContainer = new Panel { Dock = DockStyle.Fill };

        _headerPanel = new Panel
        {
            Dock = DockStyle.Top,
            Height = ThemeSpacing.HeaderHeight,
            Padding = new Padding(ThemeSpacing.OuterMargin, 12, ThemeSpacing.OuterMargin, 6)
        };

        _titleStack = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        _titleStack.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        _titleStack.RowStyles.Add(new RowStyle(SizeType.Absolute, 38f));
        _titleStack.RowStyles.Add(new RowStyle(SizeType.Absolute, 22f));

        _pageTitleLabel = new LabelControl
        {
            Dock = DockStyle.Fill,
            AutoSizeMode = LabelAutoSizeMode.None
        };
        _pageTitleLabel.Appearance.Font = ThemeTypography.PageTitle;
        _pageTitleLabel.Appearance.Options.UseFont = true;
        _pageTitleLabel.Appearance.Options.UseForeColor = true;
        _pageTitleLabel.Appearance.TextOptions.VAlignment = VertAlignment.Center;

        _pageSubtitleLabel = new LabelControl
        {
            Dock = DockStyle.Fill,
            AutoSizeMode = LabelAutoSizeMode.None
        };
        _pageSubtitleLabel.Appearance.Font = ThemeTypography.Caption;
        _pageSubtitleLabel.Appearance.Options.UseFont = true;
        _pageSubtitleLabel.Appearance.Options.UseForeColor = true;
        _pageSubtitleLabel.Appearance.TextOptions.VAlignment = VertAlignment.Center;

        _titleStack.Controls.Add(_pageTitleLabel, 0, 0);
        _titleStack.Controls.Add(_pageSubtitleLabel, 0, 1);

        // Üst Sağ Araçlar: Avatar, Bildirim Zili, Tema Değiştirici, Tarih
        _headerRightFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            Width = 470,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            Padding = new Padding(0, 8, 0, 0)
        };

        _avatarPanel = new Panel
        {
            Width = 34,
            Height = 34,
            Margin = Padding.Empty,
            Cursor = Cursors.Hand
        };
        _avatarPanel.Paint += (_, e) =>
        {
            var p = ThemePalette.Current;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using var brush = new SolidBrush(p.Primary);
            e.Graphics.FillEllipse(brush, 0, 0, 33, 33);
            TextRenderer.DrawText(
                e.Graphics,
                GetUserInitials(),
                ThemeTypography.BodyStrong,
                new Rectangle(0, 0, 34, 34),
                p.PrimaryTextOnAccent,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        };

        var avatarMenu = new ContextMenuStrip();
        avatarMenu.Items.Add("Çıkış Yap", null, (_, _) =>
        {
            RememberMeStore.Clear();
            _session.Clear();
            LogoutRequested = true;
            Close();
        });
        _avatarPanel.Click += (_, _) => avatarMenu.Show(_avatarPanel, new Point(0, _avatarPanel.Height));

        _bellPanel = new Panel
        {
            Width = 34,
            Height = 34,
            Margin = new Padding(0, 0, 10, 0),
            Cursor = Cursors.Hand
        };
        _bellPanel.Paint += (_, e) =>
        {
            var p = ThemePalette.Current;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            var svg = SvgIcons.Get("bell", p.TextSecondary);
            using var bmp = SvgBitmap.Create(svg).Render(new Size(18, 18), null);
            e.Graphics.DrawImage(bmp, 7, 8, 18, 18);

            if (_pendingBellCount > 0)
            {
                using var badgeBrush = new SolidBrush(ColorTranslator.FromHtml("#EF4444"));
                e.Graphics.FillEllipse(badgeBrush, 18, 2, 15, 15);
                TextRenderer.DrawText(
                    e.Graphics,
                    _pendingBellCount > 9 ? "9+" : _pendingBellCount.ToString(),
                    new Font(ThemeTypography.Caption.FontFamily, 7f, FontStyle.Bold),
                    new Rectangle(18, 2, 15, 15),
                    Color.White,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            }
        };
        _bellPanel.Click += (_, _) => NavigateTo("attendance");

        _themeToggleButton = new SimpleButton
        {
            Width = 112,
            Height = 34,
            Margin = new Padding(0, 0, 10, 0),
            AllowFocus = false
        };
        _themeToggleButton.ImageOptions.SvgImageSize = new Size(15, 15);
        _themeToggleButton.ImageOptions.ImageToTextAlignment = ImageAlignToText.LeftCenter;
        _themeToggleButton.ImageOptions.ImageToTextIndent = 6;
        _themeToggleButton.Click += (_, _) => ThemePalette.ToggleMode();

        _dateChip = new Panel
        {
            Width = 212,
            Height = 34,
            Margin = new Padding(0, 0, 10, 0)
        };
        _dateChip.Paint += (_, e) =>
        {
            var p = ThemePalette.Current;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            var svg = SvgIcons.Get("schedule", p.TextSecondary);
            using var bmp = SvgBitmap.Create(svg).Render(new Size(15, 15), null);
            e.Graphics.DrawImage(bmp, 4, 9, 15, 15);

            string dateText = DateTime.Now.ToString("d MMMM yyyy, dddd", new CultureInfo("tr-TR"));
            TextRenderer.DrawText(
                e.Graphics,
                dateText,
                ThemeTypography.Caption,
                new Rectangle(24, 0, _dateChip.Width - 24, _dateChip.Height),
                p.TextSecondary,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        };

        _headerRightFlow.Controls.Add(_avatarPanel);
        _headerRightFlow.Controls.Add(_bellPanel);
        _headerRightFlow.Controls.Add(_themeToggleButton);
        _headerRightFlow.Controls.Add(_dateChip);

        _headerPanel.Controls.Add(_titleStack);
        _headerPanel.Controls.Add(_headerRightFlow);

        _navigationFrame = new NavigationFrame
        {
            Dock = DockStyle.Fill,
            AllowTransitionAnimation = DefaultBoolean.False
        };

        _rightContainer.Controls.Add(_navigationFrame);
        _rightContainer.Controls.Add(_headerPanel);

        Controls.Add(_rightContainer);
        Controls.Add(_verticalDivider);
        Controls.Add(_leftContainer);

        // Sistem tepsisi
        var trayMenu = new ContextMenuStrip();
        trayMenu.Items.Add("Uygulamayı Aç", null, (_, _) => RestoreFromTray());
        trayMenu.Items.Add("Çıkış", null, (_, _) =>
        {
            _forceExit = true;
            Close();
        });

        _trayIcon = new NotifyIcon
        {
            Text = "Akıllı Ders ve Devamsızlık Asistanı",
            Icon = _appIcon,
            ContextMenuStrip = trayMenu,
            Visible = true
        };
        _trayIcon.DoubleClick += (_, _) => RestoreFromTray();

        _dashboardView.NavigationRequested += (_, key) => NavigateTo(key);
        _coursesView.CoursesChanged += async (_, _) => await RefreshAllModulesAsync();
        _scheduleView.ScheduleChanged += async (_, _) => await RefreshAllModulesAsync();
        _attendanceView.AttendanceChanged += async (_, _) => await RefreshAllModulesAsync();
        _attendanceView.TestNotificationRequested += (_, _) => ShowDemoNotification();
        _examsAndAssignmentsView.DataChanged += async (_, _) => await RefreshAllModulesAsync();
        _aiAssistantView.ScheduleImported += async (_, _) => await RefreshAllModulesAsync();
        _settingsView.SettingsUpdated += async (_, _) => await RefreshAllModulesAsync();
        _settingsView.LogoutRequested += (_, _) => PerformLogout();

        _desktopChannel.NotificationReceived += OnDesktopNotificationReceived;

        BuildNavigation();
        ApplyTheme();
        NavigateTo("dashboard");

        Shown += async (_, _) =>
        {
            await RefreshAllModulesAsync();
            await CheckNotificationsSafeAsync(DateTime.Now);
        };

        // Tek saat kaynağı: 30 sn'de bir selamlama, tarih, Dashboard ve bildirimler aynı 'now' ile tazelenir
        _clockTimer = new System.Windows.Forms.Timer { Interval = 30_000 };
        _clockTimer.Tick += async (_, _) => await SyncClockAsync();
        _clockTimer.Start();

        ThemePalette.ThemeChanged += OnThemeChanged;
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (e.CloseReason == CloseReason.UserClosing && !LogoutRequested && !_forceExit)
        {
            e.Cancel = true;
            Hide();
            if (!_trayHintShown)
            {
                _trayHintShown = true;
                _trayIcon.ShowBalloonTip(
                    4000,
                    "Akıllı Asistan Arka Planda",
                    "Ders hatırlatmaları ve yoklama bildirimleri için uygulama sistem tepsisinde çalışmaya devam ediyor.",
                    ToolTipIcon.Info);
            }
            return;
        }

        base.OnFormClosing(e);
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _desktopChannel.NotificationReceived -= OnDesktopNotificationReceived;
        ThemePalette.ThemeChanged -= OnThemeChanged;
        _clockTimer.Stop();
        _clockTimer.Dispose();
        _trayIcon.Visible = false;
        _trayIcon.Dispose();
        _appIcon.Dispose();
        base.OnFormClosed(e);
    }

    private void PerformLogout()
    {
        RememberMeStore.Clear();
        _session.Clear();
        LogoutRequested = true;
        Close();
    }

    private async Task RefreshAllModulesAsync()
    {
        var now = DateTime.Now;
        await _dashboardView.RefreshDataAsync(now);
        await _coursesView.RefreshDataAsync();
        await _scheduleView.RefreshDataAsync();
        await _attendanceView.RefreshDataAsync();
        await _examsAndAssignmentsView.RefreshDataAsync();
        await _aiAssistantView.RefreshDataAsync();
        await _settingsView.RefreshDataAsync();
        await UpdateBellBadgeAsync(now);
    }

    private async Task UpdateBellBadgeAsync(DateTime now)
    {
        if (_session.IsAuthenticated && _attendanceService is not null)
        {
            var pending = await _attendanceService.GetPendingAttendancesAsync(_session.CurrentUserId!.Value, now, 7);
            _pendingBellCount = pending.Count;
            _bellPanel.Invalidate();
        }
    }

    private async Task SyncClockAsync()
    {
        var now = DateTime.Now;
        if (_activeKey == "dashboard")
        {
            _pageTitleLabel.Text = GetGreeting(now);
        }
        _dateChip.Invalidate();
        await _dashboardView.RefreshDataAsync(now);
        await UpdateBellBadgeAsync(now);
        await CheckNotificationsSafeAsync(now);
    }

    private async Task CheckNotificationsSafeAsync(DateTime now)
    {
        if (!_session.IsAuthenticated || _notificationCoordinator is null)
        {
            return;
        }

        try
        {
            await _notificationCoordinator.CheckAndDispatchAsync(_session.CurrentUserId!.Value, now);
        }
        catch
        {
            // Ağ kesintisinde arka plan zamanlayıcısı sessizce sonraki döngüyü bekler
        }
    }

    private void OnDesktopNotificationReceived(object? sender, NotificationMessage message)
    {
        if (IsDisposed)
        {
            return;
        }

        BeginInvoke(new Action(async () => await HandleDesktopNotificationAsync(message)));
    }

    private async Task HandleDesktopNotificationAsync(NotificationMessage message)
    {
        if (!message.RequiresAttendancePrompt)
        {
            _trayIcon.ShowBalloonTip(7000, message.Title, message.Body, ToolTipIcon.Info);
            var toast = new ToastNotificationForm(message.Title, message.Body);
            toast.Show();
            return;
        }

        using var prompt = new AttendancePromptDialog(message.Title, message.Body);
        if (prompt.ShowDialog() != DialogResult.OK || !prompt.SelectedStatus.HasValue)
        {
            return;
        }

        if (_session.IsAuthenticated && _attendanceService is not null && _scheduleService is not null && message.ScheduleSlotId.HasValue)
        {
            var slots = await _scheduleService.GetWeeklyScheduleAsync(_session.CurrentUserId!.Value);
            var slot = slots.FirstOrDefault(s => s.Id == message.ScheduleSlotId.Value);
            if (slot is not null)
            {
                await _attendanceService.RecordOrUpdateAsync(_session.CurrentUserId!.Value, new RecordAttendanceRequest(
                    slot.CourseId,
                    slot.Id,
                    message.TargetDate,
                    prompt.SelectedStatus.Value,
                    "Bildirim üzerinden işaretlendi"));

                await RefreshAllModulesAsync();
            }
        }
    }

    private void ShowDemoNotification()
    {
        var toast = new ToastNotificationForm(
            "Yaklaşan Ders: Nesne Tabanlı Programlama",
            "1 saat sonra Nesne Tabanlı Programlama dersin var (A Blok 306, 10:00).");
        toast.Show();

        using var prompt = new AttendancePromptDialog(
            "Yoklama Hatırlatması",
            "Nesne Tabanlı Programlama dersine gittin mi?");
        if (prompt.ShowDialog(this) == DialogResult.OK && prompt.SelectedStatus.HasValue)
        {
            string chosen = prompt.SelectedStatus.Value switch
            {
                AttendanceStatus.Attended => "Katıldım",
                AttendanceStatus.Absent => "Katılmadım (1 devamsızlık)",
                _ => "İptal / Muaf"
            };
            XtraMessageBox.Show(this, $"Test bildirimi seçiminiz: {chosen}", "Bildirim Testi", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }

    private void OnThemeChanged(object? sender, EventArgs e) => ApplyTheme();

    private void ApplyTheme()
    {
        var p = ThemePalette.Current;

        BackColor = p.PageBackground;
        _leftContainer.BackColor = p.SidebarBackground;
        _brandPanel.BackColor = p.SidebarBackground;
        _brandIconBox.BackColor = p.SidebarBackground;
        _brandIconBox.Invalidate();
        _brandTextStack.BackColor = p.SidebarBackground;
        _brandTitle.Appearance.ForeColor = p.TextPrimary;
        _brandSubtitle.Appearance.ForeColor = p.SidebarMuted;
        _statusFooter.BackColor = p.SidebarBackground;
        _statusFooter.Invalidate();

        _verticalDivider.BackColor = p.Border;
        _rightContainer.BackColor = p.PageBackground;
        _headerPanel.BackColor = p.PageBackground;
        _titleStack.BackColor = p.PageBackground;
        _headerRightFlow.BackColor = p.PageBackground;
        _dateChip.BackColor = p.PageBackground;
        _bellPanel.BackColor = p.PageBackground;
        _avatarPanel.BackColor = p.PageBackground;
        _navigationFrame.BackColor = p.PageBackground;

        _pageTitleLabel.Appearance.ForeColor = p.TextPrimary;
        _pageSubtitleLabel.Appearance.ForeColor = p.TextSecondary;

        DesignSystem.StyleSidebar(_sidebar);
        DesignSystem.StyleSecondaryButton(_themeToggleButton);
        bool isDark = ThemePalette.CurrentMode == AppThemeMode.Dark;
        _themeToggleButton.Text = isDark ? "Açık Tema" : "Koyu Tema";
        _themeToggleButton.ImageOptions.SvgImage = SvgIcons.Get(isDark ? "sun" : "moon", p.TextPrimary);

        RefreshSidebarIcons();
        _dateChip.Invalidate();
        _bellPanel.Invalidate();
        _avatarPanel.Invalidate();
    }

    private void RefreshSidebarIcons()
    {
        var p = ThemePalette.Current;
        foreach (var kv in _pages)
        {
            bool isSelected = kv.Key == _activeKey;
            kv.Value.NavItem.ImageOptions.SvgImage = SvgIcons.Get(
                kv.Value.IconKey,
                isSelected ? p.Primary : p.SidebarMuted);
        }
        _sidebar.Invalidate();
    }

    private string GetGreeting(DateTime now)
    {
        int hour = now.Hour;
        string salutation = hour < 12 ? "Günaydın" : (hour < 18 ? "İyi günler" : "İyi akşamlar");
        string name = _session.IsAuthenticated && !string.IsNullOrWhiteSpace(_session.CurrentUserFullName)
            ? _session.CurrentUserFullName.Split(' ')[0]
            : "Halit";
        return $"{salutation}, {name}";
    }

    private string GetUserInitials()
    {
        if (!_session.IsAuthenticated || string.IsNullOrWhiteSpace(_session.CurrentUserFullName))
        {
            return "H";
        }

        var parts = _session.CurrentUserFullName.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return parts[0][0].ToString().ToUpperInvariant();
    }

    private void RestoreFromTray()
    {
        Show();
        WindowState = FormWindowState.Normal;
        Activate();
    }

    private void BuildNavigation()
    {
        var mainGroup = new AccordionControlElement
        {
            Style = ElementStyle.Group,
            Text = "AKADEMİK",
            Expanded = true
        };

        var toolsGroup = new AccordionControlElement
        {
            Style = ElementStyle.Group,
            Text = "SİSTEM",
            Expanded = true
        };

        AddNavItem(mainGroup, "dashboard", "Genel Bakış", "Bugünkü akademik durumun aşağıda.", "dashboard", _dashboardView);
        AddNavItem(mainGroup, "courses", "Dersler", "Ders listesi ve devamsızlık sınır tanımları", "courses", _coursesView);
        AddNavItem(mainGroup, "schedule", "Haftalık Program", "Günlük ders saatleri, sınıf ve oturum bazlı hatırlatma süreleri", "schedule", _scheduleView);
        AddNavItem(mainGroup, "attendance", "Devamsızlık Takibi", "Ders bazlı devamsızlık kayıtları, bekleyen yoklamalar ve geçmiş", "attendance", _attendanceView);
        AddNavItem(mainGroup, "exams-assignments", "Sınavlar ve Ödevler", "Yaklaşan sınav tarihleri ve ödev teslimleri", "assignments", _examsAndAssignmentsView);
        AddNavItem(mainGroup, "ai-import", "AI Asistan", "Ders programın, devamsızlık risklerin ve sınav takviminle bağlantılı danışman", "ai-import", _aiAssistantView);

        AddNavItem(toolsGroup, "settings", "Ayarlar", "Hesap, tema ve varsayılan hatırlatma süresi", "settings", _settingsView);

        _sidebar.Elements.Add(mainGroup);
        _sidebar.Elements.Add(toolsGroup);
    }

    private void AddNavItem(
        AccordionControlElement group,
        string key,
        string caption,
        string subtitle,
        string iconKey,
        Control view)
    {
        var item = new AccordionControlElement
        {
            Style = ElementStyle.Item,
            Text = caption,
            Tag = key,
            Height = 40
        };
        item.ImageOptions.SvgImageSize = new Size(17, 17);
        group.Elements.Add(item);

        var page = new NavigationPage
        {
            Caption = caption,
            Tag = key
        };
        view.Dock = DockStyle.Fill;
        page.Controls.Add(view);
        _navigationFrame.Pages.Add(page);

        _pages[key] = (page, item, iconKey, caption, subtitle);
    }

    private void Sidebar_ElementClick(object? sender, ElementClickEventArgs e)
    {
        if (e.Element.Style == ElementStyle.Item && e.Element.Tag is string key)
        {
            NavigateTo(key);
        }
    }

    private void NavigateTo(string key)
    {
        if (key is "exams" or "assignments")
        {
            key = "exams-assignments";
        }

        if (!_pages.TryGetValue(key, out var entry))
        {
            return;
        }

        _activeKey = key;
        _navigationFrame.SelectedPage = entry.Page;
        _sidebar.SelectedElement = entry.NavItem;
        var now = DateTime.Now;
        _pageTitleLabel.Text = key == "dashboard" ? GetGreeting(now) : entry.Title;
        _pageSubtitleLabel.Text = entry.Subtitle;
        RefreshSidebarIcons();
    }
}
