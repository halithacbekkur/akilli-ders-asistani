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
    private readonly SimpleButton _advisorTabBtn;
    private readonly SimpleButton _importerTabBtn;
    private readonly SimpleButton _newChatBtn;
    private readonly SimpleButton _apiKeyBtn;

    private readonly Panel _advisorViewPanel;
    private readonly Panel _chatScrollPanel;
    private readonly FlowLayoutPanel _chatStack;
    private readonly Panel _chatInputDock;
    private readonly FlowLayoutPanel _quickPromptRow;
    private readonly SimpleButton[] _quickButtons = new SimpleButton[3];
    private readonly TextEdit _promptEdit;
    private readonly SimpleButton _sendBtn;

    private readonly LabelControl _ctxTitleLabel;
    private readonly LabelControl _ctxRateValue;
    private readonly LabelControl _ctxRiskValue;
    private readonly LabelControl _ctxDeadlineValue;
    private readonly LabelControl _ctxNextLessonValue;
    private readonly LabelControl _ctxEngineValue;
    private readonly LabelControl _quickActionTitle;
    private readonly SimpleButton _goImportBtn;
    private readonly SimpleButton _openKeyFromSideBtn;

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

        // Üst sekme ve eylem çubuğu
        _topBar = new Panel
        {
            Dock = DockStyle.Top,
            Height = 46,
            Padding = new Padding(0, 0, 0, ThemeSpacing.ItemGap)
        };

        var leftSwitch = new FlowLayoutPanel
        {
            Dock = DockStyle.Left,
            Width = 360,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Padding = Padding.Empty
        };

        _advisorTabBtn = new SimpleButton { Text = "Akademik Danışman", Width = 160, Margin = new Padding(0, 0, 6, 0), AllowFocus = false };
        _advisorTabBtn.Click += (_, _) => SetViewMode(importerMode: false);

        _importerTabBtn = new SimpleButton { Text = "Ders Programı Aktar", Width = 166, AllowFocus = false };
        _importerTabBtn.Click += (_, _) => SetViewMode(importerMode: true);

        leftSwitch.Controls.Add(_advisorTabBtn);
        leftSwitch.Controls.Add(_importerTabBtn);

        var rightActions = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            Width = 270,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            Padding = Padding.Empty
        };

        _apiKeyBtn = new SimpleButton { Text = "API Anahtarı", Width = 122, AllowFocus = false };
        _apiKeyBtn.Click += async (_, _) => await ConfigureApiKeyAsync();

        _newChatBtn = new SimpleButton { Text = "Yeni Sohbet", Width = 114, Margin = new Padding(0, 0, 8, 0), AllowFocus = false };
        _newChatBtn.Click += (_, _) => ResetChat();

        rightActions.Controls.Add(_apiKeyBtn);
        rightActions.Controls.Add(_newChatBtn);

        _topBar.Controls.Add(rightActions);
        _topBar.Controls.Add(leftSwitch);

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
            Height = 98,
            Padding = new Padding(14, 10, 14, 12)
        };
        _chatInputDock.Paint += (_, e) =>
        {
            using var pen = new Pen(ThemePalette.Border, 1f);
            e.Graphics.DrawLine(pen, 0, 0, _chatInputDock.Width, 0);
        };

        _quickPromptRow = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 34,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Padding = new Padding(0, 0, 0, 6)
        };

        string[] prompts =
        {
            "Bu hafta en riskli derslerim hangileri?",
            "Yaklaşan sınav ve ödev yoğunluğumu özetle",
            "Hafta sonu çalışma planı hazırla"
        };
        for (int i = 0; i < 3; i++)
        {
            string q = prompts[i];
            var btn = new SimpleButton
            {
                Text = q,
                Height = 26,
                Width = 228,
                Margin = new Padding(0, 0, 6, 0),
                AllowFocus = false
            };
            btn.Click += async (_, _) => await SendPromptAsync(q);
            _quickButtons[i] = btn;
            _quickPromptRow.Controls.Add(btn);
        }

        var promptInputRow = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(0, 4, 0, 0)
        };

        _sendBtn = new SimpleButton
        {
            Text = "Gönder",
            Dock = DockStyle.Right,
            Width = 104,
            AllowFocus = false
        };
        _sendBtn.ImageOptions.SvgImageSize = new Size(15, 15);
        _sendBtn.ImageOptions.ImageToTextAlignment = ImageAlignToText.LeftCenter;
        _sendBtn.ImageOptions.ImageToTextIndent = 6;
        _sendBtn.Click += async (_, _) => await SendPromptAsync();

        var inputSpacer = new Panel { Dock = DockStyle.Right, Width = 8 };

        _promptEdit = new TextEdit { Dock = DockStyle.Fill };
        _promptEdit.Properties.NullValuePrompt = "Ders programın, devamsızlığın veya sınavların hakkında soru sor...";
        _promptEdit.Properties.NullValuePromptShowForEmptyValue = true;
        _promptEdit.KeyDown += async (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                await SendPromptAsync();
            }
        };

        promptInputRow.Controls.Add(_promptEdit);
        promptInputRow.Controls.Add(inputSpacer);
        promptInputRow.Controls.Add(_sendBtn);

        _chatInputDock.Controls.Add(promptInputRow);
        _chatInputDock.Controls.Add(_quickPromptRow);

        chatCard.Controls.Add(_chatScrollPanel);
        chatCard.Controls.Add(_chatInputDock);

        // Sağ Bağlam Sütunu
        var rightCol = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        rightCol.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        rightCol.RowStyles.Add(new RowStyle(SizeType.Absolute, 224f));
        rightCol.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

        var contextCard = new ModernCardPanel
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 0, 0, ThemeSpacing.ItemGap)
        };
        var ctxBody = new Panel { Dock = DockStyle.Fill };

        _ctxTitleLabel = CreateHeaderLabel("Bağlı Akademik Bağlam");
        _ctxEngineValue = CreateContextRow(ctxBody, "AI Motoru", "Yerel Analiz");
        _ctxNextLessonValue = CreateContextRow(ctxBody, "Sıradaki Ders", "-");
        _ctxDeadlineValue = CreateContextRow(ctxBody, "En Yakın Teslim", "-");
        _ctxRiskValue = CreateContextRow(ctxBody, "Riskli Ders", "0 ders");
        _ctxRateValue = CreateContextRow(ctxBody, "Genel Devam Oranı", "%100");
        ctxBody.Controls.Add(_ctxTitleLabel);
        contextCard.Controls.Add(ctxBody);

        var quickCard = new ModernCardPanel { Dock = DockStyle.Fill, Margin = Padding.Empty };
        var quickBody = new Panel { Dock = DockStyle.Fill };
        _quickActionTitle = CreateHeaderLabel("Hızlı İşlemler");

        _goImportBtn = new SimpleButton
        {
            Text = "Görsel / Metinden Program Aktar",
            Dock = DockStyle.Top,
            Height = 36,
            AllowFocus = false
        };
        _goImportBtn.Click += (_, _) => SetViewMode(importerMode: true);

        var quickGap = new Panel { Dock = DockStyle.Top, Height = 10 };

        _openKeyFromSideBtn = new SimpleButton
        {
            Text = "Gemini API Anahtarı Ayarla",
            Dock = DockStyle.Top,
            Height = 36,
            AllowFocus = false
        };
        _openKeyFromSideBtn.Click += async (_, _) => await ConfigureApiKeyAsync();

        quickBody.Controls.Add(_openKeyFromSideBtn);
        quickBody.Controls.Add(quickGap);
        quickBody.Controls.Add(_goImportBtn);
        quickBody.Controls.Add(_quickActionTitle);
        quickCard.Controls.Add(quickBody);

        rightCol.Controls.Add(contextCard, 0, 0);
        rightCol.Controls.Add(quickCard, 0, 1);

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

        _saveScheduleBtn = new SimpleButton { Text = "Programı Neon'a Kaydet", Width = 186, AllowFocus = false };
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
        _quickPromptRow.BackColor = p.SurfaceSubtle;
        _promptEdit.Parent!.BackColor = p.SurfaceSubtle;

        _ctxTitleLabel.Parent!.BackColor = p.Surface;
        _ctxTitleLabel.Appearance.ForeColor = p.TextPrimary;
        _quickActionTitle.Parent!.BackColor = p.Surface;
        _quickActionTitle.Appearance.ForeColor = p.TextPrimary;

        _selectedImageLabel.Parent!.BackColor = p.Surface;
        _selectedImageLabel.Appearance.ForeColor = _selectedImageBytes is null ? p.TextSecondary : p.Primary;
        _importStatusLabel.Appearance.ForeColor = p.TextSecondary;
        _saveScheduleBtn.Parent!.BackColor = p.Surface;
        _saveScheduleBtn.Parent!.Parent!.BackColor = p.Surface;
        foreach (Control c in _saveScheduleBtn.Parent!.Parent!.Controls)
        {
            if (c is LabelControl lc) lc.Appearance.ForeColor = p.TextPrimary;
        }

        DesignSystem.StyleInput(_promptEdit);
        _promptEdit.Height = 36;
        DesignSystem.StyleInput(_scheduleMemo);
        _scheduleMemo.Height = 112;

        StyleModeTabs();
        DesignSystem.StyleSecondaryButton(_newChatBtn);
        DesignSystem.StyleSecondaryButton(_apiKeyBtn);
        DesignSystem.StylePrimaryButton(_sendBtn);
        _sendBtn.ImageOptions.SvgImage = SvgIcons.Get("send", p.PrimaryTextOnAccent);

        foreach (var qb in _quickButtons)
        {
            DesignSystem.StyleSecondaryButton(qb);
            qb.Height = 26;
        }

        DesignSystem.StyleSecondaryButton(_goImportBtn);
        DesignSystem.StyleSecondaryButton(_openKeyFromSideBtn);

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

    private static void StyleTabButton(SimpleButton btn, bool active, ThemePaletteColors p)
    {
        DesignSystem.StyleSecondaryButton(btn);
        btn.Appearance.BackColor = active ? p.PrimarySoft : p.Surface;
        btn.Appearance.ForeColor = active ? p.Primary : p.TextSecondary;
        btn.Appearance.Font = active ? ThemeTypography.BodyStrong : ThemeTypography.Body;
        btn.Appearance.Options.UseBackColor = true;
        btn.Appearance.Options.UseForeColor = true;
        btn.Appearance.Options.UseFont = true;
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

        try
        {
            var ctx = await _advisorService.GetContextAsync(_session.CurrentUserId!.Value, DateTime.Now);
            _ctxRateValue.Text = $"%{ctx.AttendanceRatePercent:0.#}";
            _ctxRateValue.Appearance.ForeColor = ThemePalette.Primary;

            _ctxRiskValue.Text = $"{ctx.RiskyCourseCount} ders";
            _ctxRiskValue.Appearance.ForeColor = ctx.RiskyCourseCount > 0 ? ThemePalette.CriticalFore : ThemePalette.SafeFore;

            _ctxDeadlineValue.Text = ctx.NearestDeadlineText;
            _ctxNextLessonValue.Text = ctx.NextLessonText;
            _ctxEngineValue.Text = ctx.HasLiveGeminiKey ? $"Canlı ({ctx.ModelName})" : "Yerel Analiz";
            _ctxEngineValue.Appearance.ForeColor = ctx.HasLiveGeminiKey ? ThemePalette.SafeFore : ThemePalette.WarningFore;
        }
        catch
        {
            // Bağlantı geçici olarak yoksa sessizce geç
        }
    }

    private void ResetChat()
    {
        _history.Clear();
        _chatStack.Controls.Clear();
        AddWelcomeBubble();
    }

    private void AddWelcomeBubble()
    {
        AddChatCard(
            isUser: false,
            text: "Merhaba! Canlı ders programın, devamsızlık hakların, yaklaşan sınav ve ödevlerin üzerinden bana istediğini sorabilir veya 'Ders Programı Aktar' sekmesinden görsel/metinle programını otomatik yükleyebilirsin.",
            badge: _advisorService?.IsLiveGeminiConfigured == true ? _advisorService.ActiveModelName : "Yerel Analiz");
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
        _sendBtn.Text = "Yanıtlanıyor...";

        AddChatCard(isUser: true, text: question, badge: null);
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

            AddChatCard(isUser: false, text: response.Reply, badge: response.EngineLabel);
            await RefreshDataAsync();
        }
        catch (DomainException ex)
        {
            AddChatCard(isUser: false, text: ex.Message, badge: "Uyarı");
        }
        catch
        {
            AddChatCard(isUser: false, text: "Asistana şu anda ulaşılamıyor. İnternet bağlantınızı kontrol edip tekrar deneyin.", badge: "Hata");
        }
        finally
        {
            _isChatBusy = false;
            if (!IsDisposed)
            {
                _sendBtn.Text = "Gönder";
                _sendBtn.Enabled = true;
            }
        }
    }

    private void AddChatCard(bool isUser, string text, string? badge)
    {
        var bubble = new ChatMessageCard(isUser, text, badge);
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

    private async Task ConfigureApiKeyAsync()
    {
        if (_advisorService is null)
        {
            return;
        }

        using var dlg = new ApiKeyDialog(_advisorService.IsLiveGeminiConfigured);
        if (dlg.ShowDialog(FindForm()) != DialogResult.OK)
        {
            return;
        }

        if (dlg.ClearRequested)
        {
            GeminiKeyStore.Clear();
            _advisorService.SetRuntimeApiKey(null);
        }
        else if (!string.IsNullOrWhiteSpace(dlg.EnteredApiKey))
        {
            GeminiKeyStore.Save(dlg.EnteredApiKey);
            _advisorService.SetRuntimeApiKey(dlg.EnteredApiKey);
        }

        await RefreshDataAsync();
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
                ShowImportStatus($"{_previewRows.Count} ders oturumu önizlemeye eklendi. Kontrol edip Neon'a kaydedebilirsiniz.", isError: false);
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
                _saveScheduleBtn.Text = "Programı Neon'a Kaydet";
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
        private readonly bool _isUser;
        private readonly string _text;
        private readonly string? _badge;

        public ChatMessageCard(bool isUser, string text, string? badge)
        {
            _isUser = isUser;
            _text = text;
            _badge = badge;
            DoubleBuffered = true;
            Margin = new Padding(0, 0, 0, 12);
            ApplyTheme();
        }

        public void ApplyTheme()
        {
            BackColor = ThemePalette.Surface;
            Invalidate();
        }

        public void AdjustWidth(int containerWidth)
        {
            int maxBubbleW = Math.Min(560, (int)(containerWidth * 0.85));
            int textW = _isUser ? maxBubbleW - 28 : maxBubbleW - 62;
            var measured = TextRenderer.MeasureText(
                _text,
                ThemeTypography.Body,
                new Size(Math.Max(140, textW), 2000),
                TextFormatFlags.WordBreak);

            int extraHeader = string.IsNullOrEmpty(_badge) ? 0 : 22;
            int h = Math.Max(46, measured.Height + 24 + extraHeader);
            Size = new Size(containerWidth, h);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            var p = ThemePalette.Current;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(p.Surface);

            int maxBubbleW = Math.Min(560, (int)(Width * 0.85));

            if (_isUser)
            {
                var measured = TextRenderer.MeasureText(
                    _text,
                    ThemeTypography.Body,
                    new Size(maxBubbleW - 28, 2000),
                    TextFormatFlags.WordBreak);
                int boxW = Math.Clamp(measured.Width + 28, 120, maxBubbleW);
                var rect = new RectangleF(Width - boxW - 2, 1, boxW, Height - 2);
                using var path = ModernCardPanel.CreateRoundedPath(rect, 8f);
                using var fill = new SolidBrush(p.PrimarySoft);
                using var border = new Pen(p.CalloutBorder, 1f);
                g.FillPath(fill, path);
                g.DrawPath(border, path);

                TextRenderer.DrawText(
                    g,
                    _text,
                    ThemeTypography.Body,
                    new Rectangle((int)rect.X + 14, 10, boxW - 28, Height - 20),
                    p.TextPrimary,
                    TextFormatFlags.Left | TextFormatFlags.WordBreak);
            }
            else
            {
                var tileRect = new RectangleF(0, 2, 30, 30);
                using var tilePath = ModernCardPanel.CreateRoundedPath(tileRect, 7f);
                using var tileFill = new SolidBrush(p.PrimarySoft);
                using var tileBorder = new Pen(p.CalloutBorder, 1f);
                g.FillPath(tileFill, tilePath);
                g.DrawPath(tileBorder, tilePath);

                var svg = SvgIcons.Get("ai-import", p.Primary);
                using (var bmp = SvgBitmap.Create(svg).Render(new Size(16, 16), null))
                {
                    g.DrawImage(bmp, 7, 9, 16, 16);
                }

                var rect = new RectangleF(38, 1, Width - 42, Height - 2);
                using var cardPath = ModernCardPanel.CreateRoundedPath(rect, 8f);
                using var cardFill = new SolidBrush(p.SurfaceSubtle);
                using var cardBorder = new Pen(p.Border, 1f);
                g.FillPath(cardFill, cardPath);
                g.DrawPath(cardBorder, cardPath);

                int textTop = 10;
                if (!string.IsNullOrEmpty(_badge))
                {
                    TextRenderer.DrawText(
                        g,
                        _badge,
                        ThemeTypography.Caption,
                        new Rectangle((int)rect.X + 14, 8, (int)rect.Width - 28, 16),
                        p.Primary,
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
                    textTop = 28;
                }

                TextRenderer.DrawText(
                    g,
                    _text,
                    ThemeTypography.Body,
                    new Rectangle((int)rect.X + 14, textTop, (int)rect.Width - 28, Height - textTop - 10),
                    p.TextPrimary,
                    TextFormatFlags.Left | TextFormatFlags.WordBreak);
            }
        }
    }

    private sealed class ApiKeyDialog : XtraForm
    {
        private readonly TextEdit _keyEdit;

        public string EnteredApiKey => _keyEdit.Text?.Trim() ?? string.Empty;
        public bool ClearRequested { get; private set; }

        public ApiKeyDialog(bool currentlyConfigured)
        {
            Text = "Google Gemini API Anahtarı";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(460, 214);
            DesignSystem.StyleForm(this);

            var root = new Panel { Dock = DockStyle.Fill, Padding = new Padding(18), BackColor = ThemePalette.Surface };

            var info = new LabelControl
            {
                Text = currentlyConfigured
                    ? "Canlı Gemini anahtarı şu an aktif. Güncellemek için yeni anahtarı yapıştırabilir veya silebilirsiniz."
                    : "Ücretsiz Gemini anahtarınızı aistudio.google.com/apikey adresinden alıp buraya yapıştırın (DPAPI ile şifreli saklanır).",
                Dock = DockStyle.Top,
                AutoSizeMode = LabelAutoSizeMode.Vertical,
                Padding = new Padding(0, 0, 0, 10)
            };
            info.Appearance.Font = ThemeTypography.Body;
            info.Appearance.ForeColor = ThemePalette.TextSecondary;
            info.Appearance.Options.UseFont = true;
            info.Appearance.Options.UseForeColor = true;

            _keyEdit = new TextEdit { Dock = DockStyle.Top };
            _keyEdit.Properties.NullValuePrompt = "AIza...";
            _keyEdit.Properties.NullValuePromptShowForEmptyValue = true;
            _keyEdit.Properties.UseSystemPasswordChar = true;
            DesignSystem.StyleInput(_keyEdit);

            var btnRow = new FlowLayoutPanel
            {
                Dock = DockStyle.Bottom,
                Height = 40,
                FlowDirection = FlowDirection.RightToLeft,
                WrapContents = false,
                BackColor = ThemePalette.Surface
            };

            var saveBtn = new SimpleButton { Text = "Kaydet", Width = 96, AllowFocus = false };
            DesignSystem.StylePrimaryButton(saveBtn);
            saveBtn.Click += (_, _) =>
            {
                DialogResult = DialogResult.OK;
                Close();
            };

            var clearBtn = new SimpleButton { Text = "Anahtarı Sil", Width = 104, Margin = new Padding(0, 0, 8, 0), Visible = currentlyConfigured, AllowFocus = false };
            DesignSystem.StyleSecondaryButton(clearBtn);
            clearBtn.Appearance.ForeColor = ThemePalette.CriticalFore;
            clearBtn.Appearance.Options.UseForeColor = true;
            clearBtn.Click += (_, _) =>
            {
                ClearRequested = true;
                DialogResult = DialogResult.OK;
                Close();
            };

            var cancelBtn = new SimpleButton { Text = "İptal", Width = 84, Margin = new Padding(0, 0, 8, 0), AllowFocus = false };
            DesignSystem.StyleSecondaryButton(cancelBtn);
            cancelBtn.Click += (_, _) =>
            {
                DialogResult = DialogResult.Cancel;
                Close();
            };

            btnRow.Controls.Add(saveBtn);
            btnRow.Controls.Add(clearBtn);
            btnRow.Controls.Add(cancelBtn);

            root.Controls.Add(btnRow);
            root.Controls.Add(_keyEdit);
            root.Controls.Add(info);
            Controls.Add(root);
            AcceptButton = saveBtn;
        }
    }
}
