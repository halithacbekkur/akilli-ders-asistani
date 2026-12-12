using System.ComponentModel;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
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
/// Minimalist, ikon-içi input kutulu ve responsive birleşik kart yapılı Giriş ve Kayıt penceresi.
/// BCrypt + Windows DPAPI oturum yönetimi ve tek kare Açık/Koyu tema geçişiyle çalışır.
/// </summary>
public sealed class AuthForm : XtraForm
{
    private const int DefaultClientWidth = 920;
    private const int DefaultClientHeight = 600;
    private const int MaxFormColumnWidth = 440;
    private const int InputBoxHeight = 46;
    private const int SubmitButtonHeight = 46;

    private static readonly Font CaptionUnderlineFont = new(ThemeTypography.Caption, FontStyle.Underline);

    private readonly IAuthService _authService;
    private readonly IUserSession _session;

    private readonly DoubleBufferedPanel _canvasPanel;
    private readonly DoubleBufferedPanel _cardShell;
    private readonly DoubleBufferedPanel _brandPanel;
    private readonly DoubleBufferedPanel _rightPanel;
    private readonly Panel _formColumn;

    private readonly SimpleButton _themeToggleButton;
    private readonly LabelControl _formTitleLabel;
    private readonly LabelControl _formSubtitleLabel;

    private readonly IconInputBox _fullNameBox;
    private readonly IconInputBox _emailBox;
    private readonly IconInputBox _passwordBox;
    private readonly Panel _strengthPanel;
    private readonly IconInputBox _confirmPasswordBox;
    private readonly LabelControl _confirmMismatchLabel;
    private readonly LabelControl _capsLockLabel;

    private readonly Panel _optionsRow;
    private readonly CheckEdit _rememberMeCheck;
    private readonly LabelControl _forgotPasswordLink;

    private readonly Panel _kvkkRow;
    private readonly CheckEdit _kvkkCheck;
    private readonly LabelControl _kvkkDetailLink;

    private readonly LabelControl _errorLabel;
    private readonly SimpleButton _submitButton;

    private readonly Panel _switchModeRow;
    private readonly LabelControl _switchModePrefixLabel;
    private readonly LabelControl _switchModeLinkLabel;

    private readonly Icon _appIcon;

    private bool _isRegisterMode;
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
        MinimumSize = new Size(880, 580);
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

        // Sol Deep Teal marka paneli
        _brandPanel = new DoubleBufferedPanel
        {
            Dock = DockStyle.Left,
            Width = 340,
            BackColor = ThemePalette.Current.SidebarBackground
        };
        _brandPanel.Paint += BrandPanel_Paint;
        _brandPanel.Resize += (_, _) => _brandPanel.Invalidate();

        // Sağ form alanı (hafif kep filigranlı)
        _rightPanel = new DoubleBufferedPanel
        {
            Dock = DockStyle.Fill,
            BackColor = ThemePalette.Surface,
            AutoScroll = true
        };
        _rightPanel.Paint += RightPanel_Paint;
        _rightPanel.Resize += (_, _) => LayoutRightArea();

        // Sağ üstte minimal ikon-yalnız tema değiştirici
        _themeToggleButton = new SimpleButton
        {
            Size = new Size(34, 34),
            AllowFocus = false,
            ToolTip = "Açık / Koyu Tema"
        };
        _themeToggleButton.ImageOptions.SvgImageSize = new Size(16, 16);
        _themeToggleButton.ImageOptions.Location = ImageLocation.MiddleCenter;
        _themeToggleButton.Click += (_, _) => ThemePalette.ToggleMode();

        // Ortalanmış form sütunu
        _formColumn = new Panel
        {
            BackColor = ThemePalette.Surface
        };

        _formTitleLabel = new LabelControl
        {
            AutoSizeMode = LabelAutoSizeMode.None,
            Height = 36
        };
        _formTitleLabel.Appearance.Font = ThemeTypography.KpiValue;
        _formTitleLabel.Appearance.ForeColor = ThemePalette.TextPrimary;
        _formTitleLabel.Appearance.Options.UseFont = true;
        _formTitleLabel.Appearance.Options.UseForeColor = true;

        _formSubtitleLabel = new LabelControl
        {
            AutoSizeMode = LabelAutoSizeMode.None,
            Height = 22
        };
        _formSubtitleLabel.Appearance.Font = ThemeTypography.Body;
        _formSubtitleLabel.Appearance.ForeColor = ThemePalette.TextSecondary;
        _formSubtitleLabel.Appearance.Options.UseFont = true;
        _formSubtitleLabel.Appearance.Options.UseForeColor = true;

        // İkon-içi input kutuları
        _fullNameBox = new IconInputBox("user", "Ad Soyad", isPassword: false);
        _emailBox = new IconInputBox("mail", "E-posta Adresi", isPassword: false);
        _passwordBox = new IconInputBox("lock", "Şifre", isPassword: true);
        _confirmPasswordBox = new IconInputBox("lock", "Şifre Tekrarı", isPassword: true);

        _fullNameBox.InnerEdit.EditValueChanged += (_, _) => _fullNameBox.HasError = false;
        _emailBox.InnerEdit.EditValueChanged += (_, _) => _emailBox.HasError = false;

        _passwordBox.InnerEdit.KeyDown += (_, _) => UpdateCapsLockWarning();
        _passwordBox.InnerEdit.Enter += (_, _) => UpdateCapsLockWarning();
        _passwordBox.InnerEdit.EditValueChanged += (_, _) =>
        {
            _passwordBox.HasError = false;
            UpdatePasswordStrength();
            UpdateConfirmMismatch();
        };

        _confirmPasswordBox.InnerEdit.KeyDown += (_, _) => UpdateCapsLockWarning();
        _confirmPasswordBox.InnerEdit.EditValueChanged += (_, _) => UpdateConfirmMismatch();
        _confirmPasswordBox.InnerEdit.Leave += (_, _) => UpdateConfirmMismatch();

        // 3 segmentli gerçek zamanlı şifre güç çubuğu (sadece Kayıt Ol'da şifre yazılırken görünür)
        _strengthPanel = new Panel
        {
            Height = 16,
            BackColor = ThemePalette.Surface,
            Visible = false
        };
        _strengthPanel.Paint += StrengthPanel_Paint;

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

        // Giriş seçenekleri: Beni hatırla + Şifremi Unuttum?
        _optionsRow = new Panel
        {
            Height = 28,
            BackColor = ThemePalette.Surface
        };

        _rememberMeCheck = new CheckEdit
        {
            Text = "Beni hatırla",
            Checked = false,
            Dock = DockStyle.Fill
        };
        _rememberMeCheck.Properties.Appearance.Font = ThemeTypography.Body;
        _rememberMeCheck.Properties.Appearance.Options.UseFont = true;
        DesignSystem.StyleCheckEdit(_rememberMeCheck);

        _forgotPasswordLink = new LabelControl
        {
            Text = "Şifremi Unuttum?",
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

        // KVKK ve Kullanım Koşulları onayı (Kayıt Ol'da zorunlu)
        _kvkkRow = new Panel
        {
            Height = 28,
            BackColor = ThemePalette.Surface
        };

        _kvkkCheck = new CheckEdit
        {
            Text = "Kullanım koşullarını ve gizlilik politikasını kabul ediyorum.",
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
            "• 'Beni hatırla' seçildiğinde oturum bilgisi yalnızca bu Windows kullanıcısına özel DPAPI ile şifrelenir.",
            "Kullanım Koşulları ve Gizlilik",
            MessageBoxButtons.OK,
            MessageBoxIcon.Information);

        _kvkkRow.Controls.Add(_kvkkCheck);
        _kvkkRow.Controls.Add(_kvkkDetailLink);

        _errorLabel = new LabelControl
        {
            AutoSizeMode = LabelAutoSizeMode.None,
            Height = 20,
            Visible = false
        };
        _errorLabel.Appearance.Font = ThemeTypography.Caption;
        _errorLabel.Appearance.ForeColor = ThemePalette.CriticalFore;
        _errorLabel.Appearance.TextOptions.WordWrap = WordWrap.Wrap;
        _errorLabel.Appearance.Options.UseFont = true;
        _errorLabel.Appearance.Options.UseForeColor = true;
        _errorLabel.Appearance.Options.UseTextOptions = true;

        // İkonlu ana aksiyon butonu
        _submitButton = new SimpleButton
        {
            Height = SubmitButtonHeight,
            AllowFocus = false
        };
        DesignSystem.StylePrimaryButton(_submitButton);
        _submitButton.Height = SubmitButtonHeight;
        _submitButton.ImageOptions.SvgImageSize = new Size(16, 16);
        _submitButton.ImageOptions.ImageToTextAlignment = ImageAlignToText.LeftCenter;
        _submitButton.ImageOptions.ImageToTextIndent = 8;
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

        _formColumn.Controls.AddRange(new Control[]
        {
            _formTitleLabel,
            _formSubtitleLabel,
            _fullNameBox,
            _emailBox,
            _passwordBox,
            _strengthPanel,
            _confirmPasswordBox,
            _confirmMismatchLabel,
            _capsLockLabel,
            _optionsRow,
            _kvkkRow,
            _errorLabel,
            _submitButton,
            _switchModeRow
        });

        // Tab sırası
        _fullNameBox.TabIndex = 0;
        _emailBox.TabIndex = 1;
        _passwordBox.TabIndex = 2;
        _confirmPasswordBox.TabIndex = 3;
        _rememberMeCheck.TabIndex = 4;
        _kvkkCheck.TabIndex = 5;
        _submitButton.TabIndex = 6;

        _rightPanel.Controls.Add(_themeToggleButton);
        _rightPanel.Controls.Add(_formColumn);

        _cardShell.Controls.Add(_rightPanel);
        _cardShell.Controls.Add(_brandPanel);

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

    private void ShowForgotPasswordDialog()
    {
        string email = _emailBox.Text.Trim();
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

        _isCardMode = w > 1020 || h > 680;

        if (_isCardMode)
        {
            int cardW = Math.Min(Math.Clamp((int)(w * 0.68), 920, 1080), w - 64);
            int cardH = Math.Min(Math.Clamp((int)(h * 0.72), 600, 650), h - 64);

            int left = (w - cardW) / 2;
            int top = (h - cardH) / 2;

            _brandPanel.Width = Math.Clamp((int)(cardW * 0.36), 310, 380);
            _cardShell.SetBounds(left, top, cardW, cardH);

            var oldRegion = _cardShell.Region;
            using var clipPath = ModernCardPanel.CreateRoundedPath(new RectangleF(0, 0, cardW, cardH), 16f);
            _cardShell.Region = new Region(clipPath);
            oldRegion?.Dispose();
        }
        else
        {
            _brandPanel.Width = Math.Clamp((int)(w * 0.36), 310, 380);
            _cardShell.SetBounds(0, 0, w, h);

            var oldRegion = _cardShell.Region;
            _cardShell.Region = null;
            oldRegion?.Dispose();
        }

        LayoutRightArea();
        _brandPanel.Invalidate();
        _canvasPanel.Invalidate();
    }

    private void LayoutRightArea()
    {
        int availW = _rightPanel.ClientSize.Width;
        int availH = _rightPanel.ClientSize.Height;
        if (availW <= 0 || availH <= 0)
        {
            return;
        }

        _themeToggleButton.Location = new Point(availW - _themeToggleButton.Width - 16, 16);
        _themeToggleButton.BringToFront();

        int colW = Math.Min(MaxFormColumnWidth, Math.Max(310, availW - 64));
        int contentH = MeasureAndLayoutForm(colW);

        int colLeft = Math.Max(24, (availW - colW) / 2);
        int colTop = Math.Max(24, (availH - contentH) / 2);

        _formColumn.SetBounds(colLeft, colTop, colW, contentH);
        CenterSwitchModePrompt();
        _rightPanel.Invalidate();
    }

    private int MeasureAndLayoutForm(int width)
    {
        _formColumn.SuspendLayout();
        int y = 0;

        void Place(Control ctrl, int height, int bottomGap)
        {
            if (!ctrl.Visible)
            {
                return;
            }

            ctrl.SetBounds(0, y, width, height);
            y += height + bottomGap;
        }

        Place(_formTitleLabel, 36, 4);
        Place(_formSubtitleLabel, 22, 24);
        Place(_fullNameBox, InputBoxHeight, 12);
        Place(_emailBox, InputBoxHeight, 12);
        Place(_passwordBox, InputBoxHeight, _strengthPanel.Visible ? 6 : 12);
        Place(_strengthPanel, 16, 10);
        Place(_confirmPasswordBox, InputBoxHeight, 8);
        Place(_confirmMismatchLabel, 18, 8);
        Place(_capsLockLabel, 18, 8);
        Place(_optionsRow, 28, 20);
        Place(_kvkkRow, 28, 18);

        if (_errorLabel.Visible)
        {
            var measured = TextRenderer.MeasureText(
                _errorLabel.Text,
                ThemeTypography.Caption,
                new Size(width, 200),
                TextFormatFlags.WordBreak);
            int errH = Math.Max(20, measured.Height + 4);
            Place(_errorLabel, errH, 12);
        }

        Place(_submitButton, SubmitButtonHeight, 16);
        Place(_switchModeRow, 24, 0);

        CenterSwitchModePrompt();
        _formColumn.ResumeLayout();
        _strengthPanel.Invalidate();
        return y;
    }

    private void LayoutForm()
    {
        LayoutRightArea();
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

    private void RightPanel_Paint(object? sender, PaintEventArgs e)
    {
        if (_rightPanel.ClientSize.Width < 360 || _rightPanel.ClientSize.Height < 360)
        {
            return;
        }

        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        bool isDark = ThemePalette.CurrentMode == AppThemeMode.Dark;
        Color baseColor = isDark ? Color.White : ColorTranslator.FromHtml("#0B3B3C");
        var capSvg = SvgIcons.Get("grad-cap", baseColor);
        using var bmp = SvgBitmap.Create(capSvg).Render(new Size(136, 136), null);
        using var attrs = new ImageAttributes();
        attrs.SetColorMatrix(new ColorMatrix { Matrix33 = isDark ? 0.055f : 0.045f });
        var destRect = new Rectangle(_rightPanel.ClientSize.Width - 118, 28, 136, 136);
        g.DrawImage(bmp, destRect, 0, 0, bmp.Width, bmp.Height, GraphicsUnit.Pixel, attrs);
    }

    private void ApplyTheme()
    {
        var p = ThemePalette.Current;
        BackColor = p.PageBackground;
        _canvasPanel.BackColor = p.PageBackground;
        _cardShell.BackColor = p.Surface;
        _brandPanel.BackColor = p.SidebarBackground;
        _brandPanel.Invalidate();

        _rightPanel.BackColor = p.Surface;
        _rightPanel.Invalidate();
        _formColumn.BackColor = p.Surface;
        _strengthPanel.BackColor = p.Surface;
        _optionsRow.BackColor = p.Surface;
        _kvkkRow.BackColor = p.Surface;
        _switchModeRow.BackColor = p.Surface;

        _formTitleLabel.Appearance.ForeColor = p.TextPrimary;
        _formSubtitleLabel.Appearance.ForeColor = p.TextSecondary;
        _confirmMismatchLabel.Appearance.ForeColor = p.CriticalFore;
        _capsLockLabel.Appearance.ForeColor = p.WarningFore;
        _errorLabel.Appearance.ForeColor = p.CriticalFore;
        _forgotPasswordLink.Appearance.ForeColor = p.Primary;
        _kvkkDetailLink.Appearance.ForeColor = p.Primary;
        _switchModePrefixLabel.Appearance.ForeColor = p.TextSecondary;
        _switchModeLinkLabel.Appearance.ForeColor = p.Primary;

        _fullNameBox.ApplyTheme();
        _emailBox.ApplyTheme();
        _passwordBox.ApplyTheme();
        _confirmPasswordBox.ApplyTheme();

        DesignSystem.StyleCheckEdit(_rememberMeCheck);
        DesignSystem.StyleCheckEdit(_kvkkCheck);
        DesignSystem.StylePrimaryButton(_submitButton);
        _submitButton.Height = SubmitButtonHeight;
        UpdateSubmitButtonIcon();

        DesignSystem.StyleSecondaryButton(_themeToggleButton);
        _themeToggleButton.Size = new Size(34, 34);
        bool isDark = ThemePalette.CurrentMode == AppThemeMode.Dark;
        _themeToggleButton.ImageOptions.SvgImage = SvgIcons.Get(isDark ? "sun" : "moon", p.TextPrimary);

        _strengthPanel.Invalidate();
        _canvasPanel.Invalidate();
    }

    private void UpdateSubmitButtonIcon()
    {
        var iconName = _isRegisterMode ? "user-plus" : "log-in";
        var iconColor = _submitButton.Enabled
            ? ThemePalette.PrimaryTextOnAccent
            : ThemePalette.TextMuted;
        _submitButton.ImageOptions.SvgImage = SvgIcons.Get(iconName, iconColor);
    }

    private void UpdateCapsLockWarning()
    {
        bool show = Control.IsKeyLocked(Keys.CapsLock);
        if (_capsLockLabel.Visible != show)
        {
            _capsLockLabel.Visible = show;
            LayoutForm();
        }
    }

    private void UpdatePasswordStrength()
    {
        string pwd = _passwordBox.Text;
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

        bool shouldShow = _isRegisterMode && pwd.Length > 0;
        bool visibilityChanged = _strengthPanel.Visible != shouldShow;
        _strengthPanel.Visible = shouldShow;
        _strengthPanel.Invalidate();
        if (visibilityChanged)
        {
            LayoutForm();
        }
    }

    private void UpdateConfirmMismatch()
    {
        bool show = false;
        if (_isRegisterMode)
        {
            string p1 = _passwordBox.Text;
            string p2 = _confirmPasswordBox.Text;
            show = p1.Length > 0 && p2.Length > 0 && !string.Equals(p1, p2, StringComparison.Ordinal);
        }

        bool changed = _confirmMismatchLabel.Visible != show;
        _confirmMismatchLabel.Visible = show;
        _confirmPasswordBox.HasError = show;
        UpdateSubmitEnabledState();
        if (changed)
        {
            LayoutForm();
        }
    }

    private void UpdateSubmitEnabledState()
    {
        if (_isBusy)
        {
            _submitButton.Enabled = false;
        }
        else
        {
            _submitButton.Enabled = !_isRegisterMode || (_kvkkCheck.Checked && !_confirmMismatchLabel.Visible);
        }

        UpdateSubmitButtonIcon();
    }

    private void StrengthPanel_Paint(object? sender, PaintEventArgs e)
    {
        var g = e.Graphics;
        var p = ThemePalette.Current;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(p.Surface);

        int labelW = 60;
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
            using var path = ModernCardPanel.CreateRoundedPath(new RectangleF(sx, 5, segW, 5), 2.5f);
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
        _fullNameBox.HasError = false;
        _emailBox.HasError = false;
        _passwordBox.HasError = false;
        _confirmPasswordBox.HasError = false;

        _fullNameBox.Visible = registerMode;
        _confirmPasswordBox.Visible = registerMode;
        _optionsRow.Visible = !registerMode;
        _kvkkRow.Visible = registerMode;

        UpdatePasswordStrength();
        UpdateConfirmMismatch();
        UpdateSubmitEnabledState();

        if (registerMode)
        {
            Text = "Akıllı Asistan — Hesap Oluştur";
            _formTitleLabel.Text = "Hesap Oluştur";
            _formSubtitleLabel.Text = "Hızlıca kayıt olarak başlayın.";
            _submitButton.Text = "Kayıt Ol";
            _switchModePrefixLabel.Text = "Zaten hesabın var mı?";
            _switchModeLinkLabel.Text = "Giriş Yap";
            _fullNameBox.FocusInput();
        }
        else
        {
            Text = "Akıllı Asistan — Oturum Aç";
            _formTitleLabel.Text = "Tekrar Hoş Geldin";
            _formSubtitleLabel.Text = "Hesabınıza giriş yaparak devam edin.";
            _submitButton.Text = "Giriş Yap";
            _switchModePrefixLabel.Text = "Hesabın yok mu?";
            _switchModeLinkLabel.Text = "Kayıt Ol";
            _emailBox.FocusInput();
        }

        UpdateSubmitButtonIcon();
        LayoutForm();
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
            LayoutForm();
        }

        string prevText = _submitButton.Text;
        _submitButton.Enabled = false;
        _submitButton.Text = "Bağlanıyor...";
        UpdateSubmitButtonIcon();

        try
        {
            UserProfileDto profile;
            if (_isRegisterMode)
            {
                string fullName = _fullNameBox.Text.Trim();
                if (string.IsNullOrWhiteSpace(fullName))
                {
                    _fullNameBox.HasError = true;
                    ShowError("Lütfen ad ve soyadınızı girin.");
                    _fullNameBox.FocusInput();
                    return;
                }

                if (!string.Equals(_passwordBox.Text, _confirmPasswordBox.Text, StringComparison.Ordinal))
                {
                    _confirmPasswordBox.HasError = true;
                    ShowError("Girdiğiniz şifreler eşleşmiyor.");
                    _confirmPasswordBox.FocusInput();
                    return;
                }

                profile = await _authService.RegisterAsync(new RegisterRequest(
                    fullName,
                    _emailBox.Text,
                    _passwordBox.Text,
                    DefaultReminderMinutes: 60));
            }
            else
            {
                profile = await _authService.LoginAsync(new LoginRequest(
                    _emailBox.Text,
                    _passwordBox.Text));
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
            _passwordBox.FocusInput();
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
        LayoutForm();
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

        bool isDark = ThemePalette.CurrentMode == AppThemeMode.Dark;
        Color gradTop = isDark ? ColorTranslator.FromHtml("#092226") : ColorTranslator.FromHtml("#0B3B3C");
        Color gradBottom = isDark ? ColorTranslator.FromHtml("#061619") : ColorTranslator.FromHtml("#08292A");

        using (var bgBrush = new LinearGradientBrush(panel.ClientRectangle, gradTop, gradBottom, 160f))
        {
            g.FillRectangle(bgBrush, panel.ClientRectangle);
        }

        using (var rightBorder = new Pen(p.Border, 1f))
        {
            g.DrawLine(rightBorder, panel.Width - 1, 0, panel.Width - 1, panel.Height);
        }

        int padX = 28;
        int contentW = panel.Width - padX * 2;
        int blockTop = Math.Max(40, (panel.Height - 400) / 2);

        // Ortalanmış beyaz kep ikonu
        var capSvg = SvgIcons.Get("grad-cap", Color.White);
        using (var bmp = SvgBitmap.Create(capSvg).Render(new Size(42, 42), null))
        {
            g.DrawImage(bmp, (panel.Width - 42) / 2, blockTop, 42, 42);
        }

        // Ortalanmış başlık ve alt başlık
        TextRenderer.DrawText(
            g,
            "Akıllı Asistan",
            ThemeTypography.KpiValue,
            new Rectangle(padX, blockTop + 54, contentW, 38),
            Color.White,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);

        TextRenderer.DrawText(
            g,
            "Ders ve Devamsızlık Takip Sistemi",
            ThemeTypography.Caption,
            new Rectangle(padX, blockTop + 92, contentW, 20),
            p.SidebarText,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);

        // Kısa açıklama paragrafı
        TextRenderer.DrawText(
            g,
            "Akademik hayatınızı daha planlı ve verimli yönetin.",
            ThemeTypography.Body,
            new Rectangle(padX, blockTop + 136, contentW, 42),
            p.SidebarText,
            TextFormatFlags.Left | TextFormatFlags.WordBreak);

        // Minimalist ince çizgili 4 özellik satırı
        (string Icon, string Text)[] features =
        {
            ("schedule", "Ders programınızı takip edin"),
            ("chart", "Devamsızlığınızı analiz edin"),
            ("bell", "Sınav ve ödevlerinizi yönetin"),
            ("ai-import", "Yapay zeka ile destek alın")
        };

        int fy = blockTop + 196;
        Color iconColor = ColorTranslator.FromHtml("#5EEAD4");
        foreach (var (iconName, featureText) in features)
        {
            var fSvg = SvgIcons.Get(iconName, iconColor);
            using (var fBmp = SvgBitmap.Create(fSvg).Render(new Size(18, 18), null))
            {
                g.DrawImage(fBmp, padX, fy + 6, 18, 18);
            }

            TextRenderer.DrawText(
                g,
                featureText,
                ThemeTypography.Body,
                new Rectangle(padX + 28, fy, contentW - 28, 30),
                p.SidebarText,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);

            fy += 36;
        }

        // Alt sol sade sürüm bilgisi
        int footY = panel.Height - 36;
        var clockSvg = SvgIcons.Get("clock", p.SidebarMuted);
        using (var clockBmp = SvgBitmap.Create(clockSvg).Render(new Size(14, 14), null))
        {
            g.DrawImage(clockBmp, padX, footY + 5, 14, 14);
        }

        TextRenderer.DrawText(
            g,
            "v1.0.0",
            ThemeTypography.Caption,
            new Rectangle(padX + 20, footY, contentW - 20, 24),
            p.SidebarMuted,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
    }

    /// <summary>
    /// Sol ikonlu, yumuşak köşeli ve isteğe bağlı şifre göster/gizle butonlu özel giriş kutusu.
    /// </summary>
    private sealed class IconInputBox : Panel
    {
        private readonly string _iconName;
        private readonly bool _isPassword;
        private bool _isHovered;
        private bool _isFocused;
        private bool _hasError;
        private bool _passwordVisible;

        public TextEdit InnerEdit { get; }
        public new string Text => InnerEdit.Text ?? string.Empty;

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool HasError
        {
            get => _hasError;
            set
            {
                if (_hasError != value)
                {
                    _hasError = value;
                    Invalidate();
                }
            }
        }

        public IconInputBox(string iconName, string placeholder, bool isPassword)
        {
            _iconName = iconName;
            _isPassword = isPassword;

            DoubleBuffered = true;
            ResizeRedraw = true;
            Cursor = Cursors.IBeam;

            InnerEdit = new TextEdit();
            InnerEdit.Properties.BorderStyle = BorderStyles.NoBorder;
            InnerEdit.Properties.NullValuePrompt = placeholder;
            InnerEdit.Properties.NullValuePromptShowForEmptyValue = true;
            InnerEdit.Properties.UseSystemPasswordChar = isPassword;
            InnerEdit.Properties.Appearance.Font = ThemeTypography.Body;
            InnerEdit.Properties.Appearance.Options.UseFont = true;
            InnerEdit.Properties.Appearance.Options.UseBackColor = true;
            InnerEdit.Properties.Appearance.Options.UseForeColor = true;
            InnerEdit.Properties.AutoHeight = true;

            InnerEdit.Enter += (_, _) =>
            {
                _isFocused = true;
                SyncInnerColors();
                Invalidate();
            };
            InnerEdit.Leave += (_, _) =>
            {
                _isFocused = false;
                SyncInnerColors();
                Invalidate();
            };
            InnerEdit.MouseEnter += (_, _) =>
            {
                _isHovered = true;
                Invalidate();
            };
            InnerEdit.MouseLeave += (_, _) =>
            {
                if (!ClientRectangle.Contains(PointToClient(MousePosition)))
                {
                    _isHovered = false;
                    Invalidate();
                }
            };

            Controls.Add(InnerEdit);
            Height = InputBoxHeight;
            ApplyTheme();
            LayoutInnerEdit();
        }

        public void FocusInput() => InnerEdit.Focus();

        public void ApplyTheme()
        {
            BackColor = ThemePalette.Surface;
            SyncInnerColors();
            Invalidate();
        }

        private void SyncInnerColors()
        {
            var p = ThemePalette.Current;
            Color fill = _isFocused ? p.Surface : p.SurfaceSubtle;
            InnerEdit.BackColor = fill;
            InnerEdit.Properties.Appearance.BackColor = fill;
            InnerEdit.Properties.Appearance.ForeColor = p.TextPrimary;
            InnerEdit.Properties.AppearanceFocused.BackColor = p.Surface;
            InnerEdit.Properties.AppearanceFocused.ForeColor = p.TextPrimary;
            InnerEdit.Properties.AppearanceFocused.Options.UseBackColor = true;
            InnerEdit.Properties.AppearanceFocused.Options.UseForeColor = true;
        }

        private Rectangle EyeHitRect => new(Width - 40, 0, 40, Height);

        private void LayoutInnerEdit()
        {
            if (InnerEdit is null)
            {
                return;
            }

            int left = 42;
            int right = _isPassword ? 42 : 12;
            int editW = Math.Max(40, Width - left - right);
            int editH = Math.Max(20, InnerEdit.Height);
            int top = Math.Max(4, (Height - editH) / 2);
            InnerEdit.SetBounds(left, top, editW, editH);
        }

        protected override void OnResize(EventArgs eventargs)
        {
            base.OnResize(eventargs);
            LayoutInnerEdit();
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            _isHovered = true;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (!ClientRectangle.Contains(PointToClient(MousePosition)))
            {
                _isHovered = false;
                Invalidate();
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (_isPassword)
            {
                Cursor = EyeHitRect.Contains(e.Location) ? Cursors.Hand : Cursors.IBeam;
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (_isPassword && EyeHitRect.Contains(e.Location))
            {
                _passwordVisible = !_passwordVisible;
                InnerEdit.Properties.UseSystemPasswordChar = !_passwordVisible;
                Invalidate();
                InnerEdit.Focus();
                return;
            }

            InnerEdit.Focus();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (Width < 20 || Height < 20)
            {
                return;
            }

            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var p = ThemePalette.Current;

            g.Clear(p.Surface);

            Color fillColor = _isFocused ? p.Surface : p.SurfaceSubtle;
            Color borderColor = _hasError
                ? p.CriticalFore
                : _isFocused
                    ? p.Primary
                    : _isHovered
                        ? p.TextMuted
                        : p.Border;

            var rect = new RectangleF(0.75f, 0.75f, Width - 1.5f, Height - 1.5f);
            using var path = ModernCardPanel.CreateRoundedPath(rect, 8f);
            using var fillBrush = new SolidBrush(fillColor);
            using var borderPen = new Pen(borderColor, _isFocused || _hasError ? 1.5f : 1.15f);

            g.FillPath(fillBrush, path);
            g.DrawPath(borderPen, path);

            // Sol ikon
            Color leftIconColor = _isFocused ? p.Primary : p.TextMuted;
            var leftSvg = SvgIcons.Get(_iconName, leftIconColor);
            using (var leftBmp = SvgBitmap.Create(leftSvg).Render(new Size(18, 18), null))
            {
                g.DrawImage(leftBmp, 14, (Height - 18) / 2, 18, 18);
            }

            // Sağ göz ikonu (şifre alanlarında)
            if (_isPassword)
            {
                Color eyeColor = _passwordVisible ? p.Primary : p.TextMuted;
                var eyeSvg = SvgIcons.Get(_passwordVisible ? "eye-off" : "eye", eyeColor);
                using var eyeBmp = SvgBitmap.Create(eyeSvg).Render(new Size(18, 18), null);
                g.DrawImage(eyeBmp, Width - 30, (Height - 18) / 2, 18, 18);
            }
        }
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
