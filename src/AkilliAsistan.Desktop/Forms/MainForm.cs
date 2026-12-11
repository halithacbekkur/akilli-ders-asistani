using System.Drawing.Drawing2D;
using System.Globalization;
using AkilliAsistan.Core.Interfaces;
using AkilliAsistan.Desktop.Controls;
using AkilliAsistan.Desktop.Infrastructure;
using AkilliAsistan.Desktop.Theme;
using AkilliAsistan.Desktop.Views;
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
    private readonly IUserSession _session;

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

    public MainForm(DashboardView dashboardView, CoursesView coursesView, ScheduleView scheduleView, IUserSession session)
    {
        _dashboardView = dashboardView;
        _coursesView = coursesView;
        _scheduleView = scheduleView;
        _session = session;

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
            var svg = SvgIcons.Get("grad-cap", Color.White);
            using var bmp = SvgBitmap.Create(svg).Render(new Size(26, 26), null);
            e.Graphics.DrawImage(bmp, 2, (_brandIconBox.Height - 26) / 2, 26, 26);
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

        // Alt Sistem Çevrimiçi Kartı
        _statusFooter = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 76,
            Padding = new Padding(14, 8, 14, 14)
        };
        _statusFooter.Paint += (_, e) =>
        {
            var p = ThemePalette.Current;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            var boxRect = new RectangleF(14, 8, _statusFooter.Width - 28, _statusFooter.Height - 22);
            using var path = ModernCardPanel.CreateRoundedPath(boxRect, 8f);
            using var fill = new SolidBrush(p.SidebarHover);
            e.Graphics.FillPath(fill, path);

            using var dot = new SolidBrush(ColorTranslator.FromHtml("#34D399"));
            e.Graphics.FillEllipse(dot, 26, 22, 8, 8);

            TextRenderer.DrawText(
                e.Graphics,
                "Sistem Çevrimiçi",
                ThemeTypography.Caption,
                new Rectangle(40, 15, _statusFooter.Width - 58, 20),
                Color.White,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter);

            TextRenderer.DrawText(
                e.Graphics,
                "v1.0.0 • Bağlantı Aktif",
                ThemeTypography.Caption,
                new Rectangle(40, 35, _statusFooter.Width - 58, 18),
                p.SidebarMuted,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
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
            Width = 430,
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

            using var badgeBrush = new SolidBrush(ColorTranslator.FromHtml("#EF4444"));
            e.Graphics.FillEllipse(badgeBrush, 18, 2, 14, 14);
            TextRenderer.DrawText(
                e.Graphics,
                "2",
                new Font(ThemeTypography.Caption.FontFamily, 7f, FontStyle.Bold),
                new Rectangle(18, 2, 14, 14),
                Color.White,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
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
            Width = 172,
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
        trayMenu.Items.Add("Çıkış", null, (_, _) => Close());

        _trayIcon = new NotifyIcon
        {
            Text = "Akıllı Ders ve Devamsızlık Asistanı",
            Icon = _appIcon,
            ContextMenuStrip = trayMenu,
            Visible = true
        };
        _trayIcon.DoubleClick += (_, _) => RestoreFromTray();

        _dashboardView.NavigationRequested += (_, key) => NavigateTo(key);
        _coursesView.CoursesChanged += async (_, _) =>
        {
            await _dashboardView.RefreshDataAsync();
            await _scheduleView.RefreshDataAsync();
        };
        _scheduleView.ScheduleChanged += async (_, _) => await _dashboardView.RefreshDataAsync();

        BuildNavigation();
        ApplyTheme();
        NavigateTo("dashboard");

        Shown += async (_, _) =>
        {
            await _dashboardView.RefreshDataAsync();
            await _coursesView.RefreshDataAsync();
            await _scheduleView.RefreshDataAsync();
        };

        // Tek saat kaynağı: 30 sn'de bir selamlama, tarih ve Dashboard durumları aynı 'now' ile tazelenir
        _clockTimer = new System.Windows.Forms.Timer { Interval = 30_000 };
        _clockTimer.Tick += async (_, _) => await SyncClockAsync();
        _clockTimer.Start();

        ThemePalette.ThemeChanged += OnThemeChanged;
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        ThemePalette.ThemeChanged -= OnThemeChanged;
        _clockTimer.Stop();
        _clockTimer.Dispose();
        _trayIcon.Visible = false;
        _trayIcon.Dispose();
        _appIcon.Dispose();
        base.OnFormClosed(e);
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
    }

    private void OnThemeChanged(object? sender, EventArgs e) => ApplyTheme();

    private void ApplyTheme()
    {
        var p = ThemePalette.Current;

        BackColor = p.PageBackground;
        _leftContainer.BackColor = p.SidebarBackground;
        _brandPanel.BackColor = p.SidebarBackground;
        _brandIconBox.BackColor = p.SidebarBackground;
        _brandTextStack.BackColor = p.SidebarBackground;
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
                isSelected ? p.SidebarActiveFore : p.SidebarText);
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
        AddNavItem(mainGroup, "attendance", "Yoklama", "Ders sonrası yoklama kayıtları ve girilmemiş oturumlar", "attendance", new PlaceholderPageView("Yoklama ve Devamsızlık", "Katıldı / Katılmadı / İptal-Muaf kayıtları ve girilmemiş yoklamalar listesi Aşama 5'te eklenecektir."));
        AddNavItem(mainGroup, "exams", "Sınavlar", "Yaklaşan sınav tarihleri ve sınav yerleri", "exams", new PlaceholderPageView("Sınav Takvimi", "Derse bağlı veya genel sınav takibi Aşama 5'te eklenecektir."));
        AddNavItem(mainGroup, "assignments", "Ödevler", "Teslim tarihi yaklaşan ödev ve görevler", "assignments", new PlaceholderPageView("Ödev ve Görevler", "Tamamlanma takipli ödev/görev yönetimi Aşama 5'te eklenecektir."));
        AddNavItem(mainGroup, "ai-import", "AI Program Aktar", "Ekran görüntüsü veya metinden ders programı aktarma", "ai-import", new PlaceholderPageView("Yapay Zekâ Program Aktarma", "Gemini API destekli otomatik ders programı ayrıştırma modülü Aşama 6'da eklenecektir."));

        AddNavItem(toolsGroup, "settings", "Ayarlar", "Hesap, tema ve varsayılan hatırlatma süresi", "settings", new PlaceholderPageView("Profil ve Ayarlar", "Varsayılan ders öncesi hatırlatma süresi ve hesap ayarları Aşama 5'te eklenecektir."));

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
