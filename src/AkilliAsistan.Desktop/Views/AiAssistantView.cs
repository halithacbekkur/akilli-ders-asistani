using System.ComponentModel;
using System.Drawing.Drawing2D;
using System.IO;
using AkilliAsistan.Core.Enums;
using AkilliAsistan.Core.Exceptions;
using AkilliAsistan.Core.Interfaces;
using AkilliAsistan.Core.Models;
using AkilliAsistan.Desktop.Controls;
using AkilliAsistan.Desktop.Infrastructure;
using AkilliAsistan.Desktop.Theme;
using AkilliAsistan.Services.DTOs;
using AkilliAsistan.Services.Implementations;
using AkilliAsistan.Services.Interfaces;
using DevExpress.Utils;
using DevExpress.Utils.Svg;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;

namespace AkilliAsistan.Desktop.Views;

/// <summary>
/// Stitch tasarımına uygun çift modlu AI Asistan ekranı:
/// 1) Canlı Neon akademik bağlamına bağlı sohbet danışmanı (Gemini 3.8 Flash + yerel analiz)
/// 2) Görsel (PNG/JPG) veya metinden ders programı ayrıştırma + düzenlenebilir önizleme + toplu Neon kaydı.
/// </summary>
public sealed class AiAssistantView : XtraUserControl
{
    private readonly IUserSession _session;
    private readonly IAcademicAdvisorService? _advisorService;
    private readonly IAiScheduleParser? _scheduleParser;

    private readonly Panel _topBar;
    private readonly Panel _contextBadgePanel;
    private readonly Panel _tabContainer;
    private readonly SimpleButton _advisorTabBtn;
    private readonly SimpleButton _importerTabBtn;
    private readonly SimpleButton _newChatBtn;

    private readonly Panel _advisorViewPanel;
    private readonly Panel _chatScrollPanel;
    private readonly FlowLayoutPanel _chatStack;
    private readonly Panel _chatInputDock;
    private readonly Panel _composerBox;
    private readonly SimpleButton _attachBtn;
    private readonly TextBox _promptEdit;
    private readonly SimpleButton _sendBtn;

    private readonly LabelControl _ctxTitleLabel;
    private readonly LabelControl _ctxRateValue;
    private readonly LabelControl _ctxRiskValue;
    private readonly LabelControl _ctxDeadlineValue;
    private readonly LabelControl _ctxNextLessonValue;
    private readonly LabelControl _ctxEngineValue;
    private readonly Panel _statusDotPanel;
    private readonly LabelControl _quickActionTitle;
    private readonly SimpleButton _goImportBtn;
    private readonly SimpleButton _analyzeRiskBtn;
    private readonly LabelControl _recentTitleLabel;
    private readonly SimpleButton _clearHistoryBtn;
    private readonly Panel _recentListHost;
    private readonly LabelControl _recentEmptyLabel;
    private readonly List<SavedChatThread> _recentThreads = new();
    private Guid _activeThreadId = Guid.NewGuid();
    private int? _loadedHistoryUserId;
    private bool _composerFocused;
    private string? _lastUserPrompt;

    private readonly Panel _importerViewPanel;
    private readonly SimpleButton _pickImageBtn;
    private readonly SimpleButton _clearImageBtn;
    private readonly LabelControl _selectedImageLabel;
    private readonly MemoEdit _scheduleMemo;
    private readonly SimpleButton _parseBtn;
    private readonly LabelControl _importStatusLabel;
    private readonly GridControl _previewGrid;
    private readonly GridView _previewView;
    private readonly SimpleButton _removeRowBtn;
    private readonly SimpleButton _saveScheduleBtn;

    private readonly List<AiChatTurn> _history = new();
    private readonly BindingList<PreviewRow> _previewRows = new();

    private byte[]? _selectedImageBytes;
    private string _selectedImageMime = "image/png";
    private bool _isImporterMode;
    private bool _isChatBusy;
    private bool _isImportBusy;

    public event EventHandler? ScheduleImported;

    public AiAssistantView(
        IUserSession session,
        IAcademicAdvisorService? advisorService = null,
        IAiScheduleParser? scheduleParser = null)
    {
        _session = session;
        _advisorService = advisorService;
        _scheduleParser = scheduleParser;

        Dock = DockStyle.Fill;
        Padding = new Padding(ThemeSpacing.OuterMargin, 8, ThemeSpacing.OuterMargin, ThemeSpacing.OuterMargin);

        // Üst sekme ve eylem çubuğu (Stitch düzeni)
        _topBar = new Panel
        {
            Dock = DockStyle.Top,
            Height = 46,
            Padding = new Padding(0, 0, 0, ThemeSpacing.ItemGap)
        };

        _contextBadgePanel = new Panel
        {
            Dock = DockStyle.Left,
            Width = 128,
            Height = 28,
            Margin = Padding.Empty
        };
        _contextBadgePanel.Paint += (_, e) =>
        {
            var g = e.Graphics;
            var p = ThemePalette.Current;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(p.PageBackground);
            var rect = new RectangleF(0, 3, 122, 26);
            using var path = ModernCardPanel.CreateRoundedPath(rect, 13f);
            using var fill = new SolidBrush(p.PrimarySoft);
            using var border = new Pen(p.CalloutBorder, 1f);
            g.FillPath(fill, path);
            g.DrawPath(border, path);

            var svg = SvgIcons.Get("ai-import", p.Primary);
            using (var bmp = SvgBitmap.Create(svg).Render(new Size(13, 13), null))
            {
                g.DrawImage(bmp, 10, 9, 13, 13);
            }

            TextRenderer.DrawText(
                g,
                "Bağlam Aktif",
                ThemeTypography.Caption,
                new Rectangle(26, 3, 92, 26),
                p.Primary,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
        };

        var rightBar = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Padding = Padding.Empty
        };

        _tabContainer = new Panel
        {
            Width = 314,
            Height = 34,
            Padding = new Padding(3),
            Margin = new Padding(0, 0, 8, 0)
        };
        _tabContainer.Paint += (_, e) =>
        {
            var g = e.Graphics;
            var p = ThemePalette.Current;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var rect = new RectangleF(0.5f, 0.5f, _tabContainer.Width - 1f, _tabContainer.Height - 1f);
            using var path = ModernCardPanel.CreateRoundedPath(rect, 7f);
            using var fill = new SolidBrush(p.SurfaceSubtle);
            using var border = new Pen(p.Border, 1f);
            g.FillPath(fill, path);
            g.DrawPath(border, path);
        };

        _advisorTabBtn = new SimpleButton { Text = "Akademik Danışman", Dock = DockStyle.Left, Width = 152, AllowFocus = false };
        _advisorTabBtn.Click += (_, _) => SetViewMode(importerMode: false);

        _importerTabBtn = new SimpleButton { Text = "Ders Programı Aktar", Dock = DockStyle.Fill, AllowFocus = false };
        _importerTabBtn.Click += (_, _) => SetViewMode(importerMode: true);

        _tabContainer.Controls.Add(_importerTabBtn);
        _tabContainer.Controls.Add(_advisorTabBtn);

        _newChatBtn = new SimpleButton { Text = "Yeni Sohbet", Width = 126, Height = 34, Margin = Padding.Empty, AllowFocus = false };
        _newChatBtn.ImageOptions.SvgImageSize = new Size(15, 15);
        _newChatBtn.ImageOptions.ImageToTextAlignment = ImageAlignToText.LeftCenter;
        _newChatBtn.ImageOptions.ImageToTextIndent = 6;
        _newChatBtn.Click += (_, _) => ResetChat();

        rightBar.Controls.Add(_tabContainer);
        rightBar.Controls.Add(_newChatBtn);

        _topBar.Controls.Add(rightBar);
        _topBar.Controls.Add(_contextBadgePanel);

        // 1) AKADEMİK DANIŞMAN GÖRÜNÜMÜ (2 sütun: %67 Sohbet + %33 Bağlam)
        _advisorViewPanel = new Panel { Dock = DockStyle.Fill };
        var advisorGrid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        advisorGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 67f));
        advisorGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33f));
        advisorGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

        // Sol Sohbet Kartı
        var chatCard = new ModernCardPanel
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 0, ThemeSpacing.ItemGap, 0),
            Padding = new Padding(1)
        };

        _chatScrollPanel = new Panel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            Padding = new Padding(16)
        };
        _chatScrollPanel.SizeChanged += (_, _) => ResizeChatBubbles();

        _chatStack = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            Padding = Padding.Empty,
            Margin = Padding.Empty
        };
        _chatScrollPanel.Controls.Add(_chatStack);

        _chatInputDock = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 72,
            Padding = new Padding(16, 12, 16, 14)
        };
        _chatInputDock.Paint += (_, e) =>
        {
            using var pen = new Pen(ThemePalette.Border, 1f);
            e.Graphics.DrawLine(pen, 0, 0, _chatInputDock.Width, 0);
        };

        _composerBox = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(6, 5, 6, 5)
        };
        _composerBox.Paint += (_, e) =>
        {
            var g = e.Graphics;
            var p = ThemePalette.Current;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var rect = new RectangleF(0.5f, 0.5f, _composerBox.Width - 1f, _composerBox.Height - 1f);
            using var path = ModernCardPanel.CreateRoundedPath(rect, 8f);
            using var fill = new SolidBrush(p.Surface);
            using var border = new Pen(_composerFocused ? p.Primary : p.Border, _composerFocused ? 1.4f : 1f);
            g.FillPath(fill, path);
            g.DrawPath(border, path);
        };

        _attachBtn = new SimpleButton
        {
            Text = string.Empty,
            Dock = DockStyle.Left,
            Width = 34,
            ToolTip = "Ders programı görseli ekle",
            AllowFocus = false
        };
        _attachBtn.ImageOptions.SvgImageSize = new Size(17, 17);
        _attachBtn.ImageOptions.Location = ImageLocation.MiddleCenter;
        _attachBtn.Click += (_, _) =>
        {
            SetViewMode(importerMode: true);
            PickScheduleImage();
        };

        var attachGap = new Panel { Dock = DockStyle.Left, Width = 6 };

        _sendBtn = new SimpleButton
        {
            Text = "Gönder",
            Dock = DockStyle.Right,
            Width = 100,
            AllowFocus = false
        };
        _sendBtn.ImageOptions.SvgImageSize = new Size(15, 15);
        _sendBtn.ImageOptions.ImageToTextAlignment = ImageAlignToText.LeftCenter;
        _sendBtn.ImageOptions.ImageToTextIndent = 6;
        _sendBtn.Click += async (_, _) => await SendPromptAsync();

        var inputSpacer = new Panel { Dock = DockStyle.Right, Width = 8 };

        var editHost = new Panel { Dock = DockStyle.Fill, Padding = Padding.Empty };
        _promptEdit = new TextBox
        {
            BorderStyle = BorderStyle.None,
            PlaceholderText = "Ders programın, devamsızlığın veya sınavların hakkında soru sor...",
            Font = ThemeTypography.Body
        };
        _promptEdit.Enter += (_, _) => { _composerFocused = true; _composerBox.Invalidate(); };
        _promptEdit.Leave += (_, _) => { _composerFocused = false; _composerBox.Invalidate(); };
        _promptEdit.KeyDown += async (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                await SendPromptAsync();
            }
        };
        void LayoutPromptInput()
        {
            _promptEdit.Width = Math.Max(80, editHost.ClientSize.Width - 6);
            _promptEdit.Location = new Point(4, Math.Max(0, (editHost.ClientSize.Height - _promptEdit.Height) / 2));
        }
        editHost.Resize += (_, _) => LayoutPromptInput();
        editHost.Click += (_, _) => _promptEdit.Focus();
        editHost.Controls.Add(_promptEdit);
        LayoutPromptInput();

        _composerBox.Controls.Add(editHost);
        _composerBox.Controls.Add(attachGap);
        _composerBox.Controls.Add(_attachBtn);
        _composerBox.Controls.Add(inputSpacer);
        _composerBox.Controls.Add(_sendBtn);

        _chatInputDock.Controls.Add(_composerBox);

        chatCard.Controls.Add(_chatScrollPanel);
        chatCard.Controls.Add(_chatInputDock);

        // Sağ Bağlam Sütunu (3 kart: Bağlam + Hızlı İşlemler + Son Sohbetler)
        var rightCol = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        rightCol.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        rightCol.RowStyles.Add(new RowStyle(SizeType.Absolute, 236f));
        rightCol.RowStyles.Add(new RowStyle(SizeType.Absolute, 148f));
        rightCol.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

        var contextCard = new ModernCardPanel
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 0, 0, ThemeSpacing.ItemGap)
        };
        var ctxBody = new Panel { Dock = DockStyle.Fill };

        _ctxTitleLabel = CreateHeaderLabel("Bağlı Akademik Bağlam");
        var ctxDivider = new Panel { Dock = DockStyle.Top, Height = 1, Margin = Padding.Empty };
        ctxDivider.Paint += (_, e) =>
        {
            using var pen = new Pen(ThemePalette.Border, 1f);
            e.Graphics.DrawLine(pen, 0, 0, ctxDivider.Width, 0);
        };
        var ctxDividerGap = new Panel { Dock = DockStyle.Top, Height = 6 };

        (_ctxEngineValue, _statusDotPanel) = CreateStatusContextRow(ctxBody, "Asistan Durumu", "Çevrimiçi");
        _ctxNextLessonValue = CreateContextRow(ctxBody, "Sıradaki Ders", "-");
        _ctxDeadlineValue = CreateContextRow(ctxBody, "En Yakın Teslim", "-");
        _ctxRiskValue = CreateContextRow(ctxBody, "Riskli Ders", "0 ders");
        _ctxRateValue = CreateContextRow(ctxBody, "Genel Devam Oranı", "%100");
        ctxBody.Controls.Add(ctxDividerGap);
        ctxBody.Controls.Add(ctxDivider);
        ctxBody.Controls.Add(_ctxTitleLabel);
        contextCard.Controls.Add(ctxBody);

        var quickCard = new ModernCardPanel
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 0, 0, ThemeSpacing.ItemGap)
        };
        var quickBody = new Panel { Dock = DockStyle.Fill };
        _quickActionTitle = CreateHeaderLabel("Hızlı İşlemler");

        _goImportBtn = new SimpleButton
        {
            Text = "Görsel / Metinden Program Aktar",
            Dock = DockStyle.Top,
            Height = 36,
            Padding = new Padding(10, 0, 10, 0),
            AllowFocus = false
        };
        _goImportBtn.Appearance.TextOptions.HAlignment = HorzAlignment.Near;
        _goImportBtn.Appearance.Options.UseTextOptions = true;
        _goImportBtn.ImageOptions.SvgImageSize = new Size(16, 16);
        _goImportBtn.ImageOptions.ImageToTextAlignment = ImageAlignToText.LeftCenter;
        _goImportBtn.ImageOptions.ImageToTextIndent = 8;
        _goImportBtn.Click += (_, _) => SetViewMode(importerMode: true);

        var quickGap = new Panel { Dock = DockStyle.Top, Height = 8 };

        _analyzeRiskBtn = new SimpleButton
        {
            Text = "Riskli Derslerimi Analiz Et",
            Dock = DockStyle.Top,
            Height = 36,
            Padding = new Padding(10, 0, 10, 0),
            AllowFocus = false
        };
        _analyzeRiskBtn.Appearance.TextOptions.HAlignment = HorzAlignment.Near;
        _analyzeRiskBtn.Appearance.Options.UseTextOptions = true;
        _analyzeRiskBtn.ImageOptions.SvgImageSize = new Size(16, 16);
        _analyzeRiskBtn.ImageOptions.ImageToTextAlignment = ImageAlignToText.LeftCenter;
        _analyzeRiskBtn.ImageOptions.ImageToTextIndent = 8;
        _analyzeRiskBtn.Click += async (_, _) => await SendPromptAsync("En riskli derslerim hangileri ve ne yapmalıyım?");

        quickBody.Controls.Add(_analyzeRiskBtn);
        quickBody.Controls.Add(quickGap);
        quickBody.Controls.Add(_goImportBtn);
        quickBody.Controls.Add(_quickActionTitle);
        quickCard.Controls.Add(quickBody);

        var recentCard = new ModernCardPanel { Dock = DockStyle.Fill, Margin = Padding.Empty };
        var recentBody = new Panel { Dock = DockStyle.Fill };

        var recentHeader = new Panel
        {
            Dock = DockStyle.Top,
            Height = 28,
            Padding = new Padding(0, 0, 0, 4)
        };
        _recentTitleLabel = new LabelControl
        {
            Text = "Son Sohbetler",
            Dock = DockStyle.Left,
            AutoSizeMode = LabelAutoSizeMode.Horizontal
        };
        _recentTitleLabel.Appearance.Font = ThemeTypography.SectionTitle;
        _recentTitleLabel.Appearance.Options.UseFont = true;
        _recentTitleLabel.Appearance.Options.UseForeColor = true;

        _clearHistoryBtn = new SimpleButton
        {
            Text = "Temizle",
            Dock = DockStyle.Right,
            Width = 62,
            Height = 22,
            Visible = false,
            AllowFocus = false
        };
        _clearHistoryBtn.Click += (_, _) => ClearAllThreads();

        recentHeader.Controls.Add(_clearHistoryBtn);
        recentHeader.Controls.Add(_recentTitleLabel);

        _recentListHost = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
        _recentEmptyLabel = new LabelControl
        {
            Text = "Henüz kayıtlı sohbet yok.\nBir soru sorduğunda sohbetlerin otomatik olarak burada saklanır.",
            Dock = DockStyle.Top,
            AutoSizeMode = LabelAutoSizeMode.Vertical,
            Padding = new Padding(0, 8, 0, 0)
        };
        _recentEmptyLabel.Appearance.Font = ThemeTypography.Caption;
        _recentEmptyLabel.Appearance.Options.UseFont = true;
        _recentEmptyLabel.Appearance.Options.UseForeColor = true;

        recentBody.Controls.Add(_recentListHost);
        recentBody.Controls.Add(recentHeader);
        recentCard.Controls.Add(recentBody);

        rightCol.Controls.Add(contextCard, 0, 0);
        rightCol.Controls.Add(quickCard, 0, 1);
        rightCol.Controls.Add(recentCard, 0, 2);

        RebuildRecentChatsList();

        advisorGrid.Controls.Add(chatCard, 0, 0);
        advisorGrid.Controls.Add(rightCol, 1, 0);
        _advisorViewPanel.Controls.Add(advisorGrid);

        // 2) DERS PROGRAMI AKTAR GÖRÜNÜMÜ
        _importerViewPanel = new Panel { Dock = DockStyle.Fill, Visible = false };
        var importerGrid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        importerGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        importerGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 210f));
        importerGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

        // Üst Kaynak Kartı (Görsel seç veya metin yapıştır)
        var sourceCard = new ModernCardPanel
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 0, 0, ThemeSpacing.ItemGap)
        };
        var sourceTopRow = new Panel { Dock = DockStyle.Top, Height = 40, Padding = new Padding(0, 0, 0, 8) };

        _pickImageBtn = new SimpleButton { Text = "Görsel Seç (PNG/JPG)", Dock = DockStyle.Left, Width = 176, AllowFocus = false };
        _pickImageBtn.ImageOptions.SvgImageSize = new Size(14, 14);
        _pickImageBtn.ImageOptions.ImageToTextAlignment = ImageAlignToText.LeftCenter;
        _pickImageBtn.ImageOptions.ImageToTextIndent = 6;
        _pickImageBtn.Click += (_, _) => PickScheduleImage();

        _clearImageBtn = new SimpleButton { Text = "Görseli Temizle", Dock = DockStyle.Left, Width = 122, Visible = false, AllowFocus = false };
        _clearImageBtn.Click += (_, _) => ClearSelectedImage();

        _selectedImageLabel = new LabelControl
        {
            Text = "İstersen ders programı görseli yükle veya aşağıya metin yapıştır.",
            Dock = DockStyle.Fill,
            AutoSizeMode = LabelAutoSizeMode.None,
            Padding = new Padding(12, 0, 0, 0)
        };
        _selectedImageLabel.Appearance.Font = ThemeTypography.Caption;
        _selectedImageLabel.Appearance.TextOptions.VAlignment = VertAlignment.Center;
        _selectedImageLabel.Appearance.Options.UseFont = true;
        _selectedImageLabel.Appearance.Options.UseForeColor = true;

        _parseBtn = new SimpleButton { Text = "Yapay Zekâ ile Ayrıştır", Dock = DockStyle.Right, Width = 186, AllowFocus = false };
        _parseBtn.ImageOptions.SvgImageSize = new Size(15, 15);
        _parseBtn.ImageOptions.ImageToTextAlignment = ImageAlignToText.LeftCenter;
        _parseBtn.ImageOptions.ImageToTextIndent = 6;
        _parseBtn.Click += async (_, _) => await ParseScheduleInputAsync();

        sourceTopRow.Controls.Add(_selectedImageLabel);
        sourceTopRow.Controls.Add(_parseBtn);
        sourceTopRow.Controls.Add(_clearImageBtn);
        sourceTopRow.Controls.Add(_pickImageBtn);

        _scheduleMemo = new MemoEdit { Dock = DockStyle.Fill };
        _scheduleMemo.Properties.NullValuePrompt =
            "Örnek metin yapıştırın (her satıra bir ders):\r\n" +
            "Pazartesi 09:00-11:00 Nesne Tabanlı Programlama A-306\r\n" +
            "Salı 10:00-12:00 Veritabanı Yönetim Sistemleri Lab-1";
        _scheduleMemo.Properties.NullValuePromptShowForEmptyValue = true;

        _importStatusLabel = new LabelControl
        {
            Dock = DockStyle.Bottom,
            AutoSizeMode = LabelAutoSizeMode.None,
            Height = 22,
            Padding = new Padding(0, 4, 0, 0),
            Visible = false
        };
        _importStatusLabel.Appearance.Font = ThemeTypography.Caption;
        _importStatusLabel.Appearance.Options.UseFont = true;
        _importStatusLabel.Appearance.Options.UseForeColor = true;

        sourceCard.Controls.Add(_scheduleMemo);
        sourceCard.Controls.Add(_importStatusLabel);
        sourceCard.Controls.Add(sourceTopRow);

        // Alt Önizleme & Kaydet Kartı
        var previewCard = new ModernCardPanel { Dock = DockStyle.Fill, Margin = Padding.Empty };
        var previewHeader = new Panel { Dock = DockStyle.Top, Height = 40, Padding = new Padding(0, 0, 0, 8) };

        var previewTitle = CreateHeaderLabel("Ayrıştırılan Program Önizlemesi (Kaydetmeden Önce Düzenleyebilirsin)");
        previewTitle.Dock = DockStyle.Left;
        previewTitle.AutoSizeMode = LabelAutoSizeMode.Horizontal;

        var previewBtns = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            Width = 340,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            Padding = Padding.Empty
        };

        _saveScheduleBtn = new SimpleButton { Text = "Programı Kaydet", Width = 152, AllowFocus = false };
        _saveScheduleBtn.Click += async (_, _) => await SaveImportedScheduleAsync();

        _removeRowBtn = new SimpleButton { Text = "Seçili Satırı Sil", Width = 128, Margin = new Padding(0, 0, 8, 0), AllowFocus = false };
        _removeRowBtn.Click += (_, _) => RemoveSelectedPreviewRow();

        previewBtns.Controls.Add(_saveScheduleBtn);
        previewBtns.Controls.Add(_removeRowBtn);

        previewHeader.Controls.Add(previewBtns);
        previewHeader.Controls.Add(previewTitle);

        _previewGrid = new GridControl { Dock = DockStyle.Fill, DataSource = _previewRows };
        _previewView = new GridView(_previewGrid);
        _previewGrid.MainView = _previewView;
        _previewGrid.ViewCollection.Add(_previewView);
        ConfigurePreviewGrid();

        previewCard.Controls.Add(_previewGrid);
        previewCard.Controls.Add(previewHeader);

        importerGrid.Controls.Add(sourceCard, 0, 0);
        importerGrid.Controls.Add(previewCard, 0, 1);
        _importerViewPanel.Controls.Add(importerGrid);

        Controls.Add(_advisorViewPanel);
        Controls.Add(_importerViewPanel);
        Controls.Add(_topBar);

        AddWelcomeBubble();
        SetViewMode(importerMode: false);
        ApplyTheme();
        ThemePalette.ThemeChanged += OnThemeChanged;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            ThemePalette.ThemeChanged -= OnThemeChanged;
        }
        base.Dispose(disposing);
    }

    private void OnThemeChanged(object? sender, EventArgs e) => ApplyTheme();

    private void ApplyTheme()
    {
        var p = ThemePalette.Current;
        BackColor = p.PageBackground;
        _topBar.BackColor = p.PageBackground;
        foreach (Control c in _topBar.Controls)
        {
            if (c is FlowLayoutPanel flp) flp.BackColor = p.PageBackground;
        }

        _advisorViewPanel.BackColor = p.PageBackground;
        _advisorViewPanel.Controls[0].BackColor = p.PageBackground;
        _advisorViewPanel.Controls[0].Controls[1].BackColor = p.PageBackground;

        _importerViewPanel.BackColor = p.PageBackground;
        _importerViewPanel.Controls[0].BackColor = p.PageBackground;

        _chatScrollPanel.BackColor = p.Surface;
        _chatStack.BackColor = p.Surface;
        _chatInputDock.BackColor = p.SurfaceSubtle;
        _composerBox.BackColor = p.Surface;
        _composerBox.Invalidate();
        _promptEdit.Parent!.BackColor = p.Surface;
        _contextBadgePanel.Invalidate();
        _tabContainer.Invalidate();

        _ctxTitleLabel.Parent!.BackColor = p.Surface;
        _ctxTitleLabel.Appearance.ForeColor = p.TextPrimary;
        _quickActionTitle.Parent!.BackColor = p.Surface;
        _quickActionTitle.Appearance.ForeColor = p.TextPrimary;
        _recentTitleLabel.Parent!.BackColor = p.Surface;
        _recentTitleLabel.Appearance.ForeColor = p.TextPrimary;
        _clearHistoryBtn.ButtonStyle = BorderStyles.UltraFlat;
        _clearHistoryBtn.ShowFocusRectangle = DefaultBoolean.False;
        _clearHistoryBtn.Appearance.BackColor = p.Surface;
        _clearHistoryBtn.Appearance.BorderColor = p.Surface;
        _clearHistoryBtn.Appearance.ForeColor = p.TextSecondary;
        _clearHistoryBtn.Appearance.Font = ThemeTypography.Caption;
        _clearHistoryBtn.Appearance.Options.UseBackColor = true;
        _clearHistoryBtn.Appearance.Options.UseBorderColor = true;
        _clearHistoryBtn.Appearance.Options.UseForeColor = true;
        _clearHistoryBtn.Appearance.Options.UseFont = true;
        _clearHistoryBtn.AppearanceHovered.ForeColor = p.CriticalFore;
        _clearHistoryBtn.AppearanceHovered.Options.UseForeColor = true;
        _recentEmptyLabel.Appearance.ForeColor = p.TextMuted;
        _recentListHost.BackColor = p.Surface;
        _statusDotPanel.Invalidate();

        _selectedImageLabel.Parent!.BackColor = p.Surface;
        _selectedImageLabel.Appearance.ForeColor = _selectedImageBytes is null ? p.TextSecondary : p.Primary;
        _importStatusLabel.Appearance.ForeColor = p.TextSecondary;
        _saveScheduleBtn.Parent!.BackColor = p.Surface;
        _saveScheduleBtn.Parent!.Parent!.BackColor = p.Surface;
        foreach (Control c in _saveScheduleBtn.Parent!.Parent!.Controls)
        {
            if (c is LabelControl lc) lc.Appearance.ForeColor = p.TextPrimary;
        }

        _promptEdit.BackColor = p.Surface;
        _promptEdit.ForeColor = p.TextPrimary;
        _promptEdit.Font = ThemeTypography.Body;

        DesignSystem.StyleInput(_scheduleMemo);
        _scheduleMemo.Height = 112;

        StyleModeTabs();
        DesignSystem.StyleSecondaryButton(_newChatBtn);
        _newChatBtn.ImageOptions.SvgImage = SvgIcons.Get("comment-plus", p.TextPrimary);

        _attachBtn.ButtonStyle = BorderStyles.UltraFlat;
        _attachBtn.ShowFocusRectangle = DefaultBoolean.False;
        _attachBtn.Appearance.BackColor = p.Surface;
        _attachBtn.Appearance.BorderColor = p.Surface;
        _attachBtn.Appearance.Options.UseBackColor = true;
        _attachBtn.Appearance.Options.UseBorderColor = true;
        _attachBtn.AppearanceHovered.BackColor = p.SurfaceSubtle;
        _attachBtn.AppearanceHovered.Options.UseBackColor = true;
        _attachBtn.ImageOptions.SvgImage = SvgIcons.Get("attach", p.TextSecondary);

        DesignSystem.StylePrimaryButton(_sendBtn);
        _sendBtn.ImageOptions.SvgImage = SvgIcons.Get("send", p.PrimaryTextOnAccent);

        StyleQuickActionButton(_goImportBtn, "scan", p.Primary, p);
        StyleQuickActionButton(_analyzeRiskBtn, "chart", p.WarningFore, p);

        StyleRecentChatButtons();

        DesignSystem.StyleSecondaryButton(_pickImageBtn);
        _pickImageBtn.ImageOptions.SvgImage = SvgIcons.Get("upload", p.TextPrimary);
        DesignSystem.StyleSecondaryButton(_clearImageBtn);
        DesignSystem.StylePrimaryButton(_parseBtn);
        _parseBtn.ImageOptions.SvgImage = SvgIcons.Get("ai-import", p.PrimaryTextOnAccent);

        DesignSystem.StyleSecondaryButton(_removeRowBtn);
        DesignSystem.StylePrimaryButton(_saveScheduleBtn);

        DesignSystem.StyleGrid(_previewGrid, _previewView, highlightFocusedRow: true);
        _previewView.OptionsBehavior.Editable = true;

        RefreshBubbleThemes();
    }

    private void StyleModeTabs()
    {
        var p = ThemePalette.Current;
        StyleTabButton(_advisorTabBtn, active: !_isImporterMode, p);
        StyleTabButton(_importerTabBtn, active: _isImporterMode, p);
    }

    private static void StyleQuickActionButton(SimpleButton btn, string iconKey, Color iconColor, ThemePaletteColors p)
    {
        btn.ButtonStyle = BorderStyles.UltraFlat;
        btn.ShowFocusRectangle = DefaultBoolean.False;
        btn.Appearance.BackColor = p.SurfaceSubtle;
        btn.Appearance.BorderColor = p.Border;
        btn.Appearance.ForeColor = p.TextPrimary;
        btn.Appearance.Font = ThemeTypography.BodyStrong;
        btn.Appearance.Options.UseBackColor = true;
        btn.Appearance.Options.UseBorderColor = true;
        btn.Appearance.Options.UseForeColor = true;
        btn.Appearance.Options.UseFont = true;
        btn.AppearanceHovered.BackColor = p.SurfaceHover;
        btn.AppearanceHovered.ForeColor = p.TextPrimary;
        btn.AppearanceHovered.Options.UseBackColor = true;
        btn.AppearanceHovered.Options.UseForeColor = true;
        btn.ImageOptions.SvgImage = SvgIcons.Get(iconKey, iconColor);
    }

    private static void StyleTabButton(SimpleButton btn, bool active, ThemePaletteColors p)
    {
        bool isDark = ThemePalette.CurrentMode == AppThemeMode.Dark;
        Color activeBg = isDark ? p.PrimarySoft : p.Surface;
        btn.ButtonStyle = BorderStyles.UltraFlat;
        btn.ShowFocusRectangle = DefaultBoolean.False;
        btn.Appearance.BackColor = active ? activeBg : p.SurfaceSubtle;
        btn.Appearance.BorderColor = active ? (isDark ? p.CalloutBorder : p.Border) : p.SurfaceSubtle;
        btn.Appearance.ForeColor = active ? p.Primary : p.TextSecondary;
        btn.Appearance.Font = ThemeTypography.Caption;
        btn.Appearance.Options.UseBackColor = true;
        btn.Appearance.Options.UseBorderColor = true;
        btn.Appearance.Options.UseForeColor = true;
        btn.Appearance.Options.UseFont = true;
        btn.AppearanceHovered.BackColor = active ? activeBg : p.SurfaceHover;
        btn.AppearanceHovered.ForeColor = active ? p.Primary : p.TextPrimary;
        btn.AppearanceHovered.Options.UseBackColor = true;
        btn.AppearanceHovered.Options.UseForeColor = true;
    }

    private void SetViewMode(bool importerMode)
    {
        _isImporterMode = importerMode;
        _advisorViewPanel.Visible = !importerMode;
        _importerViewPanel.Visible = importerMode;
        _newChatBtn.Visible = !importerMode;
        StyleModeTabs();
    }

    public async Task RefreshDataAsync()
    {
        if (!_session.IsAuthenticated || _advisorService is null)
        {
            return;
        }

        int currentUserId = _session.CurrentUserId!.Value;
        if (_loadedHistoryUserId != currentUserId)
        {
            bool switchingUser = _loadedHistoryUserId.HasValue;
            _loadedHistoryUserId = currentUserId;
            _recentThreads.Clear();
            _recentThreads.AddRange(ChatHistoryStore.Load(currentUserId));

            if (switchingUser)
            {
                _activeThreadId = Guid.NewGuid();
                _history.Clear();
                _lastUserPrompt = null;
                _chatStack.Controls.Clear();
                AddWelcomeBubble();
            }

            RebuildRecentChatsList();
        }

        try
        {
            var ctx = await _advisorService.GetContextAsync(currentUserId, DateTime.Now);
            _ctxRateValue.Text = $"%{ctx.AttendanceRatePercent:0.#}";
            _ctxRateValue.Appearance.ForeColor = ThemePalette.Primary;

            _ctxRiskValue.Text = $"{ctx.RiskyCourseCount} ders";
            _ctxRiskValue.Appearance.ForeColor = ctx.RiskyCourseCount > 0 ? ThemePalette.CriticalFore : ThemePalette.SafeFore;

            _ctxDeadlineValue.Text = ctx.NearestDeadlineText;
            _ctxNextLessonValue.Text = ctx.NextLessonText;
            _ctxEngineValue.Text = "Çevrimiçi";
            _ctxEngineValue.Appearance.ForeColor = ThemePalette.SafeFore;
        }
        catch
        {
            // Bağlantı geçici olarak yoksa sessizce geç
        }
    }

    private void ResetChat()
    {
        if (_isChatBusy)
        {
            return;
        }

        PersistCurrentThread();
        _activeThreadId = Guid.NewGuid();
        _history.Clear();
        _lastUserPrompt = null;
        _chatStack.Controls.Clear();
        AddWelcomeBubble();
        RebuildRecentChatsList();
    }

    private void PersistCurrentThread()
    {
        if (_history.Count == 0)
        {
            return;
        }

        string title = ChatHistoryStore.BuildTitleFromHistory(_history);
        var updated = new SavedChatThread(_activeThreadId, title, DateTime.Now, _history.ToList());

        _recentThreads.RemoveAll(t => t.Id == _activeThreadId);
        _recentThreads.Insert(0, updated);
        if (_recentThreads.Count > 15)
        {
            _recentThreads.RemoveRange(15, _recentThreads.Count - 15);
        }

        if (_session.IsAuthenticated && _session.CurrentUserId.HasValue)
        {
            ChatHistoryStore.Save(_session.CurrentUserId.Value, _recentThreads);
        }
    }

    private void RebuildRecentChatsList()
    {
        _recentListHost.SuspendLayout();
        _recentListHost.Controls.Clear();

        _clearHistoryBtn.Visible = _recentThreads.Count > 0;

        if (_recentThreads.Count == 0)
        {
            _recentListHost.Controls.Add(_recentEmptyLabel);
            _recentListHost.ResumeLayout();
            return;
        }

        for (int i = _recentThreads.Count - 1; i >= 0; i--)
        {
            var thread = _recentThreads[i];
            var row = new RecentThreadRow(
                thread,
                isActive: thread.Id == _activeThreadId,
                onSelect: () => RestoreThread(thread),
                onDelete: () => DeleteThread(thread));

            if (i < _recentThreads.Count - 1)
            {
                _recentListHost.Controls.Add(new Panel { Dock = DockStyle.Top, Height = 4, BackColor = Color.Transparent });
            }

            _recentListHost.Controls.Add(row);
        }

        _recentListHost.ResumeLayout();
        StyleRecentChatButtons();
    }

    private void StyleRecentChatButtons()
    {
        foreach (Control c in _recentListHost.Controls)
        {
            if (c is RecentThreadRow row)
            {
                row.Invalidate();
            }
        }
    }

    private void RestoreThread(SavedChatThread thread)
    {
        if (_isChatBusy)
        {
            return;
        }

        if (_activeThreadId == thread.Id && _history.Count > 0)
        {
            return;
        }

        PersistCurrentThread();

        _activeThreadId = thread.Id;
        _history.Clear();
        _chatStack.Controls.Clear();
        string? prevUser = null;

        foreach (var turn in thread.Turns)
        {
            _history.Add(turn);
            bool isUser = string.Equals(turn.Role, "user", StringComparison.OrdinalIgnoreCase);
            if (isUser)
            {
                prevUser = turn.Content;
                AddChatCard(isUser: true, text: turn.Content, badge: null, promptForRegenerate: null);
            }
            else
            {
                AddChatCard(isUser: false, text: turn.Content, badge: "Kayıtlı sohbet", promptForRegenerate: prevUser);
            }
        }

        _lastUserPrompt = prevUser;
        RebuildRecentChatsList();

        if (_chatStack.Controls.Count > 0)
        {
            _chatScrollPanel.ScrollControlIntoView(_chatStack.Controls[^1]);
        }
    }

    private void DeleteThread(SavedChatThread thread)
    {
        if (_isChatBusy)
        {
            return;
        }

        _recentThreads.RemoveAll(t => t.Id == thread.Id);
        if (_session.IsAuthenticated && _session.CurrentUserId.HasValue)
        {
            ChatHistoryStore.Save(_session.CurrentUserId.Value, _recentThreads);
        }

        if (_activeThreadId == thread.Id)
        {
            _activeThreadId = Guid.NewGuid();
            _history.Clear();
            _lastUserPrompt = null;
            _chatStack.Controls.Clear();
            AddWelcomeBubble();
        }

        RebuildRecentChatsList();
    }

    private void ClearAllThreads()
    {
        if (_isChatBusy || _recentThreads.Count == 0)
        {
            return;
        }

        var confirm = XtraMessageBox.Show(
            FindForm(),
            "Tüm kayıtlı sohbet geçmişini silmek istediğinize emin misiniz?",
            "Sohbet Geçmişini Temizle",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning);

        if (confirm != DialogResult.Yes)
        {
            return;
        }

        _recentThreads.Clear();
        if (_session.IsAuthenticated && _session.CurrentUserId.HasValue)
        {
            ChatHistoryStore.Save(_session.CurrentUserId.Value, _recentThreads);
        }

        _activeThreadId = Guid.NewGuid();
        _history.Clear();
        _lastUserPrompt = null;
        _chatStack.Controls.Clear();
        AddWelcomeBubble();
        RebuildRecentChatsList();
    }

    private void AddWelcomeBubble()
    {
        AddChatCard(
            isUser: false,
            text: "Merhaba! Bana istediğin her konuda soru sorabilir, derslerin veya programın hakkında destek alabilir ya da 'Ders Programı Aktar' sekmesinden görsel/metinle programını otomatik yükleyebilirsin.",
            badge: "Canlı bağlam aktif",
            promptForRegenerate: null);
    }

    private async Task SendPromptAsync(string? overridePrompt = null)
    {
        if (_isChatBusy || !_session.IsAuthenticated || _advisorService is null)
        {
            return;
        }

        string question = (overridePrompt ?? _promptEdit.Text)?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(question))
        {
            return;
        }

        if (overridePrompt is null)
        {
            _promptEdit.Text = string.Empty;
        }

        _isChatBusy = true;
        _sendBtn.Enabled = false;
        _sendBtn.Width = 142;
        _sendBtn.Text = "Yanıtlanıyor...";

        _lastUserPrompt = question;
        AddChatCard(isUser: true, text: question, badge: null, promptForRegenerate: null);
        var historySnapshot = _history.ToList();

        try
        {
            var response = await _advisorService.AskAsync(
                _session.CurrentUserId!.Value,
                question,
                historySnapshot,
                DateTime.Now);

            _history.Add(new AiChatTurn("user", question));
            _history.Add(new AiChatTurn("model", response.Reply));
            PersistCurrentThread();
            RebuildRecentChatsList();

            string badge = response.DataMutated ? "Veritabanı güncellendi" : "Canlı bağlam aktif";
            AddChatCard(isUser: false, text: response.Reply, badge: badge, promptForRegenerate: question);

            if (response.DataMutated)
            {
                ScheduleImported?.Invoke(this, EventArgs.Empty);
            }
            else
            {
                await RefreshDataAsync();
            }
        }
        catch (DomainException ex)
        {
            AddChatCard(isUser: false, text: ex.Message, badge: "Uyarı", promptForRegenerate: null);
        }
        catch
        {
            AddChatCard(isUser: false, text: "Asistana şu anda ulaşılamıyor. İnternet bağlantınızı kontrol edip tekrar deneyin.", badge: "Hata", promptForRegenerate: null);
        }
        finally
        {
            _isChatBusy = false;
            if (!IsDisposed)
            {
                _sendBtn.Text = "Gönder";
                _sendBtn.Width = 100;
                _sendBtn.Enabled = true;
            }
        }
    }

    private void AddChatCard(bool isUser, string text, string? badge, string? promptForRegenerate)
    {
        var bubble = new ChatMessageCard(
            isUser,
            text,
            badge,
            onRegenerate: !isUser && !string.IsNullOrWhiteSpace(promptForRegenerate)
                ? async () => await SendPromptAsync(promptForRegenerate)
                : null);
        _chatStack.Controls.Add(bubble);
        ResizeChatBubbles();
        _chatScrollPanel.ScrollControlIntoView(bubble);
    }

    private void ResizeChatBubbles()
    {
        int availW = Math.Max(260, _chatScrollPanel.ClientSize.Width - 36);
        _chatStack.Width = availW;
        foreach (Control c in _chatStack.Controls)
        {
            if (c is ChatMessageCard card)
            {
                card.AdjustWidth(availW);
            }
        }
    }

    private void RefreshBubbleThemes()
    {
        foreach (Control c in _chatStack.Controls)
        {
            if (c is ChatMessageCard card)
            {
                card.ApplyTheme();
            }
        }
    }

    private void PickScheduleImage()
    {
        using var ofd = new OpenFileDialog
        {
            Title = "Ders Programı Görseli Seç",
            Filter = "Görsel Dosyaları (*.png;*.jpg;*.jpeg;*.webp)|*.png;*.jpg;*.jpeg;*.webp"
        };

        if (ofd.ShowDialog(FindForm()) != DialogResult.OK)
        {
            return;
        }

        _selectedImageBytes = File.ReadAllBytes(ofd.FileName);
        string ext = Path.GetExtension(ofd.FileName).ToLowerInvariant();
        _selectedImageMime = ext switch
        {
            ".jpg" or ".jpeg" => "image/jpeg",
            ".webp" => "image/webp",
            _ => "image/png"
        };

        _selectedImageLabel.Text = $"Seçilen görsel: {Path.GetFileName(ofd.FileName)}";
        _selectedImageLabel.Appearance.ForeColor = ThemePalette.Primary;
        _clearImageBtn.Visible = true;
    }

    private void ClearSelectedImage()
    {
        _selectedImageBytes = null;
        _selectedImageLabel.Text = "İstersen ders programı görseli yükle veya aşağıya metin yapıştır.";
        _selectedImageLabel.Appearance.ForeColor = ThemePalette.TextSecondary;
        _clearImageBtn.Visible = false;
    }

    private async Task ParseScheduleInputAsync()
    {
        if (_isImportBusy || _scheduleParser is null)
        {
            return;
        }

        _isImportBusy = true;
        _parseBtn.Enabled = false;
        _parseBtn.Text = "Ayrıştırılıyor...";
        ShowImportStatus("Ders programı ayrıştırılıyor...", isError: false);

        try
        {
            IReadOnlyList<ParsedScheduleItem> items;
            if (_selectedImageBytes is { Length: > 0 })
            {
                items = await _scheduleParser.ParseFromImageAsync(_selectedImageBytes, _selectedImageMime);
            }
            else
            {
                items = await _scheduleParser.ParseFromTextAsync(_scheduleMemo.Text ?? string.Empty);
            }

            _previewRows.Clear();
            foreach (var item in items)
            {
                _previewRows.Add(new PreviewRow
                {
                    CourseCode = item.CourseCode ?? string.Empty,
                    CourseName = item.CourseName,
                    DayName = DayToTurkish(item.DayOfWeek),
                    StartTimeText = item.StartTime.ToString("HH:mm"),
                    EndTimeText = item.EndTime.ToString("HH:mm"),
                    Classroom = item.Classroom ?? string.Empty,
                    Instructor = item.Instructor ?? string.Empty
                });
            }

            if (_previewRows.Count == 0)
            {
                ShowImportStatus("Geçerli ders oturumu bulunamadı. Lütfen girdiyi kontrol edin.", isError: true);
            }
            else
            {
                ShowImportStatus($"{_previewRows.Count} ders oturumu önizlemeye eklendi. Kontrol edip programınıza kaydedebilirsiniz.", isError: false);
            }
        }
        catch (DomainException ex)
        {
            ShowImportStatus(ex.Message, isError: true);
        }
        catch (Exception ex)
        {
            ShowImportStatus($"Ayrıştırma sırasında hata oluştu: {ex.Message}", isError: true);
        }
        finally
        {
            _isImportBusy = false;
            if (!IsDisposed)
            {
                _parseBtn.Text = "Yapay Zekâ ile Ayrıştır";
                _parseBtn.Enabled = true;
            }
        }
    }

    private void RemoveSelectedPreviewRow()
    {
        if (_previewView.GetFocusedRow() is PreviewRow row)
        {
            _previewRows.Remove(row);
        }
    }

    private async Task SaveImportedScheduleAsync()
    {
        if (!_session.IsAuthenticated || _advisorService is null || _previewRows.Count == 0)
        {
            XtraMessageBox.Show(FindForm(), "Önce ayrıştırılmış en az bir ders oturumu olmalıdır.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        _previewView.PostEditor();
        _previewView.UpdateCurrentRow();

        var parsedItems = new List<ParsedScheduleItem>();
        foreach (var r in _previewRows)
        {
            if (!TryParseDay(r.DayName, out var day) ||
                !TimeOnly.TryParseExact(r.StartTimeText.Trim(), new[] { "HH:mm", "H:mm" }, null, System.Globalization.DateTimeStyles.None, out var start) ||
                !TimeOnly.TryParseExact(r.EndTimeText.Trim(), new[] { "HH:mm", "H:mm" }, null, System.Globalization.DateTimeStyles.None, out var end))
            {
                ShowImportStatus($"Geçersiz gün/saat formatı: {r.CourseName} ({r.DayName} {r.StartTimeText}-{r.EndTimeText})", isError: true);
                return;
            }

            parsedItems.Add(new ParsedScheduleItem
            {
                CourseName = r.CourseName.Trim(),
                CourseCode = string.IsNullOrWhiteSpace(r.CourseCode) ? null : r.CourseCode.Trim(),
                Instructor = string.IsNullOrWhiteSpace(r.Instructor) ? null : r.Instructor.Trim(),
                DayOfWeek = day,
                StartTime = start,
                EndTime = end,
                Classroom = string.IsNullOrWhiteSpace(r.Classroom) ? null : r.Classroom.Trim()
            });
        }

        _saveScheduleBtn.Enabled = false;
        _saveScheduleBtn.Text = "Kaydediliyor...";

        try
        {
            var result = await _advisorService.ImportParsedScheduleAsync(_session.CurrentUserId!.Value, parsedItems);
            string summary = $"{result.CreatedCoursesCount} yeni ders ve {result.CreatedSlotsCount} haftalık oturum eklendi.";
            if (result.SkippedConflictsCount > 0)
            {
                summary += $"\n{result.SkippedConflictsCount} satır çakışma/geçersizlik nedeniyle atlandı:\n• " +
                           string.Join("\n• ", result.Warnings.Take(5));
            }

            XtraMessageBox.Show(FindForm(), summary, "Aktarım Tamamlandı", MessageBoxButtons.OK, MessageBoxIcon.Information);
            _previewRows.Clear();
            ClearSelectedImage();
            ShowImportStatus($"{result.CreatedSlotsCount} oturum veritabanına kaydedildi.", isError: false);
            await RefreshDataAsync();
            ScheduleImported?.Invoke(this, EventArgs.Empty);
        }
        catch (DomainException ex)
        {
            ShowImportStatus(ex.Message, isError: true);
        }
        finally
        {
            if (!IsDisposed)
            {
                _saveScheduleBtn.Text = "Programı Kaydet";
                _saveScheduleBtn.Enabled = true;
            }
        }
    }

    private void ShowImportStatus(string text, bool isError)
    {
        _importStatusLabel.Text = text;
        _importStatusLabel.Appearance.ForeColor = isError ? ThemePalette.CriticalFore : ThemePalette.SafeFore;
        _importStatusLabel.Visible = true;
    }

    private void ConfigurePreviewGrid()
    {
        _previewView.Columns.Clear();
        _previewView.Columns.AddVisible(nameof(PreviewRow.CourseCode), "Kod").Width = 85;
        _previewView.Columns.AddVisible(nameof(PreviewRow.CourseName), "Ders Adı").Width = 220;
        _previewView.Columns.AddVisible(nameof(PreviewRow.DayName), "Gün").Width = 100;
        _previewView.Columns.AddVisible(nameof(PreviewRow.StartTimeText), "Başlangıç").Width = 85;
        _previewView.Columns.AddVisible(nameof(PreviewRow.EndTimeText), "Bitiş").Width = 85;
        _previewView.Columns.AddVisible(nameof(PreviewRow.Classroom), "Sınıf").Width = 110;
        _previewView.Columns.AddVisible(nameof(PreviewRow.Instructor), "Öğretim Elemanı").Width = 150;
        _previewView.OptionsView.ColumnAutoWidth = true;
        _previewView.OptionsBehavior.Editable = true;
    }

    private static LabelControl CreateHeaderLabel(string text)
    {
        var label = new LabelControl
        {
            Text = text,
            Dock = DockStyle.Top,
            AutoSizeMode = LabelAutoSizeMode.None,
            Height = 28
        };
        label.Appearance.Font = ThemeTypography.SectionTitle;
        label.Appearance.Options.UseFont = true;
        label.Appearance.Options.UseForeColor = true;
        return label;
    }

    private static LabelControl CreateContextRow(Panel parent, string title, string initialValue)
    {
        var row = new Panel { Dock = DockStyle.Top, Height = 34, Padding = new Padding(0, 6, 0, 0) };
        var left = new LabelControl
        {
            Text = title,
            Dock = DockStyle.Left,
            AutoSizeMode = LabelAutoSizeMode.Horizontal
        };
        left.Appearance.Font = ThemeTypography.Body;
        left.Appearance.ForeColor = ThemePalette.TextSecondary;
        left.Appearance.Options.UseFont = true;
        left.Appearance.Options.UseForeColor = true;

        var right = new LabelControl
        {
            Text = initialValue,
            Dock = DockStyle.Right,
            AutoSizeMode = LabelAutoSizeMode.Horizontal
        };
        right.Appearance.Font = ThemeTypography.BodyStrong;
        right.Appearance.ForeColor = ThemePalette.TextPrimary;
        right.Appearance.Options.UseFont = true;
        right.Appearance.Options.UseForeColor = true;

        ThemePalette.ThemeChanged += (_, _) =>
        {
            if (!row.IsDisposed)
            {
                row.BackColor = ThemePalette.Surface;
                left.Appearance.ForeColor = ThemePalette.TextSecondary;
                if (title is "En Yakın Teslim" or "Sıradaki Ders")
                {
                    right.Appearance.ForeColor = ThemePalette.TextPrimary;
                }
            }
        };

        row.Controls.Add(right);
        row.Controls.Add(left);
        parent.Controls.Add(row);
        return right;
    }

    private static (LabelControl ValueLabel, Panel DotPanel) CreateStatusContextRow(Panel parent, string title, string initialValue)
    {
        var row = new Panel
        {
            Dock = DockStyle.Top,
            Height = 28,
            Padding = new Padding(0, 3, 0, 3)
        };

        var left = new LabelControl
        {
            Text = title,
            Dock = DockStyle.Left,
            AutoSizeMode = LabelAutoSizeMode.Horizontal
        };
        left.Appearance.Font = ThemeTypography.Body;
        left.Appearance.ForeColor = ThemePalette.TextSecondary;
        left.Appearance.Options.UseFont = true;
        left.Appearance.Options.UseForeColor = true;

        var rightWrap = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Padding = Padding.Empty,
            Margin = Padding.Empty
        };

        var dot = new Panel { Width = 12, Height = 18, Margin = new Padding(0, 0, 2, 0) };
        dot.Paint += (_, e) =>
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using var b = new SolidBrush(ThemePalette.SafeFore);
            e.Graphics.FillEllipse(b, 2, 6, 7, 7);
        };

        var right = new LabelControl
        {
            Text = initialValue,
            AutoSizeMode = LabelAutoSizeMode.Horizontal,
            Margin = new Padding(0, 1, 0, 0)
        };
        right.Appearance.Font = ThemeTypography.BodyStrong;
        right.Appearance.ForeColor = ThemePalette.SafeFore;
        right.Appearance.Options.UseFont = true;
        right.Appearance.Options.UseForeColor = true;

        rightWrap.Controls.Add(dot);
        rightWrap.Controls.Add(right);

        ThemePalette.ThemeChanged += (_, _) =>
        {
            if (!row.IsDisposed)
            {
                row.BackColor = ThemePalette.Surface;
                rightWrap.BackColor = ThemePalette.Surface;
                dot.BackColor = ThemePalette.Surface;
                left.Appearance.ForeColor = ThemePalette.TextSecondary;
                right.Appearance.ForeColor = ThemePalette.SafeFore;
                dot.Invalidate();
            }
        };

        row.Controls.Add(rightWrap);
        row.Controls.Add(left);
        parent.Controls.Add(row);
        return (right, dot);
    }

    private static string DayToTurkish(IsoDayOfWeek day) => day switch
    {
        IsoDayOfWeek.Monday => "Pazartesi",
        IsoDayOfWeek.Tuesday => "Salı",
        IsoDayOfWeek.Wednesday => "Çarşamba",
        IsoDayOfWeek.Thursday => "Perşembe",
        IsoDayOfWeek.Friday => "Cuma",
        IsoDayOfWeek.Saturday => "Cumartesi",
        IsoDayOfWeek.Sunday => "Pazar",
        _ => "Pazartesi"
    };

    private static bool TryParseDay(string input, out IsoDayOfWeek day)
    {
        string s = (input ?? string.Empty).Trim().ToLowerInvariant();
        day = s switch
        {
            "pazartesi" or "pzt" => IsoDayOfWeek.Monday,
            "salı" or "sali" or "sal" => IsoDayOfWeek.Tuesday,
            "çarşamba" or "carsamba" or "çar" => IsoDayOfWeek.Wednesday,
            "perşembe" or "persembe" or "per" => IsoDayOfWeek.Thursday,
            "cuma" or "cum" => IsoDayOfWeek.Friday,
            "cumartesi" or "cmt" => IsoDayOfWeek.Saturday,
            "pazar" or "paz" => IsoDayOfWeek.Sunday,
            _ => default
        };
        return day != default;
    }

    public sealed class PreviewRow
    {
        public string CourseCode { get; set; } = string.Empty;
        public string CourseName { get; set; } = string.Empty;
        public string DayName { get; set; } = "Pazartesi";
        public string StartTimeText { get; set; } = "09:00";
        public string EndTimeText { get; set; } = "11:00";
        public string Classroom { get; set; } = string.Empty;
        public string Instructor { get; set; } = string.Empty;
    }

    private sealed class ChatMessageCard : Panel
    {
        private enum LineKind { Paragraph, Heading, Subheading, Bullet, Divider, Spacer }
        private sealed record FormattedBlock(LineKind Kind, string Text, int Indent);

        private readonly bool _isUser;
        private readonly string _text;
        private readonly string? _badge;
        private readonly Func<Task>? _onRegenerate;
        private readonly Panel? _actionBar;
        private readonly SimpleButton? _copyBtn;
        private readonly SimpleButton? _regenBtn;
        private readonly List<FormattedBlock> _blocks;

        public ChatMessageCard(bool isUser, string text, string? badge, Func<Task>? onRegenerate)
        {
            _isUser = isUser;
            _text = text;
            _badge = badge;
            _onRegenerate = onRegenerate;
            _blocks = isUser ? new List<FormattedBlock>() : ParseMarkdownBlocks(text);
            DoubleBuffered = true;
            Margin = new Padding(0, 0, 0, 16);

            if (!isUser && onRegenerate is not null)
            {
                _actionBar = new Panel { Height = 28, BackColor = Color.Transparent };

                _copyBtn = new SimpleButton { Text = "Kopyala", Width = 92, Height = 26, Location = new Point(0, 0), AllowFocus = false };
                _copyBtn.ImageOptions.SvgImageSize = new Size(13, 13);
                _copyBtn.ImageOptions.ImageToTextAlignment = ImageAlignToText.LeftCenter;
                _copyBtn.ImageOptions.ImageToTextIndent = 6;
                _copyBtn.Click += (_, _) =>
                {
                    try
                    {
                        Clipboard.SetText(StripMarkdownToPlainText(_text));
                        _copyBtn.Text = "Kopyalandı";
                    }
                    catch
                    {
                        // Pano erişilemezse sessizce geç
                    }
                };

                _regenBtn = new SimpleButton { Text = "Yeniden Üret", Width = 118, Height = 26, Location = new Point(100, 0), AllowFocus = false };
                _regenBtn.ImageOptions.SvgImageSize = new Size(13, 13);
                _regenBtn.ImageOptions.ImageToTextAlignment = ImageAlignToText.LeftCenter;
                _regenBtn.ImageOptions.ImageToTextIndent = 6;
                _regenBtn.Click += async (_, _) =>
                {
                    if (_onRegenerate is not null)
                    {
                        await _onRegenerate();
                    }
                };

                _actionBar.Controls.Add(_copyBtn);
                _actionBar.Controls.Add(_regenBtn);
                Controls.Add(_actionBar);
            }

            ApplyTheme();
        }

        public void ApplyTheme()
        {
            var p = ThemePalette.Current;
            BackColor = p.Surface;
            if (_actionBar is not null)
            {
                _actionBar.BackColor = p.Surface;
            }
            if (_copyBtn is not null)
            {
                StyleMiniAction(_copyBtn, "copy", p);
            }
            if (_regenBtn is not null)
            {
                StyleMiniAction(_regenBtn, "refresh", p);
            }
            Invalidate();
        }

        private static void StyleMiniAction(SimpleButton btn, string iconKey, ThemePaletteColors p)
        {
            btn.ButtonStyle = BorderStyles.UltraFlat;
            btn.ShowFocusRectangle = DefaultBoolean.False;
            btn.Appearance.BackColor = p.SurfaceSubtle;
            btn.Appearance.BorderColor = p.Border;
            btn.Appearance.ForeColor = p.TextSecondary;
            btn.Appearance.Font = ThemeTypography.Caption;
            btn.Appearance.Options.UseBackColor = true;
            btn.Appearance.Options.UseBorderColor = true;
            btn.Appearance.Options.UseForeColor = true;
            btn.Appearance.Options.UseFont = true;
            btn.AppearanceHovered.BackColor = p.SurfaceHover;
            btn.AppearanceHovered.ForeColor = p.TextPrimary;
            btn.AppearanceHovered.Options.UseBackColor = true;
            btn.AppearanceHovered.Options.UseForeColor = true;
            btn.ImageOptions.SvgImage = SvgIcons.Get(iconKey, p.TextSecondary);
        }

        public void AdjustWidth(int containerWidth)
        {
            if (_isUser)
            {
                int maxUserW = Math.Min(560, (int)(containerWidth * 0.78));
                int textW = Math.Max(140, maxUserW - 32);
                var measured = TextRenderer.MeasureText(
                    _text,
                    ThemeTypography.Body,
                    new Size(textW, 4000),
                    TextFormatFlags.WordBreak);
                int h = Math.Max(44, measured.Height + 24);
                Size = new Size(containerWidth, h);
            }
            else
            {
                int headerH = 28;
                int contentW = Math.Max(180, containerWidth - 54);
                int bodyH = MeasureBlocksHeight(contentW);
                int actionsH = _actionBar is not null ? 38 : 6;
                int h = Math.Max(52, headerH + bodyH + 10 + actionsH);
                Size = new Size(containerWidth, h);
                if (_actionBar is not null)
                {
                    _actionBar.Location = new Point(44, headerH + bodyH + 10);
                    _actionBar.Width = Math.Max(220, containerWidth - 48);
                }
            }

            Invalidate();
        }

        private int MeasureBlocksHeight(int contentWidth)
        {
            int total = 0;
            foreach (var b in _blocks)
            {
                total += b.Kind switch
                {
                    LineKind.Spacer => 6,
                    LineKind.Divider => 14,
                    LineKind.Heading => MeasureLineHeight(b.Text, ThemeTypography.BodyStrong, contentWidth - b.Indent) + 8,
                    LineKind.Subheading => MeasureLineHeight(b.Text, ThemeTypography.BodyStrong, contentWidth - b.Indent) + 5,
                    _ => MeasureLineHeight(b.Text, ThemeTypography.Body, contentWidth - b.Indent) + 3
                };
            }
            return Math.Max(22, total);
        }

        private static int MeasureLineHeight(string text, Font font, int width)
        {
            var sz = TextRenderer.MeasureText(
                text,
                font,
                new Size(Math.Max(100, width), 4000),
                TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);
            return Math.Max(18, sz.Height);
        }

        private static List<FormattedBlock> ParseMarkdownBlocks(string raw)
        {
            var result = new List<FormattedBlock>();
            string[] lines = (raw ?? string.Empty).Replace("\r\n", "\n").Split('\n');
            bool prevEmpty = false;

            foreach (string rawLine in lines)
            {
                string trimmed = rawLine.Trim();
                if (string.IsNullOrEmpty(trimmed))
                {
                    if (!prevEmpty && result.Count > 0)
                    {
                        result.Add(new FormattedBlock(LineKind.Spacer, string.Empty, 0));
                        prevEmpty = true;
                    }
                    continue;
                }

                prevEmpty = false;

                if (trimmed is "---" or "***" or "___" || (trimmed.Length >= 3 && trimmed.All(c => c == '-' || c == '*')))
                {
                    result.Add(new FormattedBlock(LineKind.Divider, string.Empty, 0));
                    continue;
                }

                if (trimmed.StartsWith('#'))
                {
                    string heading = CleanInlineMarkdown(trimmed.TrimStart('#').Trim());
                    if (!string.IsNullOrEmpty(heading))
                    {
                        result.Add(new FormattedBlock(LineKind.Heading, heading, 0));
                    }
                    continue;
                }

                int leadingSpaces = rawLine.TakeWhile(c => c == ' ' || c == '\t').Count();
                if (trimmed.StartsWith("* ", StringComparison.Ordinal) || trimmed.StartsWith("- ", StringComparison.Ordinal))
                {
                    string itemText = CleanInlineMarkdown(trimmed[2..].Trim());
                    int indent = leadingSpaces >= 2 ? 18 : 8;
                    result.Add(new FormattedBlock(LineKind.Bullet, "•  " + itemText, indent));
                    continue;
                }

                if (trimmed.StartsWith("**", StringComparison.Ordinal) && trimmed.EndsWith("**", StringComparison.Ordinal) && trimmed.Length > 4 && !trimmed[2..^2].Contains("**", StringComparison.Ordinal))
                {
                    result.Add(new FormattedBlock(LineKind.Subheading, CleanInlineMarkdown(trimmed), 0));
                    continue;
                }

                result.Add(new FormattedBlock(LineKind.Paragraph, CleanInlineMarkdown(trimmed), 0));
            }

            while (result.Count > 0 && result[^1].Kind is LineKind.Spacer or LineKind.Divider)
            {
                result.RemoveAt(result.Count - 1);
            }

            return result;
        }

        private static string CleanInlineMarkdown(string input)
        {
            string s = input
                .Replace("**", string.Empty, StringComparison.Ordinal)
                .Replace("__", string.Empty, StringComparison.Ordinal)
                .Replace("`", string.Empty, StringComparison.Ordinal);

            // Tek yıldızla sarılı italik ifadeleri temizle (*metin* -> metin)
            while (true)
            {
                int first = s.IndexOf('*');
                if (first < 0) break;
                int second = s.IndexOf('*', first + 1);
                if (second <= first) break;
                s = s.Remove(second, 1).Remove(first, 1);
            }

            return s.Trim();
        }

        private static string StripMarkdownToPlainText(string raw)
        {
            var blocks = ParseMarkdownBlocks(raw);
            return string.Join(Environment.NewLine, blocks.Select(b => b.Kind switch
            {
                LineKind.Spacer => string.Empty,
                LineKind.Divider => "──────────",
                _ => b.Text
            }));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            var p = ThemePalette.Current;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(p.Surface);

            if (_isUser)
            {
                int maxUserW = Math.Min(560, (int)(Width * 0.78));
                var measured = TextRenderer.MeasureText(
                    _text,
                    ThemeTypography.Body,
                    new Size(Math.Max(140, maxUserW - 32), 4000),
                    TextFormatFlags.WordBreak);
                int boxW = Math.Clamp(measured.Width + 32, 120, maxUserW);
                var rect = new RectangleF(Width - boxW - 2, 1, boxW, Height - 2);
                using var path = ModernCardPanel.CreateRoundedPath(rect, 8f);
                using var fill = new SolidBrush(p.PrimarySoft);
                using var border = new Pen(p.CalloutBorder, 1f);
                g.FillPath(fill, path);
                g.DrawPath(border, path);

                Color userTextColor = ThemePalette.CurrentMode == AppThemeMode.Dark ? p.TextPrimary : Color.FromArgb(19, 78, 74);
                TextRenderer.DrawText(
                    g,
                    _text,
                    ThemeTypography.Body,
                    new Rectangle((int)rect.X + 16, 11, boxW - 32, Height - 22),
                    userTextColor,
                    TextFormatFlags.Left | TextFormatFlags.WordBreak);
            }
            else
            {
                var tileRect = new RectangleF(0, 2, 32, 32);
                using var tilePath = ModernCardPanel.CreateRoundedPath(tileRect, 7f);
                using var tileFill = new SolidBrush(p.PrimarySoft);
                using var tileBorder = new Pen(p.CalloutBorder, 1f);
                g.FillPath(tileFill, tilePath);
                g.DrawPath(tileBorder, tilePath);

                var svg = SvgIcons.Get("ai-import", p.Primary);
                using (var bmp = SvgBitmap.Create(svg).Render(new Size(17, 17), null))
                {
                    g.DrawImage(bmp, 8, 9, 17, 17);
                }

                // Header: Akıllı Asistan + subtle context pill
                int contentLeft = 44;
                string senderName = "Akıllı Asistan";
                var nameSize = TextRenderer.MeasureText(senderName, ThemeTypography.BodyStrong);
                TextRenderer.DrawText(
                    g,
                    senderName,
                    ThemeTypography.BodyStrong,
                    new Rectangle(contentLeft, 2, nameSize.Width + 4, 22),
                    p.Primary,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter);

                if (!string.IsNullOrEmpty(_badge))
                {
                    var chipSize = TextRenderer.MeasureText(_badge, ThemeTypography.Caption);
                    var chipRect = new RectangleF(contentLeft + nameSize.Width + 8, 3, chipSize.Width + 14, 20);
                    using var chipPath = ModernCardPanel.CreateRoundedPath(chipRect, 5f);
                    using var chipFill = new SolidBrush(p.SurfaceSubtle);
                    using var chipBorder = new Pen(p.Border, 1f);
                    g.FillPath(chipFill, chipPath);
                    g.DrawPath(chipBorder, chipPath);
                    TextRenderer.DrawText(
                        g,
                        _badge,
                        ThemeTypography.Caption,
                        new Rectangle((int)chipRect.X + 7, (int)chipRect.Y, (int)chipRect.Width - 14, 20),
                        p.TextSecondary,
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
                }

                int y = 28;
                int contentW = Math.Max(140, Width - contentLeft - 10);
                foreach (var b in _blocks)
                {
                    switch (b.Kind)
                    {
                        case LineKind.Spacer:
                            y += 6;
                            break;
                        case LineKind.Divider:
                            using (var divPen = new Pen(p.Border, 1f))
                            {
                                g.DrawLine(divPen, contentLeft, y + 6, contentLeft + contentW, y + 6);
                            }
                            y += 14;
                            break;
                        case LineKind.Heading:
                        {
                            int lh = MeasureLineHeight(b.Text, ThemeTypography.BodyStrong, contentW - b.Indent);
                            TextRenderer.DrawText(
                                g,
                                b.Text,
                                ThemeTypography.BodyStrong,
                                new Rectangle(contentLeft + b.Indent, y + 4, contentW - b.Indent, lh + 2),
                                p.Primary,
                                TextFormatFlags.Left | TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);
                            y += lh + 8;
                            break;
                        }
                        case LineKind.Subheading:
                        {
                            int lh = MeasureLineHeight(b.Text, ThemeTypography.BodyStrong, contentW - b.Indent);
                            TextRenderer.DrawText(
                                g,
                                b.Text,
                                ThemeTypography.BodyStrong,
                                new Rectangle(contentLeft + b.Indent, y + 2, contentW - b.Indent, lh + 2),
                                p.TextPrimary,
                                TextFormatFlags.Left | TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);
                            y += lh + 5;
                            break;
                        }
                        default:
                        {
                            int lh = MeasureLineHeight(b.Text, ThemeTypography.Body, contentW - b.Indent);
                            TextRenderer.DrawText(
                                g,
                                b.Text,
                                ThemeTypography.Body,
                                new Rectangle(contentLeft + b.Indent, y, contentW - b.Indent, lh + 2),
                                p.TextPrimary,
                                TextFormatFlags.Left | TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);
                            y += lh + 3;
                            break;
                        }
                    }
                }
            }
        }
    }

    private sealed class RecentThreadRow : Control
    {
        private readonly SavedChatThread _thread;
        private readonly bool _isActive;
        private readonly Action _onSelect;
        private readonly Action _onDelete;
        private bool _hovered;
        private bool _deleteHovered;
        private Rectangle _deleteRect;

        public RecentThreadRow(SavedChatThread thread, bool isActive, Action onSelect, Action onDelete)
        {
            _thread = thread;
            _isActive = isActive;
            _onSelect = onSelect;
            _onDelete = onDelete;

            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw,
                true);

            Dock = DockStyle.Top;
            Height = 46;
            Cursor = Cursors.Hand;
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            _hovered = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hovered = false;
            _deleteHovered = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            bool overDel = (_hovered || _isActive) && _deleteRect.Contains(e.Location);
            if (overDel != _deleteHovered)
            {
                _deleteHovered = overDel;
                Invalidate();
            }
            base.OnMouseMove(e);
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                if ((_hovered || _isActive) && _deleteRect.Contains(e.Location))
                {
                    _onDelete();
                    return;
                }

                _onSelect();
            }

            base.OnMouseClick(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            var p = ThemePalette.Current;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(p.Surface);

            Color fillColor = _isActive
                ? p.PrimarySoft
                : (_hovered ? p.SurfaceSubtle : p.Surface);
            Color borderColor = _isActive
                ? p.CalloutBorder
                : (_hovered ? p.Border : p.Surface);

            var rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using (var path = ModernCardPanel.CreateRoundedPath(rect, 7f))
            using (var fill = new SolidBrush(fillColor))
            using (var border = new Pen(borderColor, 1f))
            {
                g.FillPath(fill, path);
                g.DrawPath(border, path);
            }

            int padLeft = 10;
            bool showDelete = _hovered || _isActive;
            _deleteRect = new Rectangle(Width - 30, (Height - 24) / 2, 24, 24);
            int textRight = showDelete ? _deleteRect.X - 4 : Width - 10;
            int textWidth = Math.Max(40, textRight - padLeft);

            TextRenderer.DrawText(
                g,
                _thread.Title,
                _isActive ? ThemeTypography.BodyStrong : ThemeTypography.Body,
                new Rectangle(padLeft, 6, textWidth, 18),
                _isActive ? p.Primary : (_hovered ? p.TextPrimary : p.TextSecondary),
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);

            string timeText = FormatRelativeTime(_thread.UpdatedAt);
            string meta = $"{_thread.Turns.Count} mesaj · {timeText}";
            TextRenderer.DrawText(
                g,
                meta,
                ThemeTypography.Caption,
                new Rectangle(padLeft, 24, textWidth, 15),
                p.TextMuted,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);

            if (showDelete)
            {
                Color trashColor = _deleteHovered ? p.CriticalFore : p.TextMuted;
                var svg = SvgIcons.Get("trash", trashColor);
                using var bmp = SvgBitmap.Create(svg).Render(new Size(14, 14), null);
                g.DrawImage(bmp, _deleteRect.X + 5, _deleteRect.Y + 5, 14, 14);
            }
        }

        private static string FormatRelativeTime(DateTime updatedAt)
        {
            var today = DateTime.Today;
            if (updatedAt.Date == today)
            {
                return updatedAt.ToString("HH:mm");
            }

            if (updatedAt.Date == today.AddDays(-1))
            {
                return "Dün";
            }

            return updatedAt.ToString("dd MMM", new System.Globalization.CultureInfo("tr-TR"));
        }
    }
}
