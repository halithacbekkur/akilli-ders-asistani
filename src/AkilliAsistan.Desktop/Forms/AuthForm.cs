using System.Drawing.Drawing2D;
using AkilliAsistan.Core.Exceptions;
using AkilliAsistan.Core.Interfaces;
using AkilliAsistan.Desktop.Controls;
using AkilliAsistan.Desktop.Theme;
using AkilliAsistan.Services.DTOs;
using AkilliAsistan.Services.Interfaces;
using DevExpress.Utils;
using DevExpress.Utils.Svg;
using DevExpress.XtraEditors;

namespace AkilliAsistan.Desktop.Forms;

/// <summary>
/// Neon PostgreSQL + BCrypt destekli modern Giriş ve Kayıt penceresi.
/// </summary>
public sealed class AuthForm : XtraForm
{
    private readonly IAuthService _authService;
    private readonly IUserSession _session;

    private readonly SimpleButton _loginTabButton;
    private readonly SimpleButton _registerTabButton;
    private readonly LabelControl _formTitleLabel;
    private readonly LabelControl _formSubtitleLabel;

    private readonly Panel _fullNameGroup;
    private readonly TextEdit _fullNameEdit;
    private readonly TextEdit _emailEdit;
    private readonly TextEdit _passwordEdit;
    private readonly Panel _reminderGroup;
    private readonly SpinEdit _reminderSpin;

    private readonly LabelControl _errorLabel;
    private readonly SimpleButton _submitButton;
    private readonly Icon _appIcon;

    private bool _isRegisterMode;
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
        ClientSize = new Size(840, 520);
        _appIcon = DesignSystem.CreateAppIcon();
        Icon = _appIcon;
        DesignSystem.StyleForm(this);

        // Sol Deep Teal marka sütunu
        var brandPanel = new Panel
        {
            Dock = DockStyle.Left,
            Width = 310,
            BackColor = ThemePalette.Light.SidebarBackground,
            Padding = new Padding(28)
        };
        brandPanel.Paint += BrandPanel_Paint;

        // Sağ form alanı
        var rightPanel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = ThemePalette.Surface,
            Padding = new Padding(40, 32, 40, 28)
        };

        // Mod sekmeleri (Giriş Yap / Kayıt Ol)
        var tabRow = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 38,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = ThemePalette.Surface,
            Margin = Padding.Empty
        };
        tabRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
        tabRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
        tabRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

        _loginTabButton = new SimpleButton { Text = "Giriş Yap", Dock = DockStyle.Fill, Margin = new Padding(0, 0, 6, 0), AllowFocus = false };
        _registerTabButton = new SimpleButton { Text = "Kayıt Ol", Dock = DockStyle.Fill, Margin = new Padding(6, 0, 0, 0), AllowFocus = false };
        _loginTabButton.Click += (_, _) => SetMode(registerMode: false);
        _registerTabButton.Click += (_, _) => SetMode(registerMode: true);

        tabRow.Controls.Add(_loginTabButton, 0, 0);
        tabRow.Controls.Add(_registerTabButton, 1, 0);

        // Başlık
        var headingPanel = new Panel
        {
            Dock = DockStyle.Top,
            Height = 66,
            BackColor = ThemePalette.Surface,
            Padding = new Padding(0, 14, 0, 4)
        };

        _formTitleLabel = new LabelControl
        {
            Dock = DockStyle.Top,
            AutoSizeMode = LabelAutoSizeMode.None,
            Height = 30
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
        var (emailGroup, emailEdit) = CreateTextField("E-posta Adresi", "ornek@firat.edu.tr");
        _emailEdit = emailEdit;

        var (passwordGroup, passwordEdit) = CreateTextField("Parola", "En az 6 karakter", isPassword: true);
        _passwordEdit = passwordEdit;

        _reminderSpin = new SpinEdit { Dock = DockStyle.Top };
        _reminderSpin.Properties.MinValue = 0;
        _reminderSpin.Properties.MaxValue = 240;
        _reminderSpin.Properties.IsFloatValue = false;
        _reminderSpin.EditValue = 60;
        DesignSystem.StyleInput(_reminderSpin);

        _reminderGroup = WrapField("Varsayılan Ders Öncesi Hatırlatma (dakika)", _reminderSpin);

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
            Height = 38,
            AllowFocus = false
        };
        DesignSystem.StylePrimaryButton(_submitButton);
        _submitButton.Click += async (_, _) => await SubmitAsync();

        // Dock.Top ters sırada eklenir
        fieldsPanel.Controls.Add(_errorLabel);
        fieldsPanel.Controls.Add(_reminderGroup);
        fieldsPanel.Controls.Add(passwordGroup);
        fieldsPanel.Controls.Add(emailGroup);
        fieldsPanel.Controls.Add(_fullNameGroup);
        fieldsPanel.Controls.Add(_submitButton);

        rightPanel.Controls.Add(fieldsPanel);
        rightPanel.Controls.Add(headingPanel);
        rightPanel.Controls.Add(tabRow);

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

    private void SetMode(bool registerMode)
    {
        _isRegisterMode = registerMode;
        _errorLabel.Visible = false;

        _fullNameGroup.Visible = registerMode;
        _reminderGroup.Visible = registerMode;

        if (registerMode)
        {
            DesignSystem.StylePrimaryButton(_registerTabButton);
            DesignSystem.StyleSecondaryButton(_loginTabButton);
            _formTitleLabel.Text = "Yeni Hesap Oluştur";
            _formSubtitleLabel.Text = "Üniversite derslerini ve devamsızlık haklarını takip etmeye başla.";
            _submitButton.Text = "Hesap Oluştur";
            _fullNameEdit.Focus();
        }
        else
        {
            DesignSystem.StylePrimaryButton(_loginTabButton);
            DesignSystem.StyleSecondaryButton(_registerTabButton);
            _formTitleLabel.Text = "Tekrar Hoş Geldin";
            _formSubtitleLabel.Text = "Kayıtlı e-posta adresin ve parolanla giriş yap.";
            _submitButton.Text = "Giriş Yap";
            _emailEdit.Focus();
        }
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
                int reminderMinutes = Convert.ToInt32(_reminderSpin.EditValue ?? 60);
                profile = await _authService.RegisterAsync(new RegisterRequest(
                    _fullNameEdit.Text,
                    _emailEdit.Text,
                    _passwordEdit.Text,
                    reminderMinutes));
            }
            else
            {
                profile = await _authService.LoginAsync(new LoginRequest(
                    _emailEdit.Text,
                    _passwordEdit.Text));
            }

            _session.SetUser(profile.Id, profile.Email, profile.FullName);
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (DomainException ex)
        {
            ShowError(ex.Message);
        }
        catch
        {
            ShowError("Sunucuya bağlanılamadı. İnternet bağlantınızı kontrol edip tekrar deneyin.");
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

    private static (Panel Container, TextEdit Edit) CreateTextField(string label, string placeholder, bool isPassword = false)
    {
        var edit = new TextEdit { Dock = DockStyle.Top };
        edit.Properties.NullValuePrompt = placeholder;
        edit.Properties.NullValuePromptShowForEmptyValue = true;
        if (isPassword)
        {
            edit.Properties.UseSystemPasswordChar = true;
        }
        DesignSystem.StyleInput(edit);
        return (WrapField(label, edit), edit);
    }

    private static Panel WrapField(string labelText, Control input)
    {
        var wrapper = new Panel
        {
            Dock = DockStyle.Top,
            Height = 64,
            BackColor = ThemePalette.Surface,
            Padding = new Padding(0, 0, 0, 8)
        };

        var label = new LabelControl
        {
            Text = labelText,
            Dock = DockStyle.Top,
            AutoSizeMode = LabelAutoSizeMode.None,
            Height = 20
        };
        label.Appearance.Font = ThemeTypography.Caption;
        label.Appearance.ForeColor = ThemePalette.TextSecondary;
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
        var p = ThemePalette.Light;

        int x = 28;
        int y = 36;

        var capSvg = SvgIcons.Get("grad-cap", Color.White);
        using (var bmp = SvgBitmap.Create(capSvg).Render(new Size(34, 34), null))
        {
            g.DrawImage(bmp, x, y, 34, 34);
        }

        TextRenderer.DrawText(
            g,
            "Akıllı Asistan",
            ThemeTypography.PageTitle,
            new Rectangle(x, y + 48, panel.Width - 56, 36),
            Color.White,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter);

        TextRenderer.DrawText(
            g,
            "Ders ve Devamsızlık Takip Sistemi",
            ThemeTypography.Body,
            new Rectangle(x, y + 84, panel.Width - 56, 24),
            p.SidebarText,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter);

        string[] highlights =
        {
            "Ders öncesi özel saatli hatırlatma",
            "Ders sonrası tek tıkla yoklama kaydı",
            "Ders bazlı devamsızlık risk analizi",
            "Sınav ve ödev teslim takibi"
        };

        int hy = y + 146;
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

        TextRenderer.DrawText(
            g,
            "Neon PostgreSQL • Şifreli Oturum",
            ThemeTypography.Caption,
            new Rectangle(x + 12, panel.Height - 66, panel.Width - 80, 38),
            p.SidebarMuted,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
    }
}
