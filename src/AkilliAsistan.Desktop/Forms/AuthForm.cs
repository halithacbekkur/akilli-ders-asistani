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
/// </summary>
public sealed class AuthForm : XtraForm
{
    private readonly IAuthService _authService;
    private readonly IUserSession _session;

    private readonly Panel _tabHeaderPanel;
    private readonly LabelControl _loginTabLabel;
    private readonly LabelControl _registerTabLabel;
    private readonly LabelControl _formTitleLabel;
    private readonly LabelControl _formSubtitleLabel;

    private readonly Panel _fullNameGroup;
    private readonly TextEdit _fullNameEdit;
    private readonly TextEdit _emailEdit;
    private readonly ButtonEdit _passwordEdit;
    private readonly EditorButton _eyeButton;
    private readonly LabelControl _passwordHintLabel;
    private readonly Panel _confirmPasswordGroup;
    private readonly TextEdit _confirmPasswordEdit;
    private readonly LabelControl _capsLockLabel;
    private readonly CheckEdit _rememberMeCheck;

    private readonly LabelControl _errorLabel;
    private readonly SimpleButton _submitButton;
    private readonly Icon _appIcon;

    private bool _isRegisterMode;
    private bool _passwordVisible;
    private bool _isBusy;

    public AuthForm(IAuthService authService, IUserSession session)
    {
        _authService = authService;
        _session = session;

        Text = "Akıllı Asistan — Oturum Aç";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = true;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(860, 585);
        _appIcon = DesignSystem.CreateAppIcon();
        Icon = _appIcon;
        DesignSystem.StyleForm(this);

        // Sol Deep Teal marka sütunu
        var brandPanel = new Panel
        {
            Dock = DockStyle.Left,
            Width = 316,
            BackColor = ThemePalette.Current.SidebarBackground,
            Padding = new Padding(28)
        };
        brandPanel.Paint += BrandPanel_Paint;

        // Sağ form alanı
        var rightPanel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = ThemePalette.Surface,
            Padding = new Padding(42, 30, 42, 28)
        };

        // Alt çizgili sade sekme çubuğu (ana aksiyon butonundan görsel olarak net ayrılır)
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
            Size = new Size(120, 36),
            Cursor = Cursors.Hand
        };
        _loginTabLabel.Appearance.TextOptions.HAlignment = HorzAlignment.Center;
        _loginTabLabel.Appearance.TextOptions.VAlignment = VertAlignment.Center;
        _loginTabLabel.Click += (_, _) => SetMode(registerMode: false);

        _registerTabLabel = new LabelControl
        {
            Text = "Kayıt Ol",
            AutoSizeMode = LabelAutoSizeMode.None,
            Location = new Point(128, 0),
            Size = new Size(110, 36),
            Cursor = Cursors.Hand
        };
        _registerTabLabel.Appearance.TextOptions.HAlignment = HorzAlignment.Center;
        _registerTabLabel.Appearance.TextOptions.VAlignment = VertAlignment.Center;
        _registerTabLabel.Click += (_, _) => SetMode(registerMode: true);

        _tabHeaderPanel.Controls.Add(_loginTabLabel);
        _tabHeaderPanel.Controls.Add(_registerTabLabel);

        // Başlık
        var headingPanel = new Panel
        {
            Dock = DockStyle.Top,
            Height = 72,
            BackColor = ThemePalette.Surface,
            Padding = new Padding(0, 14, 0, 6)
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
            Height = 20
        };
        _formSubtitleLabel.Appearance.Font = ThemeTypography.Caption;
        _formSubtitleLabel.Appearance.ForeColor = ThemePalette.TextSecondary;
        _formSubtitleLabel.Appearance.Options.UseFont = true;
        _formSubtitleLabel.Appearance.Options.UseForeColor = true;

        headingPanel.Controls.Add(_formSubtitleLabel);
        headingPanel.Controls.Add(_formTitleLabel);

        // Form alanları
        var fieldsPanel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = ThemePalette.Surface,
            Padding = new Padding(0, 6, 0, 0)
        };

        (_fullNameGroup, _fullNameEdit) = CreateTextField("Ad Soyad", "Örn. Halit Hacbekkur");
        var (emailGroup, emailEdit) = CreateTextField("E-posta Adresi", "ogrenci@eposta.com");
        _emailEdit = emailEdit;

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
        DesignSystem.StyleInput(_passwordEdit);

        var passwordGroup = WrapField("Şifre", _passwordEdit);
        passwordGroup.Height = 60;
        passwordGroup.Padding = new Padding(0, 0, 0, 2);

        _passwordHintLabel = new LabelControl
        {
            Dock = DockStyle.Top,
            Text = "En az 8 karakter kullanın.",
            AutoSizeMode = LabelAutoSizeMode.None,
            Height = 20
        };
        _passwordHintLabel.Appearance.Font = ThemeTypography.Caption;
        _passwordHintLabel.Appearance.ForeColor = ThemePalette.TextSecondary;
        _passwordHintLabel.Appearance.Options.UseFont = true;
        _passwordHintLabel.Appearance.Options.UseForeColor = true;

        _confirmPasswordEdit = new TextEdit { Dock = DockStyle.Top };
        _confirmPasswordEdit.Properties.NullValuePrompt = "••••••••";
        _confirmPasswordEdit.Properties.NullValuePromptShowForEmptyValue = true;
        _confirmPasswordEdit.Properties.UseSystemPasswordChar = true;
        DesignSystem.StyleInput(_confirmPasswordEdit);
        _confirmPasswordGroup = WrapField("Şifre (Tekrar)", _confirmPasswordEdit);

        _capsLockLabel = new LabelControl
        {
            Dock = DockStyle.Top,
            Text = "Caps Lock açık — büyük harf yazılıyor.",
            AutoSizeMode = LabelAutoSizeMode.None,
            Height = 20,
            Visible = false
        };
        _capsLockLabel.Appearance.Font = ThemeTypography.Caption;
        _capsLockLabel.Appearance.ForeColor = ThemePalette.WarningFore;
        _capsLockLabel.Appearance.Options.UseFont = true;
        _capsLockLabel.Appearance.Options.UseForeColor = true;

        var optionsRow = new Panel
        {
            Dock = DockStyle.Top,
            Height = 44,
            BackColor = ThemePalette.Surface,
            Padding = new Padding(0, 4, 0, 12)
        };

        _rememberMeCheck = new CheckEdit
        {
            Text = "Bu bilgisayarda oturumumu hatırla",
            Checked = false,
            Dock = DockStyle.Fill
        };
        _rememberMeCheck.Properties.Appearance.Font = ThemeTypography.Body;
        _rememberMeCheck.Properties.Appearance.ForeColor = ThemePalette.TextPrimary;
        _rememberMeCheck.Properties.Appearance.Options.UseFont = true;
        _rememberMeCheck.Properties.Appearance.Options.UseForeColor = true;
        optionsRow.Controls.Add(_rememberMeCheck);

        _errorLabel = new LabelControl
        {
            Dock = DockStyle.Top,
            AutoSizeMode = LabelAutoSizeMode.Vertical,
            Visible = false,
            Padding = new Padding(0, 4, 0, 8)
        };
        _errorLabel.Appearance.Font = ThemeTypography.Caption;
        _errorLabel.Appearance.ForeColor = ThemePalette.CriticalFore;
        _errorLabel.Appearance.Options.UseFont = true;
        _errorLabel.Appearance.Options.UseForeColor = true;

        _submitButton = new SimpleButton
        {
            Dock = DockStyle.Bottom,
            Height = 40,
            AllowFocus = false
        };
        DesignSystem.StylePrimaryButton(_submitButton);
        _submitButton.Click += async (_, _) => await SubmitAsync();

        // Dock.Top ters sırada eklenir
        fieldsPanel.Controls.Add(_errorLabel);
        fieldsPanel.Controls.Add(optionsRow);
        fieldsPanel.Controls.Add(_capsLockLabel);
        fieldsPanel.Controls.Add(_confirmPasswordGroup);
        fieldsPanel.Controls.Add(_passwordHintLabel);
        fieldsPanel.Controls.Add(passwordGroup);
        fieldsPanel.Controls.Add(emailGroup);
        fieldsPanel.Controls.Add(_fullNameGroup);
        fieldsPanel.Controls.Add(_submitButton);

        rightPanel.Controls.Add(fieldsPanel);
        rightPanel.Controls.Add(headingPanel);
        rightPanel.Controls.Add(_tabHeaderPanel);

        Controls.Add(rightPanel);
        Controls.Add(brandPanel);

        AcceptButton = _submitButton;
        SetMode(registerMode: false);
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _appIcon.Dispose();
        base.OnFormClosed(e);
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
        _capsLockLabel.Visible = Control.IsKeyLocked(Keys.CapsLock);
    }

    private void SetMode(bool registerMode)
    {
        _isRegisterMode = registerMode;
        _errorLabel.Visible = false;

        _fullNameGroup.Visible = registerMode;
        _confirmPasswordGroup.Visible = registerMode;
        _passwordHintLabel.Visible = registerMode;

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
            _fullNameEdit.Focus();
        }
        else
        {
            _formTitleLabel.Text = "Tekrar Hoş Geldin";
            _formSubtitleLabel.Text = "Kayıtlı e-posta adresin ve şifrenle devam et.";
            _submitButton.Text = "Oturum Aç";
            _emailEdit.Focus();
        }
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
        _errorLabel.Visible = false;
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
                _submitButton.Enabled = true;
                _submitButton.Text = prevText;
            }
        }
    }

    private void ShowError(string message)
    {
        _errorLabel.Text = message;
        _errorLabel.Visible = true;
    }

    private static (Panel Container, TextEdit Edit) CreateTextField(string label, string placeholder)
    {
        var edit = new TextEdit { Dock = DockStyle.Top };
        edit.Properties.NullValuePrompt = placeholder;
        edit.Properties.NullValuePromptShowForEmptyValue = true;
        DesignSystem.StyleInput(edit);
        return (WrapField(label, edit), edit);
    }

    private static Panel WrapField(string labelText, Control input)
    {
        var wrapper = new Panel
        {
            Dock = DockStyle.Top,
            Height = 66,
            BackColor = ThemePalette.Surface,
            Padding = new Padding(0, 0, 0, 8)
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

        int x = 28;
        int y = 36;

        var capSvg = SvgIcons.Get("grad-cap", Color.White);
        using (var bmp = SvgBitmap.Create(capSvg).Render(new Size(40, 40), null))
        {
            g.DrawImage(bmp, x, y, 40, 40);
        }

        TextRenderer.DrawText(
            g,
            "Akıllı Asistan",
            ThemeTypography.PageTitle,
            new Rectangle(x, y + 54, panel.Width - 56, 36),
            Color.White,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter);

        TextRenderer.DrawText(
            g,
            "Ders ve Devamsızlık Takip Sistemi",
            ThemeTypography.Body,
            new Rectangle(x, y + 90, panel.Width - 56, 24),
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
                new Rectangle(x + 16, hy, panel.Width - 72, 22),
                p.SidebarText,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
            hy += 32;
        }

        var badgeRect = new RectangleF(x, panel.Height - 66, panel.Width - 56, 38);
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
            new Rectangle(x + 34, panel.Height - 66, panel.Width - 102, 38),
            p.SidebarMuted,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
    }
}
