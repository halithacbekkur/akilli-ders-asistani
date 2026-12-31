using System.Drawing.Drawing2D;
using System.Globalization;
using AkilliAsistan.Core.Exceptions;
using AkilliAsistan.Core.Interfaces;
using AkilliAsistan.Desktop.Controls;
using AkilliAsistan.Desktop.Infrastructure;
using AkilliAsistan.Desktop.Theme;
using AkilliAsistan.Services.Interfaces;
using DevExpress.Utils;
using DevExpress.XtraEditors;

namespace AkilliAsistan.Desktop.Views;

/// <summary>
/// Öğrenci profil kartı (fotoğraf / avatar rengi), canlı akademik özet, kişisel bilgiler ve şifre değiştirme ekranı.
/// </summary>
public sealed class ProfileView : XtraUserControl
{
    private readonly IUserSession _session;
    private readonly IAuthService? _authService;
    private readonly ICourseService? _courseService;
    private readonly IAssignmentService? _assignmentService;
    private readonly IExamService? _examService;
    private readonly IDashboardService? _dashboardService;

    private readonly TableLayoutPanel _root;
    private readonly ModernCardPanel _heroCard;
    private readonly Panel _heroInner;
    private readonly Panel _avatarPanel;
    private readonly LabelControl _heroNameLabel;
    private readonly LabelControl _heroMetaLabel;
    private readonly Panel _heroBadgesPanel;
    private readonly Panel _swatchPanel;
    private readonly SimpleButton _uploadPhotoBtn;
    private readonly SimpleButton _removePhotoBtn;

    private readonly TableLayoutPanel _statsStrip;
    private readonly ProfileStatCard _coursesStat;
    private readonly ProfileStatCard _attendanceStat;
    private readonly ProfileStatCard _assignmentsStat;
    private readonly ProfileStatCard _examsStat;

    private readonly TableLayoutPanel _bottomGrid;
    private readonly ModernCardPanel _infoCard;
    private readonly Panel _infoBody;
    private readonly LabelControl _infoTitle;
    private readonly LabelControl _fullNameCaption;
    private readonly TextEdit _fullNameEdit;
    private readonly LabelControl _deptCaption;
    private readonly TextEdit _deptEdit;
    private readonly LabelControl _gradeCaption;
    private readonly TextEdit _gradeEdit;
    private readonly LabelControl _emailCaption;
    private readonly TextEdit _emailEdit;
    private readonly SimpleButton _saveInfoBtn;
    private readonly LabelControl _infoStatusLabel;

    private readonly ModernCardPanel _securityCard;
    private readonly Panel _securityBody;
    private readonly LabelControl _securityTitle;
    private readonly LabelControl _currentPwdCaption;
    private readonly TextEdit _currentPwdEdit;
    private readonly LabelControl _newPwdCaption;
    private readonly TextEdit _newPwdEdit;
    private readonly LabelControl _confirmPwdCaption;
    private readonly TextEdit _confirmPwdEdit;
    private readonly Panel _strengthBarPanel;
    private readonly LabelControl _pwdHintLabel;
    private readonly SimpleButton _changePwdBtn;
    private readonly LabelControl _securityStatusLabel;

    private string _memberSinceText = "Aralık 2026";
    private string _selectedColorHex = UserProfilePrefsStore.AvatarPalette[0];

    public event EventHandler? ProfileUpdated;

    public ProfileView(
        IUserSession session,
        IAuthService? authService = null,
        ICourseService? courseService = null,
        IAssignmentService? assignmentService = null,
        IExamService? examService = null,
        IDashboardService? dashboardService = null)
    {
        _session = session;
        _authService = authService;
        _courseService = courseService;
        _assignmentService = assignmentService;
        _examService = examService;
        _dashboardService = dashboardService;

        Dock = DockStyle.Fill;
        Padding = new Padding(ThemeSpacing.OuterMargin, 8, ThemeSpacing.OuterMargin, ThemeSpacing.OuterMargin);

        _root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        _root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        _root.RowStyles.Add(new RowStyle(SizeType.Absolute, 128f));
        _root.RowStyles.Add(new RowStyle(SizeType.Absolute, 102f));
        _root.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

        // 1) Üst Hero Profil Kartı
        _heroCard = new ModernCardPanel
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 0, 0, ThemeSpacing.ItemGap)
        };
        _heroInner = new Panel { Dock = DockStyle.Fill };

        _avatarPanel = new Panel
        {
            Size = new Size(70, 70),
            Location = new Point(4, 6),
            Cursor = Cursors.Hand
        };
        _avatarPanel.Paint += (_, e) =>
        {
            using var font = new Font(ThemeTypography.PageTitle.FontFamily, 20f, FontStyle.Bold);
            UserProfilePrefsStore.DrawCircularAvatar(
                e.Graphics,
                new RectangleF(2, 2, 66, 66),
                _session.CurrentUserId,
                GetInitials(),
                font);
        };
        _avatarPanel.Click += (_, _) => UploadPhoto();

        _heroNameLabel = new LabelControl
        {
            Text = "Öğrenci",
            Location = new Point(90, 6),
            AutoSizeMode = LabelAutoSizeMode.Horizontal
        };
        _heroNameLabel.Appearance.Font = ThemeTypography.PageTitle;
        _heroNameLabel.Appearance.Options.UseFont = true;
        _heroNameLabel.Appearance.Options.UseForeColor = true;

        _heroMetaLabel = new LabelControl
        {
            Text = "ogrenci@firat.edu.tr · Yazılım Mühendisliği · 2. Sınıf",
            Location = new Point(90, 36),
            AutoSizeMode = LabelAutoSizeMode.Horizontal
        };
        _heroMetaLabel.Appearance.Font = ThemeTypography.Body;
        _heroMetaLabel.Appearance.Options.UseFont = true;
        _heroMetaLabel.Appearance.Options.UseForeColor = true;

        _heroBadgesPanel = new Panel
        {
            Location = new Point(90, 60),
            Size = new Size(340, 22)
        };
        _heroBadgesPanel.Paint += PaintHeroBadges;

        // Sağ tarafta avatar renk noktaları + fotoğraf yükle/kaldır
        var heroRight = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            Width = 400,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            Padding = new Padding(0, 18, 0, 0)
        };

        _uploadPhotoBtn = new SimpleButton { Text = "Fotoğraf Seç", Width = 138, AllowFocus = false };
        _uploadPhotoBtn.ImageOptions.SvgImageSize = new Size(14, 14);
        _uploadPhotoBtn.Click += (_, _) => UploadPhoto();

        _removePhotoBtn = new SimpleButton { Text = "Kaldır", Width = 78, Margin = new Padding(0, 0, 8, 0), AllowFocus = false, Visible = false };
        _removePhotoBtn.Click += (_, _) => RemovePhoto();

        _swatchPanel = new Panel
        {
            Width = 148,
            Height = 34,
            Margin = new Padding(0, 0, 10, 0),
            Cursor = Cursors.Hand
        };
        _swatchPanel.Paint += PaintColorSwatches;
        _swatchPanel.MouseClick += SwatchPanel_MouseClick;

        heroRight.Controls.Add(_uploadPhotoBtn);
        heroRight.Controls.Add(_removePhotoBtn);
        heroRight.Controls.Add(_swatchPanel);

        _heroInner.Controls.Add(heroRight);
        _heroInner.Controls.Add(_avatarPanel);
        _heroInner.Controls.Add(_heroNameLabel);
        _heroInner.Controls.Add(_heroMetaLabel);
        _heroInner.Controls.Add(_heroBadgesPanel);
        _heroCard.Controls.Add(_heroInner);

        // 2) 4'lü Canlı Akademik Özet Şeridi
        _statsStrip = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 4,
            RowCount = 1,
            Margin = new Padding(0, 0, 0, ThemeSpacing.ItemGap),
            Padding = Padding.Empty
        };
        for (int i = 0; i < 4; i++)
        {
            _statsStrip.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25f));
        }
        _statsStrip.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

        _coursesStat = new ProfileStatCard("Aktif Ders", "courses") { Dock = DockStyle.Fill, Margin = new Padding(0, 0, ThemeSpacing.ItemGap, 0) };
        _attendanceStat = new ProfileStatCard("Genel Devam", "attendance") { Dock = DockStyle.Fill, Margin = new Padding(0, 0, ThemeSpacing.ItemGap, 0) };
        _assignmentsStat = new ProfileStatCard("Tamamlanan Ödev", "assignments") { Dock = DockStyle.Fill, Margin = new Padding(0, 0, ThemeSpacing.ItemGap, 0) };
        _examsStat = new ProfileStatCard("Yaklaşan Sınav", "exams") { Dock = DockStyle.Fill, Margin = Padding.Empty };

        _statsStrip.Controls.Add(_coursesStat, 0, 0);
        _statsStrip.Controls.Add(_attendanceStat, 1, 0);
        _statsStrip.Controls.Add(_assignmentsStat, 2, 0);
        _statsStrip.Controls.Add(_examsStat, 3, 0);

        // 3) Alt İki Kart: Sol = Kişisel & Akademik Bilgiler, Sağ = Şifre & Güvenlik
        _bottomGrid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        _bottomGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
        _bottomGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
        _bottomGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

        // Sol Kart
        _infoCard = new ModernCardPanel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, ThemeSpacing.ItemGap, 0) };
        _infoBody = new Panel { Dock = DockStyle.Fill };

        _infoTitle = CreateSectionTitle("Kişisel ve Akademik Bilgiler");
        _fullNameCaption = CreateFieldLabel("Ad Soyad");
        _fullNameEdit = new TextEdit { Dock = DockStyle.Top };

        var academicRow = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 62,
            ColumnCount = 2,
            RowCount = 2,
            Margin = new Padding(0, 6, 0, 0),
            Padding = Padding.Empty
        };
        academicRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 62f));
        academicRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38f));
        academicRow.RowStyles.Add(new RowStyle(SizeType.Absolute, 22f));
        academicRow.RowStyles.Add(new RowStyle(SizeType.Absolute, 38f));

        _deptCaption = CreateInlineLabel("Bölüm");
        _gradeCaption = CreateInlineLabel("Sınıf");
        _deptEdit = new TextEdit { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 10, 0) };
        _gradeEdit = new TextEdit { Dock = DockStyle.Fill, Margin = Padding.Empty };

        academicRow.Controls.Add(_deptCaption, 0, 0);
        academicRow.Controls.Add(_gradeCaption, 1, 0);
        academicRow.Controls.Add(_deptEdit, 0, 1);
        academicRow.Controls.Add(_gradeEdit, 1, 1);

        _emailCaption = CreateFieldLabel("E-posta Adresi (Salt Okunur)");
        _emailEdit = new TextEdit { Dock = DockStyle.Top };
        _emailEdit.Properties.ReadOnly = true;

        var infoBtnRow = new Panel { Dock = DockStyle.Top, Height = 50, Padding = new Padding(0, 14, 0, 0) };
        _saveInfoBtn = new SimpleButton { Text = "Bilgileri Kaydet", Width = 148, Location = new Point(0, 14), AllowFocus = false };
        _saveInfoBtn.Click += async (_, _) => await SaveProfileInfoAsync();
        infoBtnRow.Controls.Add(_saveInfoBtn);

        _infoStatusLabel = CreateStatusLabel();

        _infoBody.Controls.Add(_infoStatusLabel);
        _infoBody.Controls.Add(infoBtnRow);
        _infoBody.Controls.Add(_emailEdit);
        _infoBody.Controls.Add(_emailCaption);
        _infoBody.Controls.Add(academicRow);
        _infoBody.Controls.Add(_fullNameEdit);
        _infoBody.Controls.Add(_fullNameCaption);
        _infoBody.Controls.Add(_infoTitle);
        _infoCard.Controls.Add(_infoBody);

        // Sağ Kart
        _securityCard = new ModernCardPanel { Dock = DockStyle.Fill, Margin = Padding.Empty };
        _securityBody = new Panel { Dock = DockStyle.Fill };

        _securityTitle = CreateSectionTitle("Şifre ve Hesap Güvenliği");
        _currentPwdCaption = CreateFieldLabel("Mevcut Şifre");
        _currentPwdEdit = new TextEdit { Dock = DockStyle.Top };
        _currentPwdEdit.Properties.UseSystemPasswordChar = true;
        _currentPwdEdit.Properties.NullValuePrompt = "Mevcut şifreniz";
        _currentPwdEdit.Properties.NullValuePromptShowForEmptyValue = true;

        var pwdRow = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 62,
            ColumnCount = 2,
            RowCount = 2,
            Margin = new Padding(0, 6, 0, 0),
            Padding = Padding.Empty
        };
        pwdRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
        pwdRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
        pwdRow.RowStyles.Add(new RowStyle(SizeType.Absolute, 22f));
        pwdRow.RowStyles.Add(new RowStyle(SizeType.Absolute, 38f));

        _newPwdCaption = CreateInlineLabel("Yeni Şifre");
        _confirmPwdCaption = CreateInlineLabel("Yeni Şifre (Tekrar)");
        _newPwdEdit = new TextEdit { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 10, 0) };
        _newPwdEdit.Properties.UseSystemPasswordChar = true;
        _newPwdEdit.Properties.NullValuePrompt = "En az 8 karakter";
        _newPwdEdit.Properties.NullValuePromptShowForEmptyValue = true;
        _newPwdEdit.EditValueChanged += (_, _) => _strengthBarPanel?.Invalidate();

        _confirmPwdEdit = new TextEdit { Dock = DockStyle.Fill, Margin = Padding.Empty };
        _confirmPwdEdit.Properties.UseSystemPasswordChar = true;
        _confirmPwdEdit.Properties.NullValuePrompt = "Tekrar girin";
        _confirmPwdEdit.Properties.NullValuePromptShowForEmptyValue = true;

        pwdRow.Controls.Add(_newPwdCaption, 0, 0);
        pwdRow.Controls.Add(_confirmPwdCaption, 1, 0);
        pwdRow.Controls.Add(_newPwdEdit, 0, 1);
        pwdRow.Controls.Add(_confirmPwdEdit, 1, 1);

        _strengthBarPanel = new Panel { Dock = DockStyle.Top, Height = 14, Padding = new Padding(0, 6, 0, 0) };
        _strengthBarPanel.Paint += PaintStrengthBar;

        _pwdHintLabel = new LabelControl
        {
            Text = "En az 8 karakter; rakam ve büyük/küçük harf önerilir.",
            Dock = DockStyle.Top,
            AutoSizeMode = LabelAutoSizeMode.None,
            Height = 20
        };
        _pwdHintLabel.Appearance.Font = ThemeTypography.Caption;
        _pwdHintLabel.Appearance.Options.UseFont = true;
        _pwdHintLabel.Appearance.Options.UseForeColor = true;

        var pwdBtnRow = new Panel { Dock = DockStyle.Top, Height = 50, Padding = new Padding(0, 10, 0, 0) };
        _changePwdBtn = new SimpleButton { Text = "Şifreyi Güncelle", Width = 148, Location = new Point(0, 10), AllowFocus = false };
        _changePwdBtn.Click += async (_, _) => await ChangePasswordAsync();
        pwdBtnRow.Controls.Add(_changePwdBtn);

        _securityStatusLabel = CreateStatusLabel();

        _securityBody.Controls.Add(_securityStatusLabel);
        _securityBody.Controls.Add(pwdBtnRow);
        _securityBody.Controls.Add(_pwdHintLabel);
        _securityBody.Controls.Add(_strengthBarPanel);
        _securityBody.Controls.Add(pwdRow);
        _securityBody.Controls.Add(_currentPwdEdit);
        _securityBody.Controls.Add(_currentPwdCaption);
        _securityBody.Controls.Add(_securityTitle);
        _securityCard.Controls.Add(_securityBody);

        _bottomGrid.Controls.Add(_infoCard, 0, 0);
        _bottomGrid.Controls.Add(_securityCard, 1, 0);

        _root.Controls.Add(_heroCard, 0, 0);
        _root.Controls.Add(_statsStrip, 0, 1);
        _root.Controls.Add(_bottomGrid, 0, 2);
        Controls.Add(_root);

        ApplyTheme();
        ThemePalette.AttachLazyTheme(this, ApplyTheme);
    }

    private void ApplyTheme()
    {
        var p = ThemePalette.Current;
        BackColor = p.PageBackground;
        _root.BackColor = p.PageBackground;
        _statsStrip.BackColor = p.PageBackground;
        _bottomGrid.BackColor = p.PageBackground;

        _heroInner.BackColor = p.Surface;
        _avatarPanel.BackColor = p.Surface;
        _heroBadgesPanel.BackColor = p.Surface;
        _swatchPanel.BackColor = p.Surface;
        foreach (Control c in _heroInner.Controls)
        {
            if (c is FlowLayoutPanel f) f.BackColor = p.Surface;
        }

        _heroNameLabel.Appearance.ForeColor = p.TextPrimary;
        _heroMetaLabel.Appearance.ForeColor = p.TextSecondary;

        DesignSystem.StyleSecondaryButton(_uploadPhotoBtn);
        _uploadPhotoBtn.ImageOptions.SvgImage = SvgIcons.Get("camera", p.TextPrimary);
        DesignSystem.StyleDangerButton(_removePhotoBtn);

        _coursesStat.SetAccent(p.Primary);
        _attendanceStat.SetAccent(p.Primary);
        _assignmentsStat.SetAccent(p.SafeFore);
        _examsStat.SetAccent(p.CriticalFore);

        _infoBody.BackColor = p.Surface;
        _securityBody.BackColor = p.Surface;
        foreach (Control c in _infoBody.Controls)
        {
            if (c is Panel or TableLayoutPanel) c.BackColor = p.Surface;
        }
        foreach (Control c in _securityBody.Controls)
        {
            if (c is Panel or TableLayoutPanel) c.BackColor = p.Surface;
        }

        _infoTitle.Appearance.ForeColor = p.TextPrimary;
        _securityTitle.Appearance.ForeColor = p.TextPrimary;

        foreach (var lbl in new[] { _fullNameCaption, _deptCaption, _gradeCaption, _emailCaption, _currentPwdCaption, _newPwdCaption, _confirmPwdCaption, _pwdHintLabel })
        {
            lbl.Appearance.ForeColor = p.TextSecondary;
        }

        foreach (var edit in new[] { _fullNameEdit, _deptEdit, _gradeEdit, _emailEdit, _currentPwdEdit, _newPwdEdit, _confirmPwdEdit })
        {
            DesignSystem.StyleInput(edit);
        }
        _emailEdit.Properties.Appearance.BackColor = p.SurfaceSubtle;
        _emailEdit.Properties.Appearance.ForeColor = p.TextSecondary;

        DesignSystem.StylePrimaryButton(_saveInfoBtn);
        DesignSystem.StylePrimaryButton(_changePwdBtn);

        _avatarPanel.Invalidate();
        _heroBadgesPanel.Invalidate();
        _swatchPanel.Invalidate();
        _strengthBarPanel.Invalidate();
    }

    public async Task RefreshDataAsync()
    {
        if (!_session.IsAuthenticated)
        {
            return;
        }

        int userId = _session.CurrentUserId!.Value;
        var prefs = UserProfilePrefsStore.Load(userId);
        _selectedColorHex = prefs.AvatarColorHex;
        _deptEdit.Text = prefs.Department;
        _gradeEdit.Text = prefs.Grade;
        _removePhotoBtn.Visible = prefs.HasPhoto;

        if (_authService is not null)
        {
            var profile = await _authService.GetProfileAsync(userId);
            _fullNameEdit.Text = profile.FullName;
            _emailEdit.Text = profile.Email;
            _memberSinceText = profile.CreatedAt != default
                ? profile.CreatedAt.ToLocalTime().ToString("MMMM yyyy", new CultureInfo("tr-TR"))
                : "Aralık 2026";
            UpdateHeroHeader(profile.FullName, profile.Email, prefs.Department, prefs.Grade);
        }

        if (_courseService is not null && _assignmentService is not null && _examService is not null)
        {
            var courses = await _courseService.GetAllForUserAsync(userId);
            var assignments = await _assignmentService.GetAllForUserAsync(userId);
            var exams = await _examService.GetAllForUserAsync(userId);

            int totalAttended = courses.Sum(c => c.Stats.AttendedCount);
            int totalAbsent = courses.Sum(c => c.Stats.AbsentCount);
            double overallRate = totalAttended + totalAbsent > 0
                ? (double)totalAttended / (totalAttended + totalAbsent) * 100.0
                : 100.0;

            int completed = assignments.Count(a => a.IsCompleted);
            int upcomingExams = exams.Count(e => e.ExamDate >= DateTime.Now.Date);

            _coursesStat.SetValue(courses.Count.ToString());
            _attendanceStat.SetValue($"%{Math.Round(overallRate)}");
            _assignmentsStat.SetValue($"{completed} / {assignments.Count}");
            _examsStat.SetValue(upcomingExams.ToString());
        }

        _infoStatusLabel.Visible = false;
        _securityStatusLabel.Visible = false;
        _avatarPanel.Invalidate();
        _heroBadgesPanel.Invalidate();
        _swatchPanel.Invalidate();
    }

    private void UpdateHeroHeader(string fullName, string email, string dept, string grade)
    {
        _heroNameLabel.Text = fullName;
        var parts = new List<string>();
        if (!string.IsNullOrWhiteSpace(email)) parts.Add(email);
        if (!string.IsNullOrWhiteSpace(dept)) parts.Add(dept);
        if (!string.IsNullOrWhiteSpace(grade)) parts.Add(grade);
        _heroMetaLabel.Text = string.Join(" · ", parts);
    }

    private void UploadPhoto()
    {
        if (!_session.IsAuthenticated) return;

        using var dlg = new OpenFileDialog
        {
            Title = "Profil Fotoğrafı Seç",
            Filter = "Görsel Dosyaları|*.png;*.jpg;*.jpeg;*.bmp;*.webp"
        };
        if (dlg.ShowDialog(FindForm()) != DialogResult.OK)
        {
            return;
        }

        try
        {
            UserProfilePrefsStore.SavePhoto(_session.CurrentUserId!.Value, dlg.FileName);
            _removePhotoBtn.Visible = true;
            _avatarPanel.Invalidate();
            ShowInfoStatus("Profil fotoğrafı güncellendi.", isError: false);
            ProfileUpdated?.Invoke(this, EventArgs.Empty);
        }
        catch (Exception ex)
        {
            ShowInfoStatus($"Fotoğraf yüklenemedi: {ex.Message}", isError: true);
        }
    }

    private void RemovePhoto()
    {
        if (!_session.IsAuthenticated) return;
        UserProfilePrefsStore.RemovePhoto(_session.CurrentUserId!.Value);
        _removePhotoBtn.Visible = false;
        _avatarPanel.Invalidate();
        ShowInfoStatus("Profil fotoğrafı kaldırıldı.", isError: false);
        ProfileUpdated?.Invoke(this, EventArgs.Empty);
    }

    private async Task SaveProfileInfoAsync()
    {
        if (!_session.IsAuthenticated || _authService is null) return;

        try
        {
            int userId = _session.CurrentUserId!.Value;
            string fullName = _fullNameEdit.Text.Trim();
            string dept = _deptEdit.Text.Trim();
            string grade = _gradeEdit.Text.Trim();

            var updated = await _authService.UpdateFullNameAsync(userId, fullName);
            _session.SetUser(updated.Id, updated.Email, updated.FullName);

            var currentPrefs = UserProfilePrefsStore.Load(userId);
            UserProfilePrefsStore.Save(userId, currentPrefs with
            {
                Department = dept,
                Grade = grade,
                AvatarColorHex = _selectedColorHex
            });

            UpdateHeroHeader(updated.FullName, updated.Email, dept, grade);
            _avatarPanel.Invalidate();
            ShowInfoStatus("Profil bilgileri kaydedildi.", isError: false);
            ProfileUpdated?.Invoke(this, EventArgs.Empty);
        }
        catch (DomainException ex)
        {
            ShowInfoStatus(ex.Message, isError: true);
        }
    }

    private async Task ChangePasswordAsync()
    {
        if (!_session.IsAuthenticated || _authService is null) return;

        string current = _currentPwdEdit.Text;
        string next = _newPwdEdit.Text;
        string confirm = _confirmPwdEdit.Text;

        if (!string.Equals(next, confirm, StringComparison.Ordinal))
        {
            ShowSecurityStatus("Yeni şifreler eşleşmiyor.", isError: true);
            return;
        }

        try
        {
            await _authService.ChangePasswordAsync(_session.CurrentUserId!.Value, current, next);
            _currentPwdEdit.Text = string.Empty;
            _newPwdEdit.Text = string.Empty;
            _confirmPwdEdit.Text = string.Empty;
            _strengthBarPanel.Invalidate();
            ShowSecurityStatus("Şifreniz başarıyla güncellendi.", isError: false);
        }
        catch (DomainException ex)
        {
            ShowSecurityStatus(ex.Message, isError: true);
        }
    }

    private void PaintHeroBadges(object? sender, PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var p = ThemePalette.Current;

        var pillRect = new RectangleF(0, 1, 86, 20);
        using (var path = ModernCardPanel.CreateRoundedPath(pillRect, 10f))
        using (var fill = new SolidBrush(p.SafeBack))
        {
            g.FillPath(fill, path);
        }
        using (var dot = new SolidBrush(p.SafeFore))
        {
            g.FillEllipse(dot, 9, 8, 6, 6);
        }
        TextRenderer.DrawText(
            g,
            "Çevrimiçi",
            ThemeTypography.Caption,
            new Rectangle(18, 1, 64, 20),
            p.SafeFore,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter);

        TextRenderer.DrawText(
            g,
            $"Üyelik: {_memberSinceText}",
            ThemeTypography.Caption,
            new Rectangle(96, 1, 220, 20),
            p.TextSecondary,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
    }

    private void PaintColorSwatches(object? sender, PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var p = ThemePalette.Current;

        int x = 4;
        for (int i = 0; i < UserProfilePrefsStore.AvatarPalette.Length; i++)
        {
            string hex = UserProfilePrefsStore.AvatarPalette[i];
            Color col = ColorTranslator.FromHtml(hex);
            var rect = new RectangleF(x, 7, 20, 20);

            using (var b = new SolidBrush(col))
            {
                g.FillEllipse(b, rect);
            }

            if (string.Equals(hex, _selectedColorHex, StringComparison.OrdinalIgnoreCase))
            {
                using var ring = new Pen(p.TextPrimary, 2f);
                g.DrawEllipse(ring, x - 2.5f, 4.5f, 25, 25);
            }

            x += 28;
        }
    }

    private void SwatchPanel_MouseClick(object? sender, MouseEventArgs e)
    {
        if (!_session.IsAuthenticated) return;

        int index = (e.X - 2) / 28;
        if (index < 0 || index >= UserProfilePrefsStore.AvatarPalette.Length)
        {
            return;
        }

        _selectedColorHex = UserProfilePrefsStore.AvatarPalette[index];
        int userId = _session.CurrentUserId!.Value;
        var prefs = UserProfilePrefsStore.Load(userId);
        UserProfilePrefsStore.Save(userId, prefs with { AvatarColorHex = _selectedColorHex });

        _swatchPanel.Invalidate();
        _avatarPanel.Invalidate();
        ProfileUpdated?.Invoke(this, EventArgs.Empty);
    }

    private void PaintStrengthBar(object? sender, PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var p = ThemePalette.Current;
        string pwd = _newPwdEdit.Text ?? string.Empty;

        int score = 0;
        if (pwd.Length >= 8) score++;
        if (pwd.Any(char.IsDigit) && pwd.Any(char.IsLetter)) score++;
        if (pwd.Length >= 10 && pwd.Any(char.IsUpper) && pwd.Any(char.IsLower)) score++;
        if (pwd.Length > 0 && score == 0) score = 1;

        Color activeColor = score switch
        {
            1 => p.CriticalFore,
            2 => p.WarningFore,
            3 => p.SafeFore,
            _ => p.Border
        };

        int segCount = 3;
        int gap = 6;
        int segW = Math.Max(20, (_strengthBarPanel.Width - gap * (segCount - 1)) / segCount);
        for (int i = 0; i < segCount; i++)
        {
            var r = new RectangleF(i * (segW + gap), 6, segW, 5);
            using var path = ModernCardPanel.CreateRoundedPath(r, 2.5f);
            using var brush = new SolidBrush(i < score ? activeColor : p.Border);
            g.FillPath(brush, path);
        }
    }

    private void ShowInfoStatus(string text, bool isError)
    {
        _infoStatusLabel.Text = text;
        _infoStatusLabel.Appearance.ForeColor = isError ? ThemePalette.CriticalFore : ThemePalette.SafeFore;
        _infoStatusLabel.Visible = true;
    }

    private void ShowSecurityStatus(string text, bool isError)
    {
        _securityStatusLabel.Text = text;
        _securityStatusLabel.Appearance.ForeColor = isError ? ThemePalette.CriticalFore : ThemePalette.SafeFore;
        _securityStatusLabel.Visible = true;
    }

    private string GetInitials()
    {
        string name = !string.IsNullOrWhiteSpace(_fullNameEdit.Text)
            ? _fullNameEdit.Text
            : _session.CurrentUserFullName ?? "H";
        var parts = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length >= 2
            ? $"{char.ToUpperInvariant(parts[0][0])}{char.ToUpperInvariant(parts[^1][0])}"
            : char.ToUpperInvariant(parts[0][0]).ToString();
    }

    private static LabelControl CreateSectionTitle(string text)
    {
        var l = new LabelControl { Text = text, Dock = DockStyle.Top, AutoSizeMode = LabelAutoSizeMode.None, Height = 30 };
        l.Appearance.Font = ThemeTypography.SectionTitle;
        l.Appearance.Options.UseFont = true;
        l.Appearance.Options.UseForeColor = true;
        return l;
    }

    private static LabelControl CreateFieldLabel(string text)
    {
        var l = new LabelControl { Text = text, Dock = DockStyle.Top, AutoSizeMode = LabelAutoSizeMode.None, Height = 24, Padding = new Padding(0, 6, 0, 2) };
        l.Appearance.Font = ThemeTypography.Caption;
        l.Appearance.Options.UseFont = true;
        l.Appearance.Options.UseForeColor = true;
        return l;
    }

    private static LabelControl CreateInlineLabel(string text)
    {
        var l = new LabelControl { Text = text, Dock = DockStyle.Fill, AutoSizeMode = LabelAutoSizeMode.None };
        l.Appearance.Font = ThemeTypography.Caption;
        l.Appearance.Options.UseFont = true;
        l.Appearance.Options.UseForeColor = true;
        return l;
    }

    private static LabelControl CreateStatusLabel()
    {
        var l = new LabelControl { Dock = DockStyle.Top, AutoSizeMode = LabelAutoSizeMode.Vertical, Visible = false, Padding = new Padding(0, 8, 0, 0) };
        l.Appearance.Font = ThemeTypography.Caption;
        l.Appearance.Options.UseFont = true;
        l.Appearance.Options.UseForeColor = true;
        return l;
    }

    private sealed class ProfileStatCard : Panel
    {
        private readonly string _title;
        private readonly string _iconKey;
        private string _value = "-";
        private Color _accentColor = ThemePalette.Primary;

        public ProfileStatCard(string title, string iconKey)
        {
            _title = title;
            _iconKey = iconKey;
            DoubleBuffered = true;
            ResizeRedraw = true;
            Padding = new Padding(14, 10, 14, 10);
        }

        public void SetValue(string value)
        {
            _value = value;
            Invalidate();
        }

        public void SetAccent(Color accent)
        {
            _accentColor = accent;
            BackColor = ThemePalette.PageBackground;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            var p = ThemePalette.Current;

            using (var bg = new SolidBrush(p.PageBackground))
            {
                g.FillRectangle(bg, 0, 0, Width, Height);
            }

            g.SmoothingMode = SmoothingMode.AntiAlias;
            var rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using (var path = ModernCardPanel.CreateRoundedPath(rect, ThemeSpacing.CardCornerRadius))
            using (var fill = new SolidBrush(p.Surface))
            using (var border = new Pen(p.Border, 1f))
            {
                g.FillPath(fill, path);
                g.DrawPath(border, path);
            }

            int textW = Math.Max(40, Width - 52);
            var measureFlags = TextFormatFlags.Left | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine;
            Size titleSize = TextRenderer.MeasureText(g, _title, ThemeTypography.Caption, new Size(textW, 40), measureFlags);
            Size valueSize = TextRenderer.MeasureText(g, _value, ThemeTypography.KpiValue, new Size(textW, 80), measureFlags);

            int titleH = titleSize.Height + 2;
            int valueH = valueSize.Height + 6;
            int gap = 2;
            int topY = Math.Max(8, (Height - (titleH + gap + valueH)) / 2);

            TextRenderer.DrawText(
                g,
                _title,
                ThemeTypography.Caption,
                new Rectangle(14, topY, textW, titleH),
                p.TextSecondary,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);

            TextRenderer.DrawText(
                g,
                _value,
                ThemeTypography.KpiValue,
                new Rectangle(14, topY + titleH + gap, textW, valueH),
                _accentColor,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);

            var svg = SvgIcons.Get(_iconKey, _accentColor);
            using var bmp = DevExpress.Utils.Svg.SvgBitmap.Create(svg).Render(new Size(18, 18), null);
            g.DrawImage(bmp, Width - 34, (Height - 18) / 2, 18, 18);
        }
    }
}
