using System.Drawing.Drawing2D;
using AkilliAsistan.Core.Interfaces;
using AkilliAsistan.Desktop.Controls;
using AkilliAsistan.Desktop.Theme;
using AkilliAsistan.Desktop.Views;
using DevExpress.Utils;
using DevExpress.Utils.Svg;
using DevExpress.XtraBars.Navigation;
using DevExpress.XtraEditors;

namespace AkilliAsistan.Desktop.Forms;

/// <summary>
/// Sol AccordionControl + NavigationFrame mimarili ana uygulama penceresi.
/// </summary>
public sealed class MainForm : XtraForm
{
    private readonly DashboardView _dashboardView;
    private readonly IUserSession _session;
    private readonly AccordionControl _sidebar;
    private readonly NavigationFrame _navigationFrame;
    private readonly LabelControl _pageTitleLabel;
    private readonly LabelControl _pageSubtitleLabel;
    private readonly LabelControl _userNameLabel;
    private readonly LabelControl _userEmailLabel;
    private readonly SimpleButton _refreshButton;
    private readonly SimpleButton _primaryActionButton;
    private readonly NotifyIcon _trayIcon;
    private readonly Icon _appIcon;

    private readonly Dictionary<string, (NavigationPage Page, string Title, string Subtitle, string PrimaryActionText)> _pages = new();

    public MainForm(DashboardView dashboardView, IUserSession session)
    {
        _dashboardView = dashboardView;
        _session = session;

        Text = "Akıllı Ders ve Devamsızlık Asistanı";
        MinimumSize = new Size(1080, 700);
        Size = new Size(1280, 780);
        StartPosition = FormStartPosition.CenterScreen;
        _appIcon = DesignSystem.CreateAppIcon();
        Icon = _appIcon;
        DesignSystem.StyleForm(this);

        // Sol kenar paneli (Marka + AccordionControl + Kullanıcı alt bilgi)
        var leftContainer = new Panel
        {
            Dock = DockStyle.Left,
            Width = ThemeSpacing.SidebarWidth,
            BackColor = ThemePalette.SidebarBackground
        };

        var brandPanel = new Panel
        {
            Dock = DockStyle.Top,
            Height = ThemeSpacing.HeaderHeight,
            BackColor = ThemePalette.SidebarBackground,
            Padding = new Padding(ThemeSpacing.OuterMargin, 14, ThemeSpacing.OuterMargin, 14)
        };

        var accentBar = new Panel
        {
            Dock = DockStyle.Left,
            Width = 3,
            BackColor = ThemePalette.Primary
        };

        var brandTextStack = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            Padding = new Padding(10, 0, 0, 0),
            Margin = Padding.Empty,
            BackColor = ThemePalette.SidebarBackground
        };
        brandTextStack.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        brandTextStack.RowStyles.Add(new RowStyle(SizeType.Absolute, 24f));
        brandTextStack.RowStyles.Add(new RowStyle(SizeType.Absolute, 18f));

        var brandTitle = new LabelControl
        {
            Text = "Akıllı Asistan",
            Dock = DockStyle.Fill,
            AutoSizeMode = LabelAutoSizeMode.None
        };
        brandTitle.Appearance.Font = ThemeTypography.SectionTitle;
        brandTitle.Appearance.ForeColor = ThemePalette.TextPrimary;
        brandTitle.Appearance.Options.UseFont = true;
        brandTitle.Appearance.Options.UseForeColor = true;
        brandTitle.Appearance.TextOptions.VAlignment = VertAlignment.Center;

        var brandSubtitle = new LabelControl
        {
            Text = "Akademik Takip",
            Dock = DockStyle.Fill,
            AutoSizeMode = LabelAutoSizeMode.None
        };
        brandSubtitle.Appearance.Font = ThemeTypography.Caption;
        brandSubtitle.Appearance.ForeColor = ThemePalette.TextSecondary;
        brandSubtitle.Appearance.Options.UseFont = true;
        brandSubtitle.Appearance.Options.UseForeColor = true;
        brandSubtitle.Appearance.TextOptions.VAlignment = VertAlignment.Center;

        brandTextStack.Controls.Add(brandTitle, 0, 0);
        brandTextStack.Controls.Add(brandSubtitle, 0, 1);
        brandPanel.Controls.Add(brandTextStack);
        brandPanel.Controls.Add(accentBar);

        var brandDivider = new Panel
        {
            Dock = DockStyle.Top,
            Height = 1,
            BackColor = ThemePalette.Border
        };

        // Alt kullanıcı kartı
        var footerDivider = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 1,
            BackColor = ThemePalette.Border
        };

        var userFooter = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 60,
            BackColor = ThemePalette.SidebarBackground,
            Padding = new Padding(ThemeSpacing.OuterMargin, 12, ThemeSpacing.OuterMargin, 12)
        };

        var avatar = new Panel
        {
            Dock = DockStyle.Left,
            Width = 34,
            BackColor = ThemePalette.SidebarBackground
        };
        avatar.Paint += (_, e) =>
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using var brush = new SolidBrush(ThemePalette.PrimarySoft);
            e.Graphics.FillEllipse(brush, 0, 1, 32, 32);
            TextRenderer.DrawText(
                e.Graphics,
                GetUserInitials(),
                ThemeTypography.Caption,
                new Rectangle(0, 1, 32, 32),
                ThemePalette.Primary,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        };

        var userTextStack = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            Padding = new Padding(10, 0, 0, 0),
            Margin = Padding.Empty,
            BackColor = ThemePalette.SidebarBackground
        };
        userTextStack.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        userTextStack.RowStyles.Add(new RowStyle(SizeType.Absolute, 18f));
        userTextStack.RowStyles.Add(new RowStyle(SizeType.Absolute, 16f));

        _userNameLabel = new LabelControl
        {
            Text = _session.IsAuthenticated ? _session.CurrentUserFullName! : "Öğrenci Hesabı",
            Dock = DockStyle.Fill,
            AutoSizeMode = LabelAutoSizeMode.None
        };
        _userNameLabel.Appearance.Font = ThemeTypography.BodyStrong;
        _userNameLabel.Appearance.ForeColor = ThemePalette.TextPrimary;
        _userNameLabel.Appearance.Options.UseFont = true;
        _userNameLabel.Appearance.Options.UseForeColor = true;
        _userNameLabel.Appearance.TextOptions.Trimming = Trimming.EllipsisCharacter;

        _userEmailLabel = new LabelControl
        {
            Text = _session.IsAuthenticated ? _session.CurrentUserEmail! : "Önizleme oturumu",
            Dock = DockStyle.Fill,
            AutoSizeMode = LabelAutoSizeMode.None
        };
        _userEmailLabel.Appearance.Font = ThemeTypography.Caption;
        _userEmailLabel.Appearance.ForeColor = ThemePalette.TextSecondary;
        _userEmailLabel.Appearance.Options.UseFont = true;
        _userEmailLabel.Appearance.Options.UseForeColor = true;
        _userEmailLabel.Appearance.TextOptions.Trimming = Trimming.EllipsisCharacter;

        userTextStack.Controls.Add(_userNameLabel, 0, 0);
        userTextStack.Controls.Add(_userEmailLabel, 0, 1);
        userFooter.Controls.Add(userTextStack);
        userFooter.Controls.Add(avatar);

        _sidebar = new AccordionControl { Dock = DockStyle.Fill };
        DesignSystem.StyleSidebar(_sidebar);
        _sidebar.ElementClick += Sidebar_ElementClick;

        leftContainer.Controls.Add(_sidebar);
        leftContainer.Controls.Add(footerDivider);
        leftContainer.Controls.Add(userFooter);
        leftContainer.Controls.Add(brandDivider);
        leftContainer.Controls.Add(brandPanel);

        var verticalDivider = new Panel
        {
            Dock = DockStyle.Left,
            Width = 1,
            BackColor = ThemePalette.Border
        };

        // Sağ alan (Üst başlık + NavigationFrame)
        var rightContainer = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = ThemePalette.PageBackground
        };

        var headerPanel = new Panel
        {
            Dock = DockStyle.Top,
            Height = ThemeSpacing.HeaderHeight,
            BackColor = ThemePalette.Surface,
            Padding = new Padding(ThemeSpacing.OuterMargin, 10, ThemeSpacing.OuterMargin, 10)
        };

        var headerDivider = new Panel
        {
            Dock = DockStyle.Top,
            Height = 1,
            BackColor = ThemePalette.Border
        };

        var titleStack = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            BackColor = ThemePalette.Surface,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        titleStack.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        titleStack.RowStyles.Add(new RowStyle(SizeType.Absolute, 32f));
        titleStack.RowStyles.Add(new RowStyle(SizeType.Absolute, 20f));

        _pageTitleLabel = new LabelControl
        {
            Dock = DockStyle.Fill,
            AutoSizeMode = LabelAutoSizeMode.None
        };
        _pageTitleLabel.Appearance.Font = ThemeTypography.PageTitle;
        _pageTitleLabel.Appearance.ForeColor = ThemePalette.TextPrimary;
        _pageTitleLabel.Appearance.Options.UseFont = true;
        _pageTitleLabel.Appearance.Options.UseForeColor = true;
        _pageTitleLabel.Appearance.TextOptions.VAlignment = VertAlignment.Center;

        _pageSubtitleLabel = new LabelControl
        {
            Dock = DockStyle.Fill,
            AutoSizeMode = LabelAutoSizeMode.None
        };
        _pageSubtitleLabel.Appearance.Font = ThemeTypography.Caption;
        _pageSubtitleLabel.Appearance.ForeColor = ThemePalette.TextSecondary;
        _pageSubtitleLabel.Appearance.Options.UseFont = true;
        _pageSubtitleLabel.Appearance.Options.UseForeColor = true;
        _pageSubtitleLabel.Appearance.TextOptions.VAlignment = VertAlignment.Center;

        titleStack.Controls.Add(_pageTitleLabel, 0, 0);
        titleStack.Controls.Add(_pageSubtitleLabel, 0, 1);

        var actionsFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            Width = 248,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            BackColor = ThemePalette.Surface,
            Padding = new Padding(0, 9, 0, 0)
        };

        _primaryActionButton = new SimpleButton
        {
            Text = "Yeni Ders",
            Width = 122,
            Margin = Padding.Empty
        };
        _primaryActionButton.ImageOptions.SvgImage = SvgIcons.PlusWhite;
        _primaryActionButton.ImageOptions.SvgImageSize = new Size(14, 14);
        _primaryActionButton.ImageOptions.ImageToTextAlignment = ImageAlignToText.LeftCenter;
        _primaryActionButton.ImageOptions.ImageToTextIndent = 6;
        DesignSystem.StylePrimaryButton(_primaryActionButton);
        _primaryActionButton.Click += (_, _) =>
            XtraMessageBox.Show(this, "Hızlı ekleme formları Aşama 5 modüllerinde bağlanacaktır.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);

        _refreshButton = new SimpleButton
        {
            Text = "Yenile",
            Width = 96,
            Margin = new Padding(0, 0, ThemeSpacing.ItemGap, 0)
        };
        _refreshButton.ImageOptions.SvgImage = SvgIcons.Refresh;
        _refreshButton.ImageOptions.SvgImageSize = new Size(14, 14);
        _refreshButton.ImageOptions.ImageToTextAlignment = ImageAlignToText.LeftCenter;
        _refreshButton.ImageOptions.ImageToTextIndent = 6;
        DesignSystem.StyleSecondaryButton(_refreshButton);
        _refreshButton.Click += async (_, _) => await _dashboardView.RefreshDataAsync();

        actionsFlow.Controls.Add(_primaryActionButton);
        actionsFlow.Controls.Add(_refreshButton);

        headerPanel.Controls.Add(titleStack);
        headerPanel.Controls.Add(actionsFlow);

        _navigationFrame = new NavigationFrame
        {
            Dock = DockStyle.Fill,
            AllowTransitionAnimation = DefaultBoolean.False,
            BackColor = ThemePalette.PageBackground
        };

        rightContainer.Controls.Add(_navigationFrame);
        rightContainer.Controls.Add(headerDivider);
        rightContainer.Controls.Add(headerPanel);

        Controls.Add(rightContainer);
        Controls.Add(verticalDivider);
        Controls.Add(leftContainer);

        // Sistem tepsisi iskeleti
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

        BuildNavigation();
        NavigateTo("dashboard");
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _trayIcon.Visible = false;
        _trayIcon.Dispose();
        _appIcon.Dispose();
        base.OnFormClosed(e);
    }

    private string GetUserInitials()
    {
        if (!_session.IsAuthenticated || string.IsNullOrWhiteSpace(_session.CurrentUserFullName))
        {
            return "ÖH";
        }

        var parts = _session.CurrentUserFullName.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length >= 2
            ? $"{parts[0][0]}{parts[^1][0]}".ToUpperInvariant()
            : parts[0][0].ToString().ToUpperInvariant();
    }

    private void RestoreFromTray()
    {
        Show();
        WindowState = FormWindowState.Normal;
        Activate();
    }

    private void BuildNavigation()
    {
        var academicGroup = new AccordionControlElement
        {
            Style = ElementStyle.Group,
            Text = "AKADEMİK",
            Expanded = true
        };

        var toolsGroup = new AccordionControlElement
        {
            Style = ElementStyle.Group,
            Text = "ARAÇLAR",
            Expanded = true
        };

        AddNavItem(academicGroup, "dashboard", "Genel Bakış", "Bugünkü dersler, devamsızlık özeti ve yaklaşan etkinlikler", "Yeni Ders", SvgIcons.Dashboard, _dashboardView);
        AddNavItem(academicGroup, "courses", "Dersler", "Ders listesi ve devamsızlık sınır tanımları", "Yeni Ders", SvgIcons.Courses, new PlaceholderPageView("Ders Yönetimi", "Ders ekleme, düzenleme ve devamsızlık sınırı (%) tanımlama ekranı Aşama 5'te eklenecektir."));
        AddNavItem(academicGroup, "schedule", "Haftalık Program", "Günlük ders saatleri, sınıf ve oturum bazlı hatırlatma süreleri", "Oturum Ekle", SvgIcons.Schedule, new PlaceholderPageView("Haftalık Ders Programı", "Çakışma kontrollü haftalık ders programı ekranı Aşama 5'te eklenecektir."));
        AddNavItem(academicGroup, "attendance", "Yoklama", "Ders sonrası yoklama kayıtları ve girilmemiş oturumlar", "Yoklama Gir", SvgIcons.Attendance, new PlaceholderPageView("Yoklama ve Devamsızlık", "Katıldı / Katılmadı / İptal-Muaf kayıtları ve girilmemiş yoklamalar listesi Aşama 5'te eklenecektir."));
        AddNavItem(academicGroup, "exams", "Sınavlar", "Yaklaşan sınav tarihleri ve sınav yerleri", "Sınav Ekle", SvgIcons.Exams, new PlaceholderPageView("Sınav Takvimi", "Derse bağlı veya genel sınav takibi Aşama 5'te eklenecektir."));
        AddNavItem(academicGroup, "assignments", "Ödevler", "Teslim tarihi yaklaşan ödev ve görevler", "Ödev Ekle", SvgIcons.Assignments, new PlaceholderPageView("Ödev ve Görevler", "Tamamlanma takipli ödev/görev yönetimi Aşama 5'te eklenecektir."));

        AddNavItem(toolsGroup, "ai-import", "AI Program Aktar", "Ekran görüntüsü veya metinden ders programı aktarma", "Görsel Seç", SvgIcons.AiImport, new PlaceholderPageView("Yapay Zekâ Program Aktarma", "Gemini API destekli otomatik ders programı ayrıştırma modülü Aşama 6'da eklenecektir."));
        AddNavItem(toolsGroup, "settings", "Ayarlar", "Hesap, varsayılan hatırlatma süresi ve bildirim tercihleri", "Kaydet", SvgIcons.Settings, new PlaceholderPageView("Profil ve Ayarlar", "Varsayılan ders öncesi hatırlatma süresi ve hesap ayarları Aşama 5'te eklenecektir."));

        _sidebar.Elements.Add(academicGroup);
        _sidebar.Elements.Add(toolsGroup);

        if (academicGroup.Elements.Count > 0)
        {
            _sidebar.SelectedElement = academicGroup.Elements[0];
        }
    }

    private void AddNavItem(
        AccordionControlElement group,
        string key,
        string caption,
        string subtitle,
        string primaryActionText,
        SvgImage icon,
        Control view)
    {
        var item = new AccordionControlElement
        {
            Style = ElementStyle.Item,
            Text = caption,
            Tag = key,
            Height = 40
        };
        item.ImageOptions.SvgImage = icon;
        item.ImageOptions.SvgImageSize = new Size(16, 16);
        group.Elements.Add(item);

        var page = new NavigationPage
        {
            Caption = caption,
            Tag = key
        };
        view.Dock = DockStyle.Fill;
        page.Controls.Add(view);
        _navigationFrame.Pages.Add(page);

        _pages[key] = (page, caption, subtitle, primaryActionText);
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

        _navigationFrame.SelectedPage = entry.Page;
        _pageTitleLabel.Text = entry.Title;
        _pageSubtitleLabel.Text = entry.Subtitle;
        _primaryActionButton.Text = entry.PrimaryActionText;
    }
}
