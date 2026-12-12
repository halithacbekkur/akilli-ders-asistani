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
/// Güvenli BCrypt + Windows DPAPI "Beni Hatırla" destekli modern Giriş ve Kayıt penceresi.
/// Küçük pencerede tam split-screen, büyütüldüğünde ise sayfa zemininde ortalanmış birleşik
/// iki sütunlu kart düzenine geçer.
/// </summary>
public sealed class AuthForm : XtraForm
{
    private const int CompactCardWidth = 900;
    private const int CompactCardHeight = 650;
    private const int MaximizedCardWidth = 920;
    private const int MaximizedCardHeight = 640;

    private readonly IAuthService _authService;
    private readonly IUserSession _session;

    private readonly DoubleBufferedPanel _canvasPanel;
    private readonly DoubleBufferedPanel _cardShell;
    private readonly DoubleBufferedPanel _brandPanel;
    private readonly Panel _rightPanel;
    private readonly Panel _tabHeaderPanel;
    private readonly Panel _toggleHost;
    private readonly SimpleButton _themeToggleButton;
    private readonly LabelControl _loginTabLabel;
    private readonly LabelControl _registerTabLabel;
    private readonly Panel _headingPanel;
    private readonly Panel _fieldsPanel;
    private readonly Panel _optionsRow;
    private readonly LabelControl _formTitleLabel;
    private readonly LabelControl _formSubtitleLabel;
    private readonly List<Panel> _fieldWrappers = new();
    private readonly List<LabelControl> _fieldLabels = new();
    private readonly LabelControl _kvkkDetailLink;

    private readonly Panel _fullNameGroup;
    private readonly TextEdit _fullNameEdit;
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
        MinimumSize = new Size(880, 660);
        ClientSize = new Size(CompactCardWidth, CompactCardHeight);
        _appIcon = DesignSystem.CreateAppIcon();
        Icon = _appIcon;
        DesignSystem.StyleForm(this);

        // Dış sayfa zemini (tam ekranda birleşik kartı ortalar ve kenarlığını çizer)
        _canvasPanel = new DoubleBufferedPanel
        {
            Dock = DockStyle.Fill,
            BackColor = ThemePalette.PageBackground
        };
        _canvasPanel.Paint += CanvasPanel_Paint;
        _canvasPanel.Resize += (_, _) => UpdateResponsiveLayout();

        // Birleşik iki sütunlu kart kabuğu
        _cardShell = new DoubleBufferedPanel
        {
            BackColor = ThemePalette.Surface
        };

        // Sol Deep Teal marka sütunu
        _brandPanel = new DoubleBufferedPanel
        {
            Dock = DockStyle.Left,
            Width = 324,
            BackColor = ThemePalette.Current.SidebarBackground,
            Padding = new Padding(28)
        };
        _brandPanel.Paint += BrandPanel_Paint;
        _brandPanel.Resize += (_, _) => _brandPanel.Invalidate();

        // Sağ form alanı
        _rightPanel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = ThemePalette.Surface,
            Padding = new Padding(40, 26, 40, 22)
        };

        // Alt çizgili sade sekme çubuğu + sağ üstte canlı tema değiştirici
        _tabHeaderPanel = new Panel
        {
            Dock = DockStyle.Top,
            Height = 40,
            BackColor = ThemePalette.Surface
        };
        _tabHeaderPanel.Paint += TabHeaderPanel_Paint;

        _loginTabLabel = new LabelControl
        {
            Text = "Oturum Aç",
            AutoSizeMode = LabelAutoSizeMode.None,
            Location = new Point(0, 0),
            Size = new Size(116, 36),
            Cursor = Cursors.Hand
        };
        _loginTabLabel.Appearance.TextOptions.HAlignment = HorzAlignment.Center;
        _loginTabLabel.Appearance.TextOptions.VAlignment = VertAlignment.Center;
        _loginTabLabel.Click += (_, _) => SetMode(registerMode: false);

        _registerTabLabel = new LabelControl
        {
            Text = "Kayıt Ol",
            AutoSizeMode = LabelAutoSizeMode.None,
            Location = new Point(122, 0),
            Size = new Size(106, 36),
            Cursor = Cursors.Hand
        };
        _registerTabLabel.Appearance.TextOptions.HAlignment = HorzAlignment.Center;
        _registerTabLabel.Appearance.TextOptions.VAlignment = VertAlignment.Center;
        _registerTabLabel.Click += (_, _) => SetMode(registerMode: true);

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

        // Başlık
        _headingPanel = new Panel
        {
            Dock = DockStyle.Top,
            Height = 68,
            BackColor = ThemePalette.Surface,
            Padding = new Padding(0, 12, 0, 6)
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
            Height = 18
        };
        _formSubtitleLabel.Appearance.Font = ThemeTypography.Caption;
        _formSubtitleLabel.Appearance.ForeColor = ThemePalette.TextSecondary;
        _formSubtitleLabel.Appearance.Options.UseFont = true;
        _formSubtitleLabel.Appearance.Options.UseForeColor = true;

        _headingPanel.Controls.Add(_formSubtitleLabel);
        _headingPanel.Controls.Add(_formTitleLabel);

        // Form alanları (açık yukarıdan aşağıya hizalama ile sıfır boşluk/sıralama hatası)
        _fieldsPanel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = ThemePalette.Surface,
            AutoScroll = true
        };
        _fieldsPanel.Resize += (_, _) => LayoutFields();

        (_fullNameGroup, _fullNameEdit) = CreateTextField("Ad Soyad", "Örn. Halit Hacbekkur");
        (_emailGroup, _emailEdit) = CreateTextField("E-posta Adresi", "ogrenci@eposta.com");

        // Şifre alanı + göz ikonu ile göster/gizle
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
            UpdatePasswordStrength();
            UpdateConfirmMismatch();
        };
        DesignSystem.StyleInput(_passwordEdit);

        _passwordGroup = WrapField("Şifre", _passwordEdit);

        // 3 segmentli şifre güç çubuğu (Şifre alanının hemen altında)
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

        _confirmPasswordEdit = new TextEdit { Dock = DockStyle.Top };
        _confirmPasswordEdit.Properties.NullValuePrompt = "••••••••";
        _confirmPasswordEdit.Properties.NullValuePromptShowForEmptyValue = true;
        _confirmPasswordEdit.Properties.UseSystemPasswordChar = true;
        _confirmPasswordEdit.EditValueChanged += (_, _) => UpdateConfirmMismatch();
        _confirmPasswordEdit.Leave += (_, _) => UpdateConfirmMismatch();
        DesignSystem.StyleInput(_confirmPasswordEdit);
        _confirmPasswordGroup = WrapField("Şifre (Tekrar)", _confirmPasswordEdit);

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

        _optionsRow = new Panel
        {
            Height = 28,
            BackColor = ThemePalette.Surface
        };

        _rememberMeCheck = new CheckEdit
        {
            Text = "Bu bilgisayarda oturumumu hatırla",
            Checked = false,
            Dock = DockStyle.Fill
        };
        _rememberMeCheck.Properties.Appearance.Font = ThemeTypography.Body;
        _rememberMeCheck.Properties.Appearance.Options.UseFont = true;
        DesignSystem.StyleCheckEdit(_rememberMeCheck);
        _optionsRow.Controls.Add(_rememberMeCheck);

        // KVKK ve Kullanım Koşulları onayı (sadece Kayıt Ol sekmesinde zorunlu)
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
            Height = 40,
            AllowFocus = false
        };
        DesignSystem.StylePrimaryButton(_submitButton);
        _submitButton.Click += async (_, _) => await SubmitAsync();

        // Alt mod değiştirme bağlantısı (alanların hemen altında doğal bitiş)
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
        _switchModeLinkLabel.Click += (_, _) => SetMode(!_isRegisterMode);

        _switchModeRow.Controls.Add(_switchModePrefixLabel);
        _switchModeRow.Controls.Add(_switchModeLinkLabel);
        _switchModeRow.Resize += (_, _) => CenterSwitchModePrompt();

        _fieldsPanel.Controls.AddRange(new Control[]
        {
            _fullNameGroup,
            _emailGroup,
            _passwordGroup,
            _strengthPanel,
            _passwordHintLabel,
            _confirmPasswordGroup,
            _confirmMismatchLabel,
            _capsLockLabel,
            _optionsRow,
            _kvkkRow,
            _errorLabel,
            _submitButton,
            _switchModeRow
        });

        _rightPanel.Controls.Add(_fieldsPanel);
        _rightPanel.Controls.Add(_headingPanel);
        _rightPanel.Controls.Add(_tabHeaderPanel);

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

    private void UpdateResponsiveLayout()
    {
        int w = _canvasPanel.ClientSize.Width;
        int h = _canvasPanel.ClientSize.Height;
        if (w <= 0 || h <= 0)
        {
            return;
        }

        _isCardMode = w > 960 || h > 700;

        if (_isCardMode)
        {
            int cardW = Math.Min(MaximizedCardWidth, w - 64);
            int cardH = Math.Min(MaximizedCardHeight, h - 64);
            int left = (w - cardW) / 2;
            int top = (h - cardH) / 2;

            _brandPanel.Width = 340;
            _cardShell.SetBounds(left, top, cardW, cardH);

            var oldRegion = _cardShell.Region;
            using var clipPath = ModernCardPanel.CreateRoundedPath(new RectangleF(0, 0, cardW, cardH), 12f);
            _cardShell.Region = new Region(clipPath);
            oldRegion?.Dispose();
        }
        else
        {
            _brandPanel.Width = 320;
            _cardShell.SetBounds(0, 0, w, h);

            var oldRegion = _cardShell.Region;
            _cardShell.Region = null;
            oldRegion?.Dispose();
        }

        LayoutFields();
        _tabHeaderPanel.Invalidate();
        _strengthPanel.Invalidate();
        _brandPanel.Invalidate();
        _canvasPanel.Invalidate();
    }

    private void LayoutFields()
    {
        int width = _fieldsPanel.ClientSize.Width;
        if (width <= 0)
        {
            return;
        }

        _fieldsPanel.SuspendLayout();
        int y = 6;

        void Place(Control ctrl, int height, int bottomGap)
        {
            if (!ctrl.Visible)
            {
                return;
            }

            ctrl.SetBounds(0, y, width, height);
            y += height + bottomGap;
        }

        Place(_fullNameGroup, 58, 8);
        Place(_emailGroup, 58, 8);
        Place(_passwordGroup, 56, _isRegisterMode ? 4 : 10);
        Place(_strengthPanel, 18, 2);
        Place(_passwordHintLabel, 18, 8);
        Place(_confirmPasswordGroup, 58, 4);
        Place(_confirmMismatchLabel, 18, 4);
        Place(_capsLockLabel, 18, 4);
        Place(_optionsRow, 28, _isRegisterMode ? 2 : 16);
        Place(_kvkkRow, 28, 14);

        if (_errorLabel.Visible)
        {
            var measured = TextRenderer.MeasureText(
                _errorLabel.Text,
                ThemeTypography.Caption,
                new Size(width, 200),
                TextFormatFlags.WordBreak);
            int errH = Math.Max(20, measured.Height + 4);
            Place(_errorLabel, errH, 10);
        }

        Place(_submitButton, 40, 14);
        Place(_switchModeRow, 24, 6);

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
        if (!_isCardMode)
        {
            return;
        }

        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var p = ThemePalette.Current;

        var rect = new RectangleF(
            _cardShell.Left - 1f,
            _cardShell.Top - 1f,
            _cardShell.Width + 1f,
            _cardShell.Height + 1f);

        using var borderPath = ModernCardPanel.CreateRoundedPath(rect, 13f);
        using var borderPen = new Pen(p.Border, 1.25f);
        g.DrawPath(borderPen, borderPath);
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
        _kvkkDetailLink.Appearance.ForeColor = p.Primary;
        _switchModePrefixLabel.Appearance.ForeColor = p.TextSecondary;
        _switchModeLinkLabel.Appearance.ForeColor = p.Primary;

        DesignSystem.StyleInput(_fullNameEdit);
        DesignSystem.StyleInput(_emailEdit);
        DesignSystem.StyleInput(_passwordEdit);
        DesignSystem.StyleInput(_confirmPasswordEdit);
        _eyeButton.ImageOptions.SvgImage = SvgIcons.Get(_passwordVisible ? "eye-off" : "eye", p.TextSecondary);

        DesignSystem.StyleCheckEdit(_rememberMeCheck);
        DesignSystem.StyleCheckEdit(_kvkkCheck);
        DesignSystem.StylePrimaryButton(_submitButton);
        DesignSystem.StyleSecondaryButton(_themeToggleButton);

        bool isDark = ThemePalette.CurrentMode == AppThemeMode.Dark;
        _themeToggleButton.Text = isDark ? "Açık Tema" : "Koyu Tema";
        _themeToggleButton.ImageOptions.SvgImage = SvgIcons.Get(isDark ? "sun" : "moon", p.TextPrimary);

        SetMode(_isRegisterMode);
        _strengthPanel.Invalidate();
        _canvasPanel.Invalidate();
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

        _fullNameGroup.Visible = registerMode;
        _strengthPanel.Visible = registerMode;
        _passwordHintLabel.Visible = registerMode;
        _confirmPasswordGroup.Visible = registerMode;
        _kvkkRow.Visible = registerMode;
        UpdateConfirmMismatch();
        UpdatePasswordStrength();
        UpdateSubmitEnabledState();

        _loginTabLabel.Appearance.Font = registerMode ? ThemeTypography.Body : ThemeTypography.BodyStrong;
        _loginTabLabel.Appearance.ForeColor = registerMode ? ThemePalette.TextSecondary : ThemePalette.Primary;
        _loginTabLabel.Appearance.Options.UseFont = true;
        _loginTabLabel.Appearance.Options.UseForeColor = true;

        _registerTabLabel.Appearance.Font = registerMode ? ThemeTypography.BodyStrong : ThemeTypography.Body;
        _registerTabLabel.Appearance.ForeColor = registerMode ? ThemePalette.Primary : ThemePalette.TextSecondary;
        _registerTabLabel.Appearance.Options.UseFont = true;
        _registerTabLabel.Appearance.Options.UseForeColor = true;

        _tabHeaderPanel.Invalidate();

        if (registerMode)
        {
            _formTitleLabel.Text = "Yeni Hesap Oluştur";
            _formSubtitleLabel.Text = "Derslerini, haftalık programını ve devamsızlık haklarını takip et.";
            _submitButton.Text = "Hesabı Oluştur ve Başla";
            _switchModePrefixLabel.Text = "Zaten hesabın var mı?";
            _switchModeLinkLabel.Text = "Oturum Aç";
            _fullNameEdit.Focus();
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
                if (!string.Equals(_passwordEdit.Text, _confirmPasswordEdit.Text, StringComparison.Ordinal))
                {
                    ShowError("Girdiğiniz şifreler eşleşmiyor.");
                    _confirmPasswordEdit.Focus();
                    return;
                }

                profile = await _authService.RegisterAsync(new RegisterRequest(
                    _fullNameEdit.Text,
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

            if (_rememberMeCheck.Checked)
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
        DesignSystem.StyleInput(edit);
        return (WrapField(label, edit), edit);
    }

    private Panel WrapField(string labelText, Control input)
    {
        var wrapper = new Panel
        {
            Height = 58,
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
        if (sender is not Panel panel)
        {
            return;
        }

        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var p = ThemePalette.Current;

        int x = 30;
        int y = 40;

        var capSvg = SvgIcons.Get("grad-cap", Color.White);
        using (var bmp = SvgBitmap.Create(capSvg).Render(new Size(40, 40), null))
        {
            g.DrawImage(bmp, x, y, 40, 40);
        }

        TextRenderer.DrawText(
            g,
            "Akıllı Asistan",
            ThemeTypography.PageTitle,
            new Rectangle(x, y + 54, panel.Width - 60, 36),
            Color.White,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter);

        TextRenderer.DrawText(
            g,
            "Ders ve Devamsızlık Takip Sistemi",
            ThemeTypography.Body,
            new Rectangle(x, y + 90, panel.Width - 60, 24),
            p.SidebarText,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter);

        string[] highlights =
        {
            "Ders öncesi özel saatli hatırlatma",
            "Ders sonrası tek tıkla yoklama kaydı",
            "Ders bazlı devamsızlık risk analizi",
            "Sınav ve ödev teslim takibi"
        };

        int hy = y + 152;
        foreach (var item in highlights)
        {
            using var dot = new SolidBrush(ColorTranslator.FromHtml("#2DD4BF"));
            g.FillEllipse(dot, x, hy + 7, 7, 7);

            TextRenderer.DrawText(
                g,
                item,
                ThemeTypography.Caption,
                new Rectangle(x + 16, hy, panel.Width - 76, 22),
                p.SidebarText,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
            hy += 34;
        }

        var badgeRect = new RectangleF(x, panel.Height - 66, panel.Width - 60, 38);
        using var bPath = ModernCardPanel.CreateRoundedPath(badgeRect, 8f);
        using var bFill = new SolidBrush(p.SidebarHover);
        g.FillPath(bFill, bPath);

        var lockSvg = SvgIcons.Get("lock", p.SidebarMuted);
        using (var lockBmp = SvgBitmap.Create(lockSvg).Render(new Size(15, 15), null))
        {
            g.DrawImage(lockBmp, x + 12, panel.Height - 55, 15, 15);
        }

        TextRenderer.DrawText(
            g,
            "TLS ile şifreli bağlantı",
            ThemeTypography.Caption,
            new Rectangle(x + 34, panel.Height - 66, panel.Width - 106, 38),
            p.SidebarMuted,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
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
