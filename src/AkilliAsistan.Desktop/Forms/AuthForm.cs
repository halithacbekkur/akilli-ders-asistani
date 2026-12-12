using System.Drawing.Drawing2D;
using AkilliAsistan.Core.Exceptions;
using AkilliAsistan.Core.Interfaces;
using AkilliAsistan.Desktop.Controls;
using AkilliAsistan.Desktop.Infrastructure;
using AkilliAsistan.Desktop.Theme;
using AkilliAsistan.Services.DTOs;
using AkilliAsistan.Services.Interfaces;
using DevExpress.Utils;
using DevExpress.Utils.Svg;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;

namespace AkilliAsistan.Desktop.Forms;

/// <summary>
/// Slate & Deep Teal tasarım sistemine uygun, duyarlı (responsive) birleşik kart yapılı
/// Giriş ve Kayıt penceresi. BCrypt + Windows DPAPI oturum yönetimiyle çalışır.
/// </summary>
public sealed class AuthForm : XtraForm
{
    private const int DefaultClientWidth = 980;
    private const int DefaultClientHeight = 656;
    private const int MinCardWidth = 980;
    private const int MaxCardWidth = 1140;
    private const int MinCardHeight = 640;
    private const int MaxCardHeight = 684;
    private const int MaxFormColumnWidth = 500;
    private const int InputHeight = 38;
    private const int SubmitButtonHeight = 44;
    private const int FieldGroupHeight = 62;
    private const int TwoColumnMinWidth = 420;
    private const int TwoColumnGap = 12;

    private static readonly Font CaptionUnderlineFont = new(ThemeTypography.Caption, FontStyle.Underline);

    private readonly IAuthService _authService;
    private readonly IUserSession _session;

    private readonly DoubleBufferedPanel _canvasPanel;
    private readonly DoubleBufferedPanel _cardShell;
    private readonly Panel _brandHost;
    private readonly DoubleBufferedPanel _brandPanel;
    private readonly Panel _rightPanel;
    private readonly Panel _formColumn;
    private readonly Panel _tabHeaderPanel;
    private readonly Panel _toggleHost;
    private readonly SimpleButton _themeToggleButton;
    private readonly LabelControl _loginTabLabel;
    private readonly LabelControl _registerTabLabel;
    private readonly Panel _headingPanel;
    private readonly Panel _fieldsPanel;
    private readonly Panel _optionsRow;
    private readonly LabelControl _forgotPasswordLink;
    private readonly LabelControl _formTitleLabel;
    private readonly LabelControl _formSubtitleLabel;
    private readonly List<Panel> _fieldWrappers = new();
    private readonly List<LabelControl> _fieldLabels = new();
    private readonly LabelControl _kvkkDetailLink;

    private readonly Panel _firstNameGroup;
    private readonly TextEdit _firstNameEdit;
    private readonly Panel _lastNameGroup;
    private readonly TextEdit _lastNameEdit;
    private readonly Panel _emailGroup;
    private readonly TextEdit _emailEdit;
    private readonly Panel _passwordGroup;
    private readonly ButtonEdit _passwordEdit;
    private readonly EditorButton _eyeButton;
    private readonly Panel _strengthPanel;
    private readonly LabelControl _passwordHintLabel;
    private readonly Panel _confirmPasswordGroup;
    private readonly TextEdit _confirmPasswordEdit;
    private readonly LabelControl _confirmMismatchLabel;
    private readonly LabelControl _capsLockLabel;
    private readonly CheckEdit _rememberMeCheck;
    private readonly Panel _kvkkRow;
    private readonly CheckEdit _kvkkCheck;

    private readonly LabelControl _errorLabel;
    private readonly SimpleButton _submitButton;
    private readonly Panel _switchModeRow;
    private readonly LabelControl _switchModePrefixLabel;
    private readonly LabelControl _switchModeLinkLabel;
    private readonly Icon _appIcon;

    private bool _isRegisterMode;
    private bool _passwordVisible;
    private bool _isBusy;
    private int _passwordStrengthLevel;
    private bool _isCardMode;

    public AuthForm(IAuthService authService, IUserSession session)
    {
        _authService = authService;
        _session = session;

        Text = "Akıllı Asistan — Oturum Aç";
        FormBorderStyle = FormBorderStyle.Sizable;
        MaximizeBox = true;
        MinimizeBox = true;
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(920, 640);
        ClientSize = new Size(DefaultClientWidth, DefaultClientHeight);
        _appIcon = DesignSystem.CreateAppIcon();
        Icon = _appIcon;
        DesignSystem.StyleForm(this);

        // Dış sayfa zemini (tam ekranda birleşik kartı ortalar)
        _canvasPanel = new DoubleBufferedPanel
        {
            Dock = DockStyle.Fill,
            BackColor = ThemePalette.PageBackground
        };
        _canvasPanel.Paint += CanvasPanel_Paint;
        _canvasPanel.Resize += (_, _) => UpdateResponsiveLayout();

        // Birleşik iki sütunlu ana kart
        _cardShell = new DoubleBufferedPanel
        {
            BackColor = ThemePalette.Surface
        };

        // Sol içe gömülü yuvarlatılmış marka paneli
        _brandHost = new Panel
        {
            Dock = DockStyle.Left,
            Width = 420,
            Padding = new Padding(14),
            BackColor = ThemePalette.Surface
        };

        _brandPanel = new DoubleBufferedPanel
        {
            Dock = DockStyle.Fill,
            BackColor = ThemePalette.Surface
        };
        _brandPanel.Paint += BrandPanel_Paint;
        _brandPanel.Resize += (_, _) => _brandPanel.Invalidate();
        _brandHost.Controls.Add(_brandPanel);

        // Sağ form alanı ve dengeli genişlikte iç sütun
        _rightPanel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = ThemePalette.Surface
        };
        _rightPanel.Resize += (_, _) => LayoutRightColumn();

        _formColumn = new Panel
        {
            BackColor = ThemePalette.Surface
        };

        // Alt çizgili sade sekme çubuğu + sağ üstte canlı tema değiştirici
        _tabHeaderPanel = new Panel
        {
            Dock = DockStyle.Top,
            Height = 42,
            BackColor = ThemePalette.Surface
        };
        _tabHeaderPanel.Paint += TabHeaderPanel_Paint;

        _loginTabLabel = new LabelControl
        {
            Text = "Oturum Aç",
            AutoSizeMode = LabelAutoSizeMode.None,
            Location = new Point(0, 0),
            Size = new Size(116, 38),
            Cursor = Cursors.Hand
        };
        _loginTabLabel.Appearance.TextOptions.HAlignment = HorzAlignment.Center;
        _loginTabLabel.Appearance.TextOptions.VAlignment = VertAlignment.Center;
        _loginTabLabel.Click += (_, _) => SetMode(registerMode: false);
        AttachTabHover(_loginTabLabel, isRegisterTab: false);

        _registerTabLabel = new LabelControl
        {
            Text = "Kayıt Ol",
            AutoSizeMode = LabelAutoSizeMode.None,
            Location = new Point(122, 0),
            Size = new Size(106, 38),
            Cursor = Cursors.Hand
        };
        _registerTabLabel.Appearance.TextOptions.HAlignment = HorzAlignment.Center;
        _registerTabLabel.Appearance.TextOptions.VAlignment = VertAlignment.Center;
        _registerTabLabel.Click += (_, _) => SetMode(registerMode: true);
        AttachTabHover(_registerTabLabel, isRegisterTab: true);

        _themeToggleButton = new SimpleButton
        {
            Dock = DockStyle.Fill,
            AllowFocus = false
        };
        _themeToggleButton.ImageOptions.SvgImageSize = new Size(14, 14);
        _themeToggleButton.ImageOptions.ImageToTextAlignment = ImageAlignToText.LeftCenter;
        _themeToggleButton.ImageOptions.ImageToTextIndent = 6;
        _themeToggleButton.Click += (_, _) => ThemePalette.ToggleMode();

        _toggleHost = new Panel
        {
            Dock = DockStyle.Right,
            Width = 124,
            Padding = new Padding(0, 2, 0, 6),
            BackColor = ThemePalette.Surface
        };
        _toggleHost.Controls.Add(_themeToggleButton);

        _tabHeaderPanel.Controls.Add(_toggleHost);
        _tabHeaderPanel.Controls.Add(_loginTabLabel);
        _tabHeaderPanel.Controls.Add(_registerTabLabel);

        // Başlık ve açıklama
        _headingPanel = new Panel
        {
            Dock = DockStyle.Top,
            Height = 76,
            BackColor = ThemePalette.Surface,
            Padding = new Padding(0, 16, 0, 8)
        };

        _formTitleLabel = new LabelControl
        {
            Dock = DockStyle.Top,
            AutoSizeMode = LabelAutoSizeMode.None,
            Height = 32
        };
        _formTitleLabel.Appearance.Font = ThemeTypography.PageTitle;
        _formTitleLabel.Appearance.ForeColor = ThemePalette.TextPrimary;
        _formTitleLabel.Appearance.Options.UseFont = true;
        _formTitleLabel.Appearance.Options.UseForeColor = true;

        _formSubtitleLabel = new LabelControl
        {
            Dock = DockStyle.Top,
            AutoSizeMode = LabelAutoSizeMode.None,
            Height = 20,
            Padding = new Padding(0, 2, 0, 0)
        };
        _formSubtitleLabel.Appearance.Font = ThemeTypography.Caption;
        _formSubtitleLabel.Appearance.ForeColor = ThemePalette.TextSecondary;
        _formSubtitleLabel.Appearance.Options.UseFont = true;
        _formSubtitleLabel.Appearance.Options.UseForeColor = true;

        _headingPanel.Controls.Add(_formSubtitleLabel);
        _headingPanel.Controls.Add(_formTitleLabel);

        // Form alanları (responsive 2-sütun / 1-sütun akış)
        _fieldsPanel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = ThemePalette.Surface,
            AutoScroll = true
        };
        _fieldsPanel.Resize += (_, _) => LayoutFields();

        (_firstNameGroup, _firstNameEdit) = CreateTextField("Ad", "Örn. Halit");
        (_lastNameGroup, _lastNameEdit) = CreateTextField("Soyad", "Örn. Hacbekkur");
        (_emailGroup, _emailEdit) = CreateTextField("E-posta Adresi", "ogrenci@eposta.com");

        _firstNameEdit.EditValueChanged += (_, _) => ClearFieldError(_firstNameEdit);
        _lastNameEdit.EditValueChanged += (_, _) => ClearFieldError(_lastNameEdit);
        _emailEdit.EditValueChanged += (_, _) => ClearFieldError(_emailEdit);

        // Şifre alanı + göz ikonu
        _passwordEdit = new ButtonEdit { Dock = DockStyle.Top };
        _passwordEdit.Properties.NullValuePrompt = "••••••••";
        _passwordEdit.Properties.NullValuePromptShowForEmptyValue = true;
        _passwordEdit.Properties.UseSystemPasswordChar = true;
        _passwordEdit.Properties.Buttons.Clear();
        _eyeButton = new EditorButton(ButtonPredefines.Glyph);
        _eyeButton.ImageOptions.SvgImage = SvgIcons.Get("eye", ThemePalette.TextSecondary);
        _eyeButton.ImageOptions.SvgImageSize = new Size(16, 16);
        _eyeButton.ToolTip = "Şifreyi göster / gizle";
        _passwordEdit.Properties.Buttons.Add(_eyeButton);
        _passwordEdit.ButtonClick += (_, _) => TogglePasswordVisibility();
        _passwordEdit.KeyDown += (_, _) => UpdateCapsLockWarning();
        _passwordEdit.Enter += (_, _) => UpdateCapsLockWarning();
        _passwordEdit.EditValueChanged += (_, _) =>
        {
            ClearFieldError(_passwordEdit);
            UpdatePasswordStrength();
            UpdateConfirmMismatch();
        };
        StyleAuthInput(_passwordEdit);

        _passwordGroup = WrapField("Şifre", _passwordEdit);

        // Şifre (Tekrar) — uygun genişlikte Şifre ile yan yana yerleşir
        _confirmPasswordEdit = new TextEdit { Dock = DockStyle.Top };
        _confirmPasswordEdit.Properties.NullValuePrompt = "••••••••";
        _confirmPasswordEdit.Properties.NullValuePromptShowForEmptyValue = true;
        _confirmPasswordEdit.Properties.UseSystemPasswordChar = true;
        _confirmPasswordEdit.EditValueChanged += (_, _) => UpdateConfirmMismatch();
        _confirmPasswordEdit.Leave += (_, _) => UpdateConfirmMismatch();
        StyleAuthInput(_confirmPasswordEdit);
        _confirmPasswordGroup = WrapField("Şifre (Tekrar)", _confirmPasswordEdit);

        // 3 segmentli gerçek zamanlı şifre güç çubuğu
        _strengthPanel = new Panel
        {
            Height = 18,
            BackColor = ThemePalette.Surface
        };
        _strengthPanel.Paint += StrengthPanel_Paint;

        _passwordHintLabel = new LabelControl
        {
            Text = "En az 8 karakter; rakam ve büyük/küçük harf önerilir.",
            AutoSizeMode = LabelAutoSizeMode.None,
            Height = 18
        };
        _passwordHintLabel.Appearance.Font = ThemeTypography.Caption;
        _passwordHintLabel.Appearance.ForeColor = ThemePalette.TextSecondary;
        _passwordHintLabel.Appearance.Options.UseFont = true;
        _passwordHintLabel.Appearance.Options.UseForeColor = true;

        _confirmMismatchLabel = new LabelControl
        {
            Text = "Şifreler eşleşmiyor.",
            AutoSizeMode = LabelAutoSizeMode.None,
            Height = 18,
            Visible = false
        };
        _confirmMismatchLabel.Appearance.Font = ThemeTypography.Caption;
        _confirmMismatchLabel.Appearance.ForeColor = ThemePalette.CriticalFore;
        _confirmMismatchLabel.Appearance.Options.UseFont = true;
        _confirmMismatchLabel.Appearance.Options.UseForeColor = true;

        _capsLockLabel = new LabelControl
        {
            Text = "Caps Lock açık — büyük harf yazılıyor.",
            AutoSizeMode = LabelAutoSizeMode.None,
            Height = 18,
            Visible = false
        };
        _capsLockLabel.Appearance.Font = ThemeTypography.Caption;
        _capsLockLabel.Appearance.ForeColor = ThemePalette.WarningFore;
        _capsLockLabel.Appearance.Options.UseFont = true;
        _capsLockLabel.Appearance.Options.UseForeColor = true;

        // Giriş satırı: solda "Oturumumu hatırla", sağda "Şifremi Unuttum"
        _optionsRow = new Panel
        {
            Height = 28,
            BackColor = ThemePalette.Surface
        };

        _rememberMeCheck = new CheckEdit
        {
            Text = "Oturumumu hatırla",
            Checked = false,
            Dock = DockStyle.Fill
        };
        _rememberMeCheck.Properties.Appearance.Font = ThemeTypography.Body;
        _rememberMeCheck.Properties.Appearance.Options.UseFont = true;
        DesignSystem.StyleCheckEdit(_rememberMeCheck);

        _forgotPasswordLink = new LabelControl
        {
            Text = "Şifremi Unuttum",
            Dock = DockStyle.Right,
            AutoSizeMode = LabelAutoSizeMode.Horizontal,
            Cursor = Cursors.Hand,
            Padding = new Padding(8, 4, 0, 0)
        };
        _forgotPasswordLink.Appearance.Font = ThemeTypography.Caption;
        _forgotPasswordLink.Appearance.ForeColor = ThemePalette.Primary;
        _forgotPasswordLink.Appearance.Options.UseFont = true;
        _forgotPasswordLink.Appearance.Options.UseForeColor = true;
        AttachLinkHover(_forgotPasswordLink);
        _forgotPasswordLink.Click += (_, _) => ShowForgotPasswordDialog();

        _optionsRow.Controls.Add(_rememberMeCheck);
        _optionsRow.Controls.Add(_forgotPasswordLink);

        // KVKK ve Kullanım Koşulları onayı (Kayıt Ol sekmesinde zorunlu)
        _kvkkRow = new Panel
        {
            Height = 28,
            BackColor = ThemePalette.Surface
        };

        _kvkkCheck = new CheckEdit
        {
            Text = "Gizlilik ve Kullanım Koşulları'nı okudum, kabul ediyorum.",
            Checked = false,
            Dock = DockStyle.Fill
        };
        _kvkkCheck.Properties.Appearance.Font = ThemeTypography.Caption;
        _kvkkCheck.Properties.Appearance.Options.UseFont = true;
        DesignSystem.StyleCheckEdit(_kvkkCheck);
        _kvkkCheck.CheckedChanged += (_, _) => UpdateSubmitEnabledState();

        _kvkkDetailLink = new LabelControl
        {
            Text = "Metni Gör",
            Dock = DockStyle.Right,
            AutoSizeMode = LabelAutoSizeMode.Horizontal,
            Cursor = Cursors.Hand,
            Padding = new Padding(6, 4, 0, 0)
        };
        _kvkkDetailLink.Appearance.Font = ThemeTypography.Caption;
        _kvkkDetailLink.Appearance.ForeColor = ThemePalette.Primary;
        _kvkkDetailLink.Appearance.Options.UseFont = true;
        _kvkkDetailLink.Appearance.Options.UseForeColor = true;
        AttachLinkHover(_kvkkDetailLink);
        _kvkkDetailLink.Click += (_, _) => XtraMessageBox.Show(
            this,
            "Gizlilik ve Akademik Veri Aydınlatma Metni:\n\n" +
            "• Ders programı, yoklama, sınav ve ödev verileriniz yalnızca kendi hesabınıza özel olarak saklanır.\n" +
            "• Şifreniz düz metin olarak saklanmaz; BCrypt (maliyet 12) ile hashlenir ve TLS üzerinden iletilir.\n" +
            "• 'Oturumumu hatırla' seçildiğinde oturum bilgisi yalnızca bu Windows kullanıcısına özel DPAPI ile şifrelenir.",
            "Gizlilik ve Kullanım Koşulları",
            MessageBoxButtons.OK,
            MessageBoxIcon.Information);

        _kvkkRow.Controls.Add(_kvkkCheck);
        _kvkkRow.Controls.Add(_kvkkDetailLink);

        _errorLabel = new LabelControl
        {
            AutoSizeMode = LabelAutoSizeMode.None,
            Height = 22,
            Visible = false
        };
        _errorLabel.Appearance.Font = ThemeTypography.Caption;
        _errorLabel.Appearance.ForeColor = ThemePalette.CriticalFore;
        _errorLabel.Appearance.TextOptions.WordWrap = WordWrap.Wrap;
        _errorLabel.Appearance.Options.UseFont = true;
        _errorLabel.Appearance.Options.UseForeColor = true;
        _errorLabel.Appearance.Options.UseTextOptions = true;

        _submitButton = new SimpleButton
        {
            Height = SubmitButtonHeight,
            AllowFocus = false
        };
        DesignSystem.StylePrimaryButton(_submitButton);
        _submitButton.Height = SubmitButtonHeight;
        _submitButton.Click += async (_, _) => await SubmitAsync();

        // Alt mod değiştirme bağlantısı
        _switchModeRow = new Panel
        {
            Height = 24,
            BackColor = ThemePalette.Surface
        };

        _switchModePrefixLabel = new LabelControl
        {
            AutoSizeMode = LabelAutoSizeMode.Horizontal
        };
        _switchModePrefixLabel.Appearance.Font = ThemeTypography.Caption;
        _switchModePrefixLabel.Appearance.ForeColor = ThemePalette.TextSecondary;
        _switchModePrefixLabel.Appearance.Options.UseFont = true;
        _switchModePrefixLabel.Appearance.Options.UseForeColor = true;

        _switchModeLinkLabel = new LabelControl
        {
            AutoSizeMode = LabelAutoSizeMode.Horizontal,
            Cursor = Cursors.Hand
        };
        _switchModeLinkLabel.Appearance.Font = ThemeTypography.Caption;
        _switchModeLinkLabel.Appearance.ForeColor = ThemePalette.Primary;
        _switchModeLinkLabel.Appearance.Options.UseFont = true;
        _switchModeLinkLabel.Appearance.Options.UseForeColor = true;
        AttachLinkHover(_switchModeLinkLabel);
        _switchModeLinkLabel.Click += (_, _) => SetMode(!_isRegisterMode);

        _switchModeRow.Controls.Add(_switchModePrefixLabel);
        _switchModeRow.Controls.Add(_switchModeLinkLabel);
        _switchModeRow.Resize += (_, _) => CenterSwitchModePrompt();

        _fieldsPanel.Controls.AddRange(new Control[]
        {
            _firstNameGroup,
            _lastNameGroup,
            _emailGroup,
            _passwordGroup,
            _confirmPasswordGroup,
            _strengthPanel,
            _passwordHintLabel,
            _confirmMismatchLabel,
            _capsLockLabel,
            _optionsRow,
            _kvkkRow,
            _errorLabel,
            _submitButton,
            _switchModeRow
        });

        // Mantıklı Tab sırası
        _firstNameEdit.TabIndex = 0;
        _lastNameEdit.TabIndex = 1;
        _emailEdit.TabIndex = 2;
        _passwordEdit.TabIndex = 3;
        _confirmPasswordEdit.TabIndex = 4;
        _rememberMeCheck.TabIndex = 5;
        _kvkkCheck.TabIndex = 6;
        _submitButton.TabIndex = 7;

        _formColumn.Controls.Add(_fieldsPanel);
        _formColumn.Controls.Add(_headingPanel);
        _formColumn.Controls.Add(_tabHeaderPanel);

        _rightPanel.Controls.Add(_formColumn);

        _cardShell.Controls.Add(_rightPanel);
        _cardShell.Controls.Add(_brandHost);

        _canvasPanel.Controls.Add(_cardShell);
        Controls.Add(_canvasPanel);

        Shown += (_, _) => UpdateResponsiveLayout();

        AcceptButton = _submitButton;
        SetMode(registerMode: false);
        ApplyTheme();
        UpdateResponsiveLayout();
        ThemePalette.ThemeChanged += OnThemeChanged;
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        ThemePalette.ThemeChanged -= OnThemeChanged;
        _cardShell.Region?.Dispose();
        _cardShell.Region = null;
        _appIcon.Dispose();
        base.OnFormClosed(e);
    }

    private void OnThemeChanged(object? sender, EventArgs e) => ApplyTheme();

    private void StyleAuthInput(BaseEdit edit)
    {
        var p = ThemePalette.Current;
        DesignSystem.StyleInput(edit);
        edit.Height = InputHeight;
        edit.Properties.BorderStyle = BorderStyles.Simple;
        edit.Properties.Appearance.BackColor = p.SurfaceSubtle;
        edit.Properties.Appearance.BorderColor = p.Border;
        edit.Properties.Appearance.Options.UseBackColor = true;
        edit.Properties.Appearance.Options.UseBorderColor = true;

        edit.Properties.AppearanceFocused.BackColor = p.Surface;
        edit.Properties.AppearanceFocused.BorderColor = p.Primary;
        edit.Properties.AppearanceFocused.Options.UseBackColor = true;
        edit.Properties.AppearanceFocused.Options.UseBorderColor = true;

        if (edit.Tag as string != "hover-wired")
        {
            edit.Tag = "hover-wired";
            edit.MouseEnter += (_, _) =>
            {
                if (!edit.Focused && !Equals(edit.Properties.Appearance.BorderColor, ThemePalette.CriticalFore))
                {
                    edit.Properties.Appearance.BorderColor = ThemePalette.TextMuted;
                    edit.Properties.Appearance.Options.UseBorderColor = true;
                }
            };
            edit.MouseLeave += (_, _) =>
            {
                if (!edit.Focused && !Equals(edit.Properties.Appearance.BorderColor, ThemePalette.CriticalFore))
                {
                    edit.Properties.Appearance.BorderColor = ThemePalette.Border;
                    edit.Properties.Appearance.Options.UseBorderColor = true;
                }
            };
        }
    }

    private static void SetFieldError(BaseEdit edit, bool hasError)
    {
        var p = ThemePalette.Current;
        edit.Properties.Appearance.BorderColor = hasError ? p.CriticalFore : p.Border;
        edit.Properties.AppearanceFocused.BorderColor = hasError ? p.CriticalFore : p.Primary;
        edit.Properties.Appearance.Options.UseBorderColor = true;
        edit.Properties.AppearanceFocused.Options.UseBorderColor = true;
        edit.Invalidate();
    }

    private static void ClearFieldError(BaseEdit edit) => SetFieldError(edit, hasError: false);

    private void AttachLinkHover(LabelControl label)
    {
        label.MouseEnter += (_, _) =>
        {
            label.Appearance.ForeColor = ThemePalette.PrimaryHover;
            label.Appearance.Font = CaptionUnderlineFont;
            label.Appearance.Options.UseForeColor = true;
            label.Appearance.Options.UseFont = true;
        };
        label.MouseLeave += (_, _) =>
        {
            label.Appearance.ForeColor = ThemePalette.Primary;
            label.Appearance.Font = ThemeTypography.Caption;
            label.Appearance.Options.UseForeColor = true;
            label.Appearance.Options.UseFont = true;
        };
    }

    private void AttachTabHover(LabelControl tab, bool isRegisterTab)
    {
        tab.MouseEnter += (_, _) =>
        {
            bool isActive = _isRegisterMode == isRegisterTab;
            if (!isActive)
            {
                tab.Appearance.ForeColor = ThemePalette.TextPrimary;
                tab.Appearance.Options.UseForeColor = true;
            }
        };
        tab.MouseLeave += (_, _) =>
        {
            bool isActive = _isRegisterMode == isRegisterTab;
            tab.Appearance.ForeColor = isActive ? ThemePalette.Primary : ThemePalette.TextSecondary;
            tab.Appearance.Options.UseForeColor = true;
        };
    }

    private void ShowForgotPasswordDialog()
    {
        string email = _emailEdit.Text?.Trim() ?? string.Empty;
        string accountHint = string.IsNullOrEmpty(email)
            ? "Kayıtlı e-posta adresinizi hatırlamıyorsanız veya şifrenizi unuttuysanız"
            : $"\"{email}\" hesabının şifresini unuttuysanız";

        XtraMessageBox.Show(
            this,
            $"{accountHint}:\n\n" +
            "• Güvenlik gereği şifreler tek yönlü BCrypt (maliyet 12) ile saklanır ve geri okunamaz.\n" +
            "• Bu sürümde otomatik e-posta sıfırlama sunucusu (SMTP) aktif değildir.\n" +
            "• Yeni şifre tanımlamak için sistem yöneticisiyle iletişime geçebilir veya farklı bir e-posta ile yeni hesap oluşturabilirsiniz.",
            "Şifre Kurtarma Bilgisi",
            MessageBoxButtons.OK,
            MessageBoxIcon.Information);
    }

    private void UpdateResponsiveLayout()
    {
        int w = _canvasPanel.ClientSize.Width;
        int h = _canvasPanel.ClientSize.Height;
        if (w <= 0 || h <= 0)
        {
            return;
        }

        _isCardMode = w > 1060 || h > 730;

        if (_isCardMode)
        {
            int cardW = Math.Clamp((int)(w * 0.72), MinCardWidth, MaxCardWidth);
            int cardH = Math.Clamp((int)(h * 0.76), MinCardHeight, MaxCardHeight);
            cardW = Math.Min(cardW, w - 64);
            cardH = Math.Min(cardH, h - 64);

            int left = (w - cardW) / 2;
            int top = (h - cardH) / 2;

            _brandHost.Width = (int)(cardW * 0.42);
            _cardShell.SetBounds(left, top, cardW, cardH);

            var oldRegion = _cardShell.Region;
            using var clipPath = ModernCardPanel.CreateRoundedPath(new RectangleF(0, 0, cardW, cardH), 16f);
            _cardShell.Region = new Region(clipPath);
            oldRegion?.Dispose();
        }
        else
        {
            _brandHost.Width = Math.Clamp((int)(w * 0.41), 350, 420);
            _cardShell.SetBounds(0, 0, w, h);

            var oldRegion = _cardShell.Region;
            _cardShell.Region = null;
            oldRegion?.Dispose();
        }

        LayoutRightColumn();
        _brandPanel.Invalidate();
        _canvasPanel.Invalidate();
    }

    private void LayoutRightColumn()
    {
        int availW = _rightPanel.ClientSize.Width;
        int availH = _rightPanel.ClientSize.Height;
        if (availW <= 0 || availH <= 0)
        {
            return;
        }

        int colW = Math.Min(MaxFormColumnWidth, Math.Max(340, availW - 64));
        int targetH = Math.Min(availH - 44, 556);
        int topPad = Math.Max(24, (availH - targetH) / 2);
        int left = Math.Max(24, (availW - colW) / 2);

        _formColumn.SetBounds(left, topPad, colW, targetH);
        LayoutFields();
        _tabHeaderPanel.Invalidate();
    }

    private void LayoutFields()
    {
        int width = _fieldsPanel.ClientSize.Width;
        if (width <= 0)
        {
            return;
        }

        _fieldsPanel.SuspendLayout();
        int y = 8;
        bool useTwoCols = width >= TwoColumnMinWidth;
        int halfW = (width - TwoColumnGap) / 2;
        int rightColX = halfW + TwoColumnGap;
        int rightColW = width - rightColX;

        void PlaceFull(Control ctrl, int height, int bottomGap)
        {
            if (!ctrl.Visible)
            {
                return;
            }

            ctrl.SetBounds(0, y, width, height);
            y += height + bottomGap;
        }

        // Ad + Soyad (yan yana, dar ekranda alt alta)
        if (_firstNameGroup.Visible && _lastNameGroup.Visible)
        {
            if (useTwoCols)
            {
                _firstNameGroup.SetBounds(0, y, halfW, FieldGroupHeight);
                _lastNameGroup.SetBounds(rightColX, y, rightColW, FieldGroupHeight);
                y += FieldGroupHeight + 12;
            }
            else
            {
                PlaceFull(_firstNameGroup, FieldGroupHeight, 10);
                PlaceFull(_lastNameGroup, FieldGroupHeight, 10);
            }
        }

        // E-posta tam genişlik
        PlaceFull(_emailGroup, FieldGroupHeight, _isRegisterMode ? 12 : 14);

        // Şifre + Şifre (Tekrar) (Kayıt Ol'da uygun genişlikte yan yana)
        if (_isRegisterMode && _confirmPasswordGroup.Visible)
        {
            if (useTwoCols)
            {
                _passwordGroup.SetBounds(0, y, halfW, FieldGroupHeight);
                _confirmPasswordGroup.SetBounds(rightColX, y, rightColW, FieldGroupHeight);
                y += FieldGroupHeight + 8;
            }
            else
            {
                PlaceFull(_passwordGroup, FieldGroupHeight, 8);
                PlaceFull(_confirmPasswordGroup, FieldGroupHeight, 8);
            }
        }
        else
        {
            PlaceFull(_passwordGroup, FieldGroupHeight, 14);
        }

        PlaceFull(_strengthPanel, 18, 4);
        PlaceFull(_passwordHintLabel, 18, 12);
        PlaceFull(_confirmMismatchLabel, 18, 6);
        PlaceFull(_capsLockLabel, 18, 6);
        PlaceFull(_optionsRow, 28, 22);
        PlaceFull(_kvkkRow, 28, 18);

        if (_errorLabel.Visible)
        {
            var measured = TextRenderer.MeasureText(
                _errorLabel.Text,
                ThemeTypography.Caption,
                new Size(width, 200),
                TextFormatFlags.WordBreak);
            int errH = Math.Max(20, measured.Height + 4);
            PlaceFull(_errorLabel, errH, 10);
        }

        PlaceFull(_submitButton, SubmitButtonHeight, 16);
        PlaceFull(_switchModeRow, 24, 4);

        CenterSwitchModePrompt();
        _fieldsPanel.ResumeLayout();
        _strengthPanel.Invalidate();
    }

    private void CenterSwitchModePrompt()
    {
        int gap = 5;
        int totalW = _switchModePrefixLabel.Width + gap + _switchModeLinkLabel.Width;
        int startX = Math.Max(0, (_switchModeRow.ClientSize.Width - totalW) / 2);
        int topY = Math.Max(0, (_switchModeRow.ClientSize.Height - _switchModePrefixLabel.Height) / 2);
        _switchModePrefixLabel.Location = new Point(startX, topY);
        _switchModeLinkLabel.Location = new Point(startX + _switchModePrefixLabel.Width + gap, topY);
    }

    private void CanvasPanel_Paint(object? sender, PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var p = ThemePalette.Current;
        g.Clear(p.PageBackground);

        if (!_isCardMode)
        {
            return;
        }

        if (ThemePalette.CurrentMode == AppThemeMode.Dark)
        {
            using var bgGrad = new LinearGradientBrush(
                _canvasPanel.ClientRectangle,
                ColorTranslator.FromHtml("#071113"),
                ColorTranslator.FromHtml("#0B2024"),
                135f);
            g.FillRectangle(bgGrad, _canvasPanel.ClientRectangle);
        }

        var rect = new RectangleF(
            _cardShell.Left - 1f,
            _cardShell.Top - 1f,
            _cardShell.Width + 1f,
            _cardShell.Height + 1f);

        using var borderPath = ModernCardPanel.CreateRoundedPath(rect, 17f);
        using var borderPen = new Pen(p.Border, 1.25f);
        g.DrawPath(borderPen, borderPath);
    }

    private void ApplyTheme()
    {
        var p = ThemePalette.Current;
        BackColor = p.PageBackground;
        _canvasPanel.BackColor = p.PageBackground;
        _cardShell.BackColor = p.Surface;
        _brandHost.BackColor = p.Surface;
        _brandPanel.BackColor = p.Surface;
        _brandPanel.Invalidate();

        _rightPanel.BackColor = p.Surface;
        _formColumn.BackColor = p.Surface;
        _tabHeaderPanel.BackColor = p.Surface;
        _toggleHost.BackColor = p.Surface;
        _headingPanel.BackColor = p.Surface;
        _fieldsPanel.BackColor = p.Surface;
        _strengthPanel.BackColor = p.Surface;
        _optionsRow.BackColor = p.Surface;
        _kvkkRow.BackColor = p.Surface;
        _switchModeRow.BackColor = p.Surface;

        foreach (var w in _fieldWrappers) w.BackColor = p.Surface;
        foreach (var l in _fieldLabels) l.Appearance.ForeColor = p.TextPrimary;

        _formTitleLabel.Appearance.ForeColor = p.TextPrimary;
        _formSubtitleLabel.Appearance.ForeColor = p.TextSecondary;
        _passwordHintLabel.Appearance.ForeColor = p.TextSecondary;
        _confirmMismatchLabel.Appearance.ForeColor = p.CriticalFore;
        _capsLockLabel.Appearance.ForeColor = p.WarningFore;
        _errorLabel.Appearance.ForeColor = p.CriticalFore;
        _forgotPasswordLink.Appearance.ForeColor = p.Primary;
        _kvkkDetailLink.Appearance.ForeColor = p.Primary;
        _switchModePrefixLabel.Appearance.ForeColor = p.TextSecondary;
        _switchModeLinkLabel.Appearance.ForeColor = p.Primary;

        StyleAuthInput(_firstNameEdit);
        StyleAuthInput(_lastNameEdit);
        StyleAuthInput(_emailEdit);
        StyleAuthInput(_passwordEdit);
        StyleAuthInput(_confirmPasswordEdit);
        _eyeButton.ImageOptions.SvgImage = SvgIcons.Get(_passwordVisible ? "eye-off" : "eye", p.TextSecondary);

        DesignSystem.StyleCheckEdit(_rememberMeCheck);
        DesignSystem.StyleCheckEdit(_kvkkCheck);
        DesignSystem.StylePrimaryButton(_submitButton);
        _submitButton.Height = SubmitButtonHeight;
        DesignSystem.StyleSecondaryButton(_themeToggleButton);

        bool isDark = ThemePalette.CurrentMode == AppThemeMode.Dark;
        _themeToggleButton.Text = isDark ? "Açık Tema" : "Koyu Tema";
        _themeToggleButton.ImageOptions.SvgImage = SvgIcons.Get(isDark ? "sun" : "moon", p.TextPrimary);

        UpdateTabStyles();
        SetFieldError(_confirmPasswordEdit, _confirmMismatchLabel.Visible);
        _strengthPanel.Invalidate();
        _canvasPanel.Invalidate();
    }

    private void UpdateTabStyles()
    {
        _loginTabLabel.Appearance.Font = _isRegisterMode ? ThemeTypography.Body : ThemeTypography.BodyStrong;
        _loginTabLabel.Appearance.ForeColor = _isRegisterMode ? ThemePalette.TextSecondary : ThemePalette.Primary;
        _loginTabLabel.Appearance.Options.UseFont = true;
        _loginTabLabel.Appearance.Options.UseForeColor = true;

        _registerTabLabel.Appearance.Font = _isRegisterMode ? ThemeTypography.BodyStrong : ThemeTypography.Body;
        _registerTabLabel.Appearance.ForeColor = _isRegisterMode ? ThemePalette.Primary : ThemePalette.TextSecondary;
        _registerTabLabel.Appearance.Options.UseFont = true;
        _registerTabLabel.Appearance.Options.UseForeColor = true;

        _tabHeaderPanel.Invalidate();
    }

    private void TogglePasswordVisibility()
    {
        _passwordVisible = !_passwordVisible;
        _passwordEdit.Properties.UseSystemPasswordChar = !_passwordVisible;
        _confirmPasswordEdit.Properties.UseSystemPasswordChar = !_passwordVisible;
        _eyeButton.ImageOptions.SvgImage = SvgIcons.Get(_passwordVisible ? "eye-off" : "eye", ThemePalette.TextSecondary);
    }

    private void UpdateCapsLockWarning()
    {
        bool show = Control.IsKeyLocked(Keys.CapsLock);
        if (_capsLockLabel.Visible != show)
        {
            _capsLockLabel.Visible = show;
            LayoutFields();
        }
    }

    private void UpdatePasswordStrength()
    {
        string pwd = _passwordEdit.Text ?? string.Empty;
        if (pwd.Length == 0)
        {
            _passwordStrengthLevel = 0;
        }
        else if (pwd.Length < 8)
        {
            _passwordStrengthLevel = 1;
        }
        else
        {
            bool hasDigit = pwd.Any(char.IsDigit);
            bool hasUpper = pwd.Any(char.IsUpper);
            bool hasLower = pwd.Any(char.IsLower);
            bool hasSymbol = pwd.Any(c => !char.IsLetterOrDigit(c));
            int score = (hasDigit ? 1 : 0) + (hasUpper && hasLower ? 1 : 0) + (hasSymbol || pwd.Length >= 12 ? 1 : 0);
            _passwordStrengthLevel = score >= 2 ? 3 : 2;
        }

        _strengthPanel.Invalidate();
    }

    private void UpdateConfirmMismatch()
    {
        bool show = false;
        if (_isRegisterMode)
        {
            string p1 = _passwordEdit.Text ?? string.Empty;
            string p2 = _confirmPasswordEdit.Text ?? string.Empty;
            show = p1.Length > 0 && p2.Length > 0 && !string.Equals(p1, p2, StringComparison.Ordinal);
        }

        bool changed = _confirmMismatchLabel.Visible != show;
        _confirmMismatchLabel.Visible = show;
        SetFieldError(_confirmPasswordEdit, show);
        UpdateSubmitEnabledState();
        if (changed)
        {
            LayoutFields();
        }
    }

    private void UpdateSubmitEnabledState()
    {
        if (_isBusy)
        {
            _submitButton.Enabled = false;
            return;
        }

        _submitButton.Enabled = !_isRegisterMode || (_kvkkCheck.Checked && !_confirmMismatchLabel.Visible);
    }

    private void StrengthPanel_Paint(object? sender, PaintEventArgs e)
    {
        var g = e.Graphics;
        var p = ThemePalette.Current;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(p.Surface);

        int labelW = 64;
        int totalBarW = Math.Max(60, _strengthPanel.Width - labelW - 8);
        int gap = 6;
        float segW = (totalBarW - gap * 2) / 3f;

        Color activeColor = _passwordStrengthLevel switch
        {
            1 => p.CriticalFore,
            2 => p.WarningFore,
            3 => p.SafeFore,
            _ => p.Border
        };

        for (int i = 0; i < 3; i++)
        {
            float sx = i * (segW + gap);
            using var path = ModernCardPanel.CreateRoundedPath(new RectangleF(sx, 6, segW, 6), 3f);
            using var brush = new SolidBrush(i < _passwordStrengthLevel ? activeColor : p.RingTrack);
            g.FillPath(brush, path);
        }

        string label = _passwordStrengthLevel switch
        {
            1 => "Zayıf",
            2 => "Orta",
            3 => "Güçlü",
            _ => ""
        };
        if (!string.IsNullOrEmpty(label))
        {
            TextRenderer.DrawText(
                g,
                label,
                ThemeTypography.Caption,
                new Rectangle(_strengthPanel.Width - labelW, 0, labelW, _strengthPanel.Height),
                activeColor,
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
        }
    }

    private void SetMode(bool registerMode)
    {
        _isRegisterMode = registerMode;
        _errorLabel.Visible = false;
        ClearFieldError(_firstNameEdit);
        ClearFieldError(_lastNameEdit);
        ClearFieldError(_emailEdit);
        ClearFieldError(_passwordEdit);
        ClearFieldError(_confirmPasswordEdit);

        _firstNameGroup.Visible = registerMode;
        _lastNameGroup.Visible = registerMode;
        _strengthPanel.Visible = registerMode;
        _passwordHintLabel.Visible = registerMode;
        _confirmPasswordGroup.Visible = registerMode;
        _optionsRow.Visible = !registerMode;
        _kvkkRow.Visible = registerMode;
        UpdateConfirmMismatch();
        UpdatePasswordStrength();
        UpdateSubmitEnabledState();

        UpdateTabStyles();

        if (registerMode)
        {
            _formTitleLabel.Text = "Yeni Hesap Oluştur";
            _formSubtitleLabel.Text = "Derslerini, haftalık programını ve devamsızlık haklarını takip et.";
            _submitButton.Text = "Hesabı Oluştur ve Başla";
            _switchModePrefixLabel.Text = "Zaten hesabın var mı?";
            _switchModeLinkLabel.Text = "Oturum Aç";
            _firstNameEdit.Focus();
        }
        else
        {
            _formTitleLabel.Text = "Tekrar Hoş Geldin";
            _formSubtitleLabel.Text = "Kayıtlı e-posta adresin ve şifrenle devam et.";
            _submitButton.Text = "Oturum Aç";
            _switchModePrefixLabel.Text = "Henüz hesabın yok mu?";
            _switchModeLinkLabel.Text = "Kayıt Ol";
            _emailEdit.Focus();
        }

        LayoutFields();
    }

    private void TabHeaderPanel_Paint(object? sender, PaintEventArgs e)
    {
        var p = ThemePalette.Current;
        using var linePen = new Pen(p.Border, 1f);
        e.Graphics.DrawLine(linePen, 0, _tabHeaderPanel.Height - 1, _tabHeaderPanel.Width, _tabHeaderPanel.Height - 1);

        var active = _isRegisterMode ? _registerTabLabel : _loginTabLabel;
        using var activePen = new Pen(p.Primary, 2.5f);
        e.Graphics.DrawLine(activePen, active.Left, _tabHeaderPanel.Height - 2, active.Right, _tabHeaderPanel.Height - 2);
    }

    private async Task SubmitAsync()
    {
        if (_isBusy)
        {
            return;
        }

        _isBusy = true;
        if (_errorLabel.Visible)
        {
            _errorLabel.Visible = false;
            LayoutFields();
        }

        string prevText = _submitButton.Text;
        _submitButton.Enabled = false;
        _submitButton.Text = "Bağlanıyor...";

        try
        {
            UserProfileDto profile;
            if (_isRegisterMode)
            {
                string firstName = _firstNameEdit.Text?.Trim() ?? string.Empty;
                string lastName = _lastNameEdit.Text?.Trim() ?? string.Empty;

                if (string.IsNullOrWhiteSpace(firstName))
                {
                    SetFieldError(_firstNameEdit, true);
                    ShowError("Lütfen adınızı girin.");
                    _firstNameEdit.Focus();
                    return;
                }

                if (string.IsNullOrWhiteSpace(lastName))
                {
                    SetFieldError(_lastNameEdit, true);
                    ShowError("Lütfen soyadınızı girin.");
                    _lastNameEdit.Focus();
                    return;
                }

                if (!string.Equals(_passwordEdit.Text, _confirmPasswordEdit.Text, StringComparison.Ordinal))
                {
                    SetFieldError(_confirmPasswordEdit, true);
                    ShowError("Girdiğiniz şifreler eşleşmiyor.");
                    _confirmPasswordEdit.Focus();
                    return;
                }

                string fullName = $"{firstName} {lastName}".Trim();
                profile = await _authService.RegisterAsync(new RegisterRequest(
                    fullName,
                    _emailEdit.Text,
                    _passwordEdit.Text,
                    DefaultReminderMinutes: 60));
            }
            else
            {
                profile = await _authService.LoginAsync(new LoginRequest(
                    _emailEdit.Text,
                    _passwordEdit.Text));
            }

            _session.SetUser(profile.Id, profile.Email, profile.FullName);

            if (!_isRegisterMode && _rememberMeCheck.Checked)
            {
                RememberMeStore.Save(new SavedSessionData(profile.Id, profile.Email, profile.FullName));
            }
            else
            {
                RememberMeStore.Clear();
            }

            DialogResult = DialogResult.OK;
            Close();
        }
        catch (DomainException ex)
        {
            ShowError(ex.Message);
            _passwordEdit.Focus();
        }
        catch
        {
            ShowError("Bağlantı kurulamadı. İnternet bağlantınızı kontrol edip tekrar deneyin.");
        }
        finally
        {
            _isBusy = false;
            if (!IsDisposed)
            {
                _submitButton.Text = prevText;
                UpdateSubmitEnabledState();
            }
        }
    }

    private void ShowError(string message)
    {
        _errorLabel.Text = message;
        _errorLabel.Visible = true;
        LayoutFields();
    }

    private (Panel Container, TextEdit Edit) CreateTextField(string label, string placeholder)
    {
        var edit = new TextEdit { Dock = DockStyle.Top };
        edit.Properties.NullValuePrompt = placeholder;
        edit.Properties.NullValuePromptShowForEmptyValue = true;
        StyleAuthInput(edit);
        return (WrapField(label, edit), edit);
    }

    private Panel WrapField(string labelText, Control input)
    {
        var wrapper = new Panel
        {
            Height = FieldGroupHeight,
            BackColor = ThemePalette.Surface
        };

        var label = new LabelControl
        {
            Text = labelText,
            Dock = DockStyle.Top,
            AutoSizeMode = LabelAutoSizeMode.None,
            Height = 22
        };
        label.Appearance.Font = ThemeTypography.BodyStrong;
        label.Appearance.ForeColor = ThemePalette.TextPrimary;
        label.Appearance.Options.UseFont = true;
        label.Appearance.Options.UseForeColor = true;
        label.Appearance.TextOptions.HotkeyPrefix = HKeyPrefix.None;

        wrapper.Controls.Add(input);
        wrapper.Controls.Add(label);
        _fieldWrappers.Add(wrapper);
        _fieldLabels.Add(label);
        return wrapper;
    }

    private static void BrandPanel_Paint(object? sender, PaintEventArgs e)
    {
        if (sender is not Panel panel || panel.Width <= 0 || panel.Height <= 0)
        {
            return;
        }

        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var p = ThemePalette.Current;

        g.Clear(p.Surface);

        // İçe gömülü yuvarlatılmış Deep Teal marka paneli
        var panelRect = new RectangleF(0.5f, 0.5f, panel.Width - 1f, panel.Height - 1f);
        using var panelPath = ModernCardPanel.CreateRoundedPath(panelRect, 12f);

        bool isDark = ThemePalette.CurrentMode == AppThemeMode.Dark;
        Color gradTop = isDark ? ColorTranslator.FromHtml("#0D3B40") : ColorTranslator.FromHtml("#0D4A4B");
        Color gradBottom = isDark ? ColorTranslator.FromHtml("#071C1F") : ColorTranslator.FromHtml("#092F30");

        using (var bgBrush = new LinearGradientBrush(panel.ClientRectangle, gradTop, gradBottom, 135f))
        {
            g.FillPath(bgBrush, panelPath);
        }

        using (var innerPen = new Pen(Color.FromArgb(40, 94, 234, 212), 1f))
        {
            g.DrawPath(innerPen, panelPath);
        }

        int padX = 32;
        int contentW = panel.Width - padX * 2;
        int y = Math.Max(32, (panel.Height - 470) / 2);

        // Belirgin logo rozeti
        var logoRect = new RectangleF(padX, y, 52, 52);
        using (var logoPath = ModernCardPanel.CreateRoundedPath(logoRect, 12f))
        using (var logoFill = new SolidBrush(Color.FromArgb(42, 45, 212, 191)))
        using (var logoBorder = new Pen(Color.FromArgb(90, 94, 234, 212), 1f))
        {
            g.FillPath(logoFill, logoPath);
            g.DrawPath(logoBorder, logoPath);
        }

        var capSvg = SvgIcons.Get("grad-cap", Color.White);
        using (var bmp = SvgBitmap.Create(capSvg).Render(new Size(28, 28), null))
        {
            g.DrawImage(bmp, padX + 12, y + 12, 28, 28);
        }

        // Başlık ve kısa açıklama
        TextRenderer.DrawText(
            g,
            "Akıllı Asistan",
            ThemeTypography.KpiValue,
            new Rectangle(padX, y + 66, contentW, 40),
            Color.White,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter);

        TextRenderer.DrawText(
            g,
            "Ders ve Devamsızlık Takip Sistemi",
            ThemeTypography.SectionTitle,
            new Rectangle(padX, y + 106, contentW, 24),
            ColorTranslator.FromHtml("#5EEAD4"),
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter);

        TextRenderer.DrawText(
            g,
            "Haftalık programını, devamsızlık haklarını ve sınav takvimini tek merkezden düzenli yönet.",
            ThemeTypography.Body,
            new Rectangle(padX, y + 138, contentW, 44),
            p.SidebarText,
            TextFormatFlags.Left | TextFormatFlags.WordBreak);

        // İnce yatay ayırıcı çizgi
        int divY = y + 196;
        using (var divPen = new Pen(Color.FromArgb(34, 255, 255, 255), 1f))
        {
            g.DrawLine(divPen, padX, divY, padX + contentW, divY);
        }

        // Belirgin tek renk SVG ikonlu 4 temel özellik satırı
        (string Icon, string Text)[] features =
        {
            ("bell", "Ders öncesi özel saatli hatırlatma"),
            ("attendance", "Ders sonrası tek tıkla yoklama kaydı"),
            ("chart", "Ders bazlı devamsızlık risk analizi"),
            ("assignments", "Sınav ve ödev teslim takibi")
        };

        int fy = divY + 20;
        Color iconColor = ColorTranslator.FromHtml("#5EEAD4");
        foreach (var (iconName, featureText) in features)
        {
            var tileRect = new RectangleF(padX, fy, 34, 34);
            using (var tilePath = ModernCardPanel.CreateRoundedPath(tileRect, 8f))
            using (var tileFill = new SolidBrush(Color.FromArgb(36, 45, 212, 191)))
            using (var tileBorder = new Pen(Color.FromArgb(64, 94, 234, 212), 1f))
            {
                g.FillPath(tileFill, tilePath);
                g.DrawPath(tileBorder, tilePath);
            }

            var fSvg = SvgIcons.Get(iconName, iconColor);
            using (var fBmp = SvgBitmap.Create(fSvg).Render(new Size(18, 18), null))
            {
                g.DrawImage(fBmp, padX + 8, fy + 8, 18, 18);
            }

            TextRenderer.DrawText(
                g,
                featureText,
                ThemeTypography.Body,
                new Rectangle(padX + 46, fy, contentW - 46, 34),
                Color.White,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);

            fy += 46;
        }

        // Alt sade güvenli bağlantı bilgisi
        int footY = panel.Height - 48;
        var lockSvg = SvgIcons.Get("lock", p.SidebarMuted);
        using (var lockBmp = SvgBitmap.Create(lockSvg).Render(new Size(14, 14), null))
        {
            g.DrawImage(lockBmp, padX, footY + 9, 14, 14);
        }

        TextRenderer.DrawText(
            g,
            "TLS ile şifreli bağlantı",
            ThemeTypography.Caption,
            new Rectangle(padX + 20, footY, contentW - 20, 32),
            p.SidebarMuted,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
    }

    private sealed class DoubleBufferedPanel : Panel
    {
        public DoubleBufferedPanel()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
        }
    }
}
