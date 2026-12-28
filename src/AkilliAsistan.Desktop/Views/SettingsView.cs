using AkilliAsistan.Core.Exceptions;
using AkilliAsistan.Core.Interfaces;
using AkilliAsistan.Desktop.Controls;
using AkilliAsistan.Desktop.Theme;
using AkilliAsistan.Services.Interfaces;
using DevExpress.Utils;
using DevExpress.XtraEditors;

namespace AkilliAsistan.Desktop.Views;

/// <summary>
/// Profil bilgisi, varsayılan ders öncesi hatırlatma süresi, tema ve oturum ayarları ekranı.
/// </summary>
public sealed class SettingsView : XtraUserControl
{
    private readonly IUserSession _session;
    private readonly IAuthService? _authService;

    private readonly LabelControl _accountTitle;
    private readonly LabelControl _nameValue;
    private readonly LabelControl _emailValue;
    private readonly LabelControl _reminderLabel;
    private readonly SpinEdit _reminderSpin;
    private readonly SimpleButton _saveReminderBtn;
    private readonly SimpleButton _testNotificationBtn;
    private readonly LabelControl _statusLabel;

    private readonly LabelControl _appTitle;
    private readonly LabelControl _themeInfo;
    private readonly SimpleButton _darkThemeBtn;
    private readonly SimpleButton _lightThemeBtn;
    private readonly SimpleButton _exportPdfBtn;
    private readonly SimpleButton _logoutBtn;

    public event EventHandler? SettingsUpdated;
    public event EventHandler? LogoutRequested;
    public event EventHandler? TestNotificationRequested;
    public event EventHandler? ExportPdfRequested;

    public SettingsView(IUserSession session, IAuthService? authService = null)
    {
        _session = session;
        _authService = authService;

        Dock = DockStyle.Fill;
        Padding = new Padding(ThemeSpacing.OuterMargin, 8, ThemeSpacing.OuterMargin, ThemeSpacing.OuterMargin);

        var grid = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 320,
            ColumnCount = 2,
            RowCount = 1,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55f));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45f));
        grid.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

        // Sol Kart: Hesap ve Hatırlatma Ayarları
        var accountCard = new ModernCardPanel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, ThemeSpacing.ItemGap, 0) };
        var accBody = new Panel { Dock = DockStyle.Fill };

        _accountTitle = CreateSectionTitle("Hesap ve Bildirim Tercihleri");

        _nameValue = CreateInfoLine("Ad Soyad: -");
        _emailValue = CreateInfoLine("E-posta: -");

        _reminderLabel = new LabelControl
        {
            Text = "Varsayılan Ders Öncesi Hatırlatma Süresi (dakika)",
            Dock = DockStyle.Top,
            AutoSizeMode = LabelAutoSizeMode.None,
            Height = 24,
            Padding = new Padding(0, 8, 0, 0)
        };
        _reminderLabel.Appearance.Font = ThemeTypography.BodyStrong;
        _reminderLabel.Appearance.Options.UseFont = true;
        _reminderLabel.Appearance.Options.UseForeColor = true;
        _reminderLabel.Appearance.TextOptions.HotkeyPrefix = HKeyPrefix.None;

        var reminderRow = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 46,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = true,
            Padding = new Padding(0, 6, 0, 4)
        };
        _reminderSpin = new SpinEdit { Width = 110, Margin = new Padding(0, 0, 10, 0) };
        _reminderSpin.Properties.MinValue = 0;
        _reminderSpin.Properties.MaxValue = 240;
        _reminderSpin.Properties.IsFloatValue = false;
        _reminderSpin.EditValue = 60;

        _saveReminderBtn = new SimpleButton
        {
            Text = "Ayarları Kaydet",
            Width = 136,
            Margin = new Padding(0, 0, 8, 0),
            AllowFocus = false
        };
        _saveReminderBtn.Click += async (_, _) => await SaveReminderAsync();

        _testNotificationBtn = new SimpleButton
        {
            Text = "Bildirim Testi",
            Width = 132,
            Margin = Padding.Empty,
            AllowFocus = false
        };
        _testNotificationBtn.ImageOptions.SvgImageSize = new Size(14, 14);
        _testNotificationBtn.Click += (_, _) => TestNotificationRequested?.Invoke(this, EventArgs.Empty);

        reminderRow.Controls.Add(_reminderSpin);
        reminderRow.Controls.Add(_saveReminderBtn);
        reminderRow.Controls.Add(_testNotificationBtn);

        _statusLabel = new LabelControl
        {
            Dock = DockStyle.Top,
            AutoSizeMode = LabelAutoSizeMode.Vertical,
            Visible = false,
            Padding = new Padding(0, 8, 0, 0)
        };
        _statusLabel.Appearance.Font = ThemeTypography.Caption;
        _statusLabel.Appearance.Options.UseFont = true;
        _statusLabel.Appearance.Options.UseForeColor = true;

        accBody.Controls.Add(_statusLabel);
        accBody.Controls.Add(reminderRow);
        accBody.Controls.Add(_reminderLabel);
        accBody.Controls.Add(_emailValue);
        accBody.Controls.Add(_nameValue);
        accBody.Controls.Add(_accountTitle);
        accountCard.Controls.Add(accBody);

        // Sağ Kart: Görünüm ve Oturum
        var appCard = new ModernCardPanel { Dock = DockStyle.Fill, Margin = Padding.Empty };
        var appBody = new Panel { Dock = DockStyle.Fill };

        _appTitle = CreateSectionTitle("Görünüm ve Oturum");
        _themeInfo = CreateInfoLine("Uygulama, pencere kapatıldığında sistem tepsisinde arka planda çalışmaya devam eder.");

        var btnPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 132,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = true,
            Padding = new Padding(0, 10, 0, 0)
        };

        _darkThemeBtn = new SimpleButton { Text = "Nötr Antrasit (Koyu)", Width = 160, Margin = new Padding(0, 0, 8, 8), AllowFocus = false };
        _darkThemeBtn.Click += (_, _) => ThemePalette.SetMode(AppThemeMode.Dark);

        _lightThemeBtn = new SimpleButton { Text = "Sıcak Kağıt (Açık)", Width = 152, Margin = new Padding(0, 0, 8, 8), AllowFocus = false };
        _lightThemeBtn.Click += (_, _) => ThemePalette.SetMode(AppThemeMode.Light);

        _exportPdfBtn = new SimpleButton { Text = "PDF Rapor İndir", Width = 160, Margin = new Padding(0, 0, 8, 8), AllowFocus = false };
        _exportPdfBtn.ImageOptions.SvgImageSize = new Size(14, 14);
        _exportPdfBtn.Click += (_, _) => ExportPdfRequested?.Invoke(this, EventArgs.Empty);

        _logoutBtn = new SimpleButton { Text = "Oturumu Kapat", Width = 132, Margin = new Padding(0, 0, 0, 8), AllowFocus = false };
        _logoutBtn.Click += (_, _) => LogoutRequested?.Invoke(this, EventArgs.Empty);

        btnPanel.Controls.Add(_darkThemeBtn);
        btnPanel.Controls.Add(_lightThemeBtn);
        btnPanel.Controls.Add(_exportPdfBtn);
        btnPanel.Controls.Add(_logoutBtn);

        appBody.Controls.Add(btnPanel);
        appBody.Controls.Add(_themeInfo);
        appBody.Controls.Add(_appTitle);
        appCard.Controls.Add(appBody);

        grid.Controls.Add(accountCard, 0, 0);
        grid.Controls.Add(appCard, 1, 0);
        Controls.Add(grid);

        ApplyTheme();
        ThemePalette.AttachLazyTheme(this, ApplyTheme);
    }

    private void ApplyTheme()
    {
        var p = ThemePalette.Current;
        BackColor = p.PageBackground;
        Controls[0].BackColor = p.PageBackground;

        _accountTitle.Parent!.BackColor = p.Surface;
        _reminderSpin.Parent!.BackColor = p.Surface;
        _appTitle.Parent!.BackColor = p.Surface;
        _darkThemeBtn.Parent!.BackColor = p.Surface;

        _accountTitle.Appearance.ForeColor = p.TextPrimary;
        _appTitle.Appearance.ForeColor = p.TextPrimary;
        _nameValue.Appearance.ForeColor = p.TextSecondary;
        _emailValue.Appearance.ForeColor = p.TextSecondary;
        _themeInfo.Appearance.ForeColor = p.TextSecondary;
        _reminderLabel.Appearance.ForeColor = p.TextPrimary;
        _statusLabel.Appearance.ForeColor = p.SafeFore;

        DesignSystem.StyleInput(_reminderSpin);
        DesignSystem.StylePrimaryButton(_saveReminderBtn);
        DesignSystem.StyleSecondaryButton(_testNotificationBtn);
        _testNotificationBtn.ImageOptions.SvgImage = SvgIcons.Get("bell", p.TextPrimary);

        bool isDark = ThemePalette.CurrentMode == AppThemeMode.Dark;
        StyleThemeOptionButton(_darkThemeBtn, isSelected: isDark);
        StyleThemeOptionButton(_lightThemeBtn, isSelected: !isDark);

        DesignSystem.StylePrimaryButton(_exportPdfBtn);
        _exportPdfBtn.ImageOptions.SvgImage = SvgIcons.Get("file-pdf", Color.White);
        DesignSystem.StyleDangerButton(_logoutBtn);
    }

    private static void StyleThemeOptionButton(SimpleButton btn, bool isSelected)
    {
        if (isSelected)
        {
            DesignSystem.StyleSoftActiveButton(btn);
        }
        else
        {
            DesignSystem.StyleSecondaryButton(btn);
        }
    }

    public async Task RefreshDataAsync()
    {
        if (!_session.IsAuthenticated || _authService is null) return;

        var profile = await _authService.GetProfileAsync(_session.CurrentUserId!.Value);
        _nameValue.Text = $"Ad Soyad: {profile.FullName}";
        _emailValue.Text = $"E-posta: {profile.Email}";
        _reminderSpin.EditValue = profile.DefaultReminderMinutes;
        _statusLabel.Visible = false;
    }

    private async Task SaveReminderAsync()
    {
        if (!_session.IsAuthenticated || _authService is null) return;

        try
        {
            int mins = Convert.ToInt32(_reminderSpin.EditValue ?? 60);
            await _authService.UpdateDefaultReminderAsync(_session.CurrentUserId!.Value, mins);
            _statusLabel.Text = $"Varsayılan hatırlatma süresi {mins} dakika olarak kaydedildi.";
            _statusLabel.Appearance.ForeColor = ThemePalette.SafeFore;
            _statusLabel.Visible = true;
            SettingsUpdated?.Invoke(this, EventArgs.Empty);
        }
        catch (DomainException ex)
        {
            _statusLabel.Text = ex.Message;
            _statusLabel.Appearance.ForeColor = ThemePalette.CriticalFore;
            _statusLabel.Visible = true;
        }
    }

    private static LabelControl CreateSectionTitle(string text)
    {
        var label = new LabelControl { Text = text, Dock = DockStyle.Top, AutoSizeMode = LabelAutoSizeMode.None, Height = 30 };
        label.Appearance.Font = ThemeTypography.SectionTitle;
        label.Appearance.Options.UseFont = true;
        label.Appearance.Options.UseForeColor = true;
        return label;
    }

    private static LabelControl CreateInfoLine(string text)
    {
        var label = new LabelControl { Text = text, Dock = DockStyle.Top, AutoSizeMode = LabelAutoSizeMode.Vertical, Padding = new Padding(0, 4, 0, 6) };
        label.Appearance.Font = ThemeTypography.Body;
        label.Appearance.Options.UseFont = true;
        label.Appearance.Options.UseForeColor = true;
        return label;
    }
}
