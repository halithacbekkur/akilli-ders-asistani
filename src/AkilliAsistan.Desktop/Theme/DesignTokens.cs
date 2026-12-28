using System.Drawing.Text;
using System.IO;
using System.Runtime.InteropServices;

namespace AkilliAsistan.Desktop.Theme;

public enum AppThemeMode
{
    Light,
    Dark
}

/// <summary>
/// Tek bir tema moduna (Açık veya Koyu) ait tüm anlamsal renk tokenları.
/// </summary>
public sealed record ThemePaletteColors(
    Color PageBackground,
    Color Surface,
    Color SurfaceSubtle,
    Color SurfaceHover,
    Color Border,
    Color SidebarBackground,
    Color SidebarHover,
    Color SidebarActiveBack,
    Color SidebarActiveFore,
    Color SidebarText,
    Color SidebarMuted,
    Color Primary,
    Color PrimaryHover,
    Color PrimarySoft,
    Color PrimaryTextOnAccent,
    Color TextPrimary,
    Color TextSecondary,
    Color TextMuted,
    Color CalloutBack,
    Color CalloutBorder,
    Color CalloutFore,
    Color SafeBack,
    Color SafeFore,
    Color WarningBack,
    Color WarningFore,
    Color CriticalBack,
    Color CriticalFore,
    Color ExceededBack,
    Color ExceededFore,
    Color InfoBack,
    Color InfoFore,
    Color RingTrack,
    Color RingProgress);

/// <summary>
/// Merkezi Açık ve Koyu tema yöneticisi.
/// Tüm ekranlar bu sınıf üzerinden dinamik olarak güncellenir.
/// </summary>
public static class ThemePalette
{
    public static readonly ThemePaletteColors Light = new(
        PageBackground: ColorTranslator.FromHtml("#F7F7F5"),
        Surface: ColorTranslator.FromHtml("#FFFFFF"),
        SurfaceSubtle: ColorTranslator.FromHtml("#F1F1EE"),
        SurfaceHover: ColorTranslator.FromHtml("#EAEAE6"),
        Border: ColorTranslator.FromHtml("#E2E2DC"),
        SidebarBackground: ColorTranslator.FromHtml("#F1F1EE"),
        SidebarHover: ColorTranslator.FromHtml("#EAEAE6"),
        SidebarActiveBack: ColorTranslator.FromHtml("#CCFBF1"),
        SidebarActiveFore: ColorTranslator.FromHtml("#134E4A"),
        SidebarText: ColorTranslator.FromHtml("#52525B"),
        SidebarMuted: ColorTranslator.FromHtml("#52525B"),
        Primary: ColorTranslator.FromHtml("#0F766E"),
        PrimaryHover: ColorTranslator.FromHtml("#115E59"),
        PrimarySoft: ColorTranslator.FromHtml("#CCFBF1"),
        PrimaryTextOnAccent: ColorTranslator.FromHtml("#FFFFFF"),
        TextPrimary: ColorTranslator.FromHtml("#18181B"),
        TextSecondary: ColorTranslator.FromHtml("#52525B"),
        TextMuted: ColorTranslator.FromHtml("#71717A"),
        CalloutBack: ColorTranslator.FromHtml("#CCFBF1"),
        CalloutBorder: ColorTranslator.FromHtml("#99F6E4"),
        CalloutFore: ColorTranslator.FromHtml("#134E4A"),
        SafeBack: ColorTranslator.FromHtml("#D1FAE5"),
        SafeFore: ColorTranslator.FromHtml("#065F46"),
        WarningBack: ColorTranslator.FromHtml("#FEF3C7"),
        WarningFore: ColorTranslator.FromHtml("#92400E"),
        CriticalBack: ColorTranslator.FromHtml("#FEE2E2"),
        CriticalFore: ColorTranslator.FromHtml("#991B1B"),
        ExceededBack: ColorTranslator.FromHtml("#FECACA"),
        ExceededFore: ColorTranslator.FromHtml("#991B1B"),
        InfoBack: ColorTranslator.FromHtml("#E0F2FE"),
        InfoFore: ColorTranslator.FromHtml("#0369A1"),
        RingTrack: ColorTranslator.FromHtml("#E2E2DC"),
        RingProgress: ColorTranslator.FromHtml("#0F766E"));

    public static readonly ThemePaletteColors Dark = new(
        PageBackground: ColorTranslator.FromHtml("#0C0D0E"),
        Surface: ColorTranslator.FromHtml("#181A1D"),
        SurfaceSubtle: ColorTranslator.FromHtml("#141618"),
        SurfaceHover: ColorTranslator.FromHtml("#1F2226"),
        Border: ColorTranslator.FromHtml("#26292E"),
        SidebarBackground: ColorTranslator.FromHtml("#121315"),
        SidebarHover: ColorTranslator.FromHtml("#181A1D"),
        SidebarActiveBack: ColorTranslator.FromHtml("#132826"),
        SidebarActiveFore: ColorTranslator.FromHtml("#EDEDEF"),
        SidebarText: ColorTranslator.FromHtml("#8A8F98"),
        SidebarMuted: ColorTranslator.FromHtml("#8A8F98"),
        Primary: ColorTranslator.FromHtml("#14B8A6"),
        PrimaryHover: ColorTranslator.FromHtml("#2DD4BF"),
        PrimarySoft: ColorTranslator.FromHtml("#132826"),
        PrimaryTextOnAccent: ColorTranslator.FromHtml("#FFFFFF"),
        TextPrimary: ColorTranslator.FromHtml("#EDEDEF"),
        TextSecondary: ColorTranslator.FromHtml("#8A8F98"),
        TextMuted: ColorTranslator.FromHtml("#6B707A"),
        CalloutBack: ColorTranslator.FromHtml("#132826"),
        CalloutBorder: ColorTranslator.FromHtml("#1D4A45"),
        CalloutFore: ColorTranslator.FromHtml("#99F6E4"),
        SafeBack: ColorTranslator.FromHtml("#0E2922"),
        SafeFore: ColorTranslator.FromHtml("#6EE7B7"),
        WarningBack: ColorTranslator.FromHtml("#291F0D"),
        WarningFore: ColorTranslator.FromHtml("#FCD34D"),
        CriticalBack: ColorTranslator.FromHtml("#2E1618"),
        CriticalFore: ColorTranslator.FromHtml("#FCA5A5"),
        ExceededBack: ColorTranslator.FromHtml("#3B181B"),
        ExceededFore: ColorTranslator.FromHtml("#FCA5A5"),
        InfoBack: ColorTranslator.FromHtml("#102433"),
        InfoFore: ColorTranslator.FromHtml("#7DD3FC"),
        RingTrack: ColorTranslator.FromHtml("#26292E"),
        RingProgress: ColorTranslator.FromHtml("#14B8A6"));

    private static readonly string ThemePrefPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "AkilliAsistan",
        "theme.txt");

    public static AppThemeMode CurrentMode { get; private set; } = LoadSavedMode();
    public static ThemePaletteColors Current => CurrentMode == AppThemeMode.Dark ? Dark : Light;
    public static event EventHandler? ThemeChanged;

    private static AppThemeMode LoadSavedMode()
    {
        try
        {
            if (File.Exists(ThemePrefPath))
            {
                string raw = File.ReadAllText(ThemePrefPath).Trim();
                if (Enum.TryParse<AppThemeMode>(raw, ignoreCase: true, out var parsed))
                {
                    return parsed;
                }
            }
        }
        catch
        {
            // Okuma hatasında varsayılan açık tema kullanılır
        }
        return AppThemeMode.Light;
    }

    private static void SaveMode(AppThemeMode mode)
    {
        try
        {
            string? dir = Path.GetDirectoryName(ThemePrefPath);
            if (!string.IsNullOrEmpty(dir))
            {
                Directory.CreateDirectory(dir);
            }
            File.WriteAllText(ThemePrefPath, mode.ToString());
        }
        catch
        {
            // Yazma hatası uygulamayı engellemez
        }
    }

    private const int WmSetRedraw = 0x000B;
    private const uint RdwInvalidate = 0x0001;
    private const uint RdwErase = 0x0004;
    private const uint RdwAllChildren = 0x0080;
    private const uint RdwUpdateNow = 0x0100;
    private const uint RdwFrame = 0x0400;

    [DllImport("user32.dll")]
    private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern bool RedrawWindow(IntPtr hWnd, IntPtr lprcUpdate, IntPtr hrgnUpdate, uint flags);

    [DllImport("user32.dll")]
    private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

    [DllImport("user32.dll")]
    private static extern IntPtr GetDC(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UpdateLayeredWindow(
        IntPtr hwnd,
        IntPtr hdcDst,
        ref Win32Point pptDst,
        ref Win32Size psize,
        IntPtr hdcSrc,
        ref Win32Point pptSrc,
        int crKey,
        ref BlendFunction pblend,
        int dwFlags);

    [DllImport("gdi32.dll")]
    private static extern IntPtr CreateCompatibleDC(IntPtr hdc);

    [DllImport("gdi32.dll")]
    private static extern bool DeleteDC(IntPtr hdc);

    [DllImport("gdi32.dll")]
    private static extern IntPtr SelectObject(IntPtr hdc, IntPtr hObject);

    [DllImport("gdi32.dll")]
    private static extern bool DeleteObject(IntPtr hObject);

    [DllImport("dwmapi.dll")]
    private static extern int DwmFlush();

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int dwAttribute, ref int pvAttribute, int cbAttribute);

    [DllImport("dwmapi.dll")]
    private static extern int DwmGetWindowAttribute(IntPtr hwnd, int dwAttribute, out Win32Rect pvAttribute, int cbAttribute);

    [StructLayout(LayoutKind.Sequential)]
    private struct Win32Rect
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Win32Point
    {
        public int X;
        public int Y;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Win32Size
    {
        public int Width;
        public int Height;
    }

    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    private struct BlendFunction
    {
        public byte BlendOp;
        public byte BlendFlags;
        public byte SourceConstantAlpha;
        public byte AlphaFormat;
    }

    private static bool _isSwitchingTheme;

    /// <summary>
    /// Gizli sayfalarda tema geçişini erteleyip yalnızca görünür olunca anında uygular.
    /// </summary>
    public static void AttachLazyTheme(Control control, Action applyTheme)
    {
        AppThemeMode lastApplied = CurrentMode;

        void SyncIfNeeded()
        {
            if (control.IsDisposed || lastApplied == CurrentMode)
            {
                return;
            }

            if (control.Visible)
            {
                lastApplied = CurrentMode;
                applyTheme();
            }
        }

        void OnThemeChanged(object? sender, EventArgs e) => SyncIfNeeded();
        void OnVisibleChanged(object? sender, EventArgs e) => SyncIfNeeded();

        ThemeChanged += OnThemeChanged;
        control.VisibleChanged += OnVisibleChanged;
        control.Disposed += (_, _) =>
        {
            ThemeChanged -= OnThemeChanged;
            control.VisibleChanged -= OnVisibleChanged;
        };
    }

    public static void SetMode(AppThemeMode mode)
    {
        if (CurrentMode == mode || _isSwitchingTheme)
        {
            return;
        }

        _isSwitchingTheme = true;
        CurrentMode = mode;
        _ = Task.Run(() => SaveMode(mode));

        var openForms = new List<Form>();
        foreach (Form form in Application.OpenForms)
        {
            if (form is { IsDisposed: false, IsHandleCreated: true, Visible: true } &&
                form.WindowState != FormWindowState.Minimized)
            {
                openForms.Add(form);
            }
        }

        var sprites = new List<LayeredFreezeSprite>(openForms.Count);
        foreach (var form in openForms)
        {
            var sprite = LayeredFreezeSprite.TryCaptureAndShow(form);
            if (sprite is not null)
            {
                sprites.Add(sprite);
            }
        }

        if (sprites.Count > 0)
        {
            TryDwmFlush();
        }

        foreach (var form in openForms)
        {
            SendMessage(form.Handle, WmSetRedraw, IntPtr.Zero, IntPtr.Zero);
            form.SuspendLayout();
        }

        try
        {
            DesignSystem.ApplyDevExpressSkin(mode);
            ThemeChanged?.Invoke(null, EventArgs.Empty);
        }
        finally
        {
            foreach (var form in openForms)
            {
                if (form.IsDisposed || !form.IsHandleCreated)
                {
                    continue;
                }

                form.ResumeLayout(performLayout: true);
                SendMessage(form.Handle, WmSetRedraw, new IntPtr(1), IntPtr.Zero);
                RedrawWindow(
                    form.Handle,
                    IntPtr.Zero,
                    IntPtr.Zero,
                    RdwErase | RdwFrame | RdwInvalidate | RdwAllChildren | RdwUpdateNow);
                form.Update();
            }

            if (sprites.Count == 0)
            {
                _isSwitchingTheme = false;
            }
            else
            {
                // Win32'de WM_TIMER önceliği WM_PAINT'ten KESİN olarak düşüktür;
                // tüm WM_PAINT / WM_NCPAINT çizimleri %100 bitmeden bu timer tetiklenmez.
                var releaseTimer = new System.Windows.Forms.Timer { Interval = 24 };
                releaseTimer.Tick += (_, _) =>
                {
                    releaseTimer.Stop();
                    releaseTimer.Dispose();

                    foreach (var form in openForms)
                    {
                        if (!form.IsDisposed && form.IsHandleCreated)
                        {
                            form.Update();
                        }
                    }

                    TryDwmFlush();
                    foreach (var sprite in sprites)
                    {
                        sprite.Dispose();
                    }

                    _isSwitchingTheme = false;
                };
                releaseTimer.Start();
            }
        }
    }

    private static void TryDwmFlush()
    {
        try
        {
            DwmFlush();
        }
        catch
        {
            // DWM yoksa sessizce devam et
        }
    }

    /// <summary>
    /// Saf Win32 WS_EX_LAYERED GPU sprite katmanı.
    /// Form sınıfı kullanmadığı için Windows 11 açılma/kapanma animasyonu üretmez, odak çalmaz ve tek karede yok olur.
    /// </summary>
    private sealed class LayeredFreezeSprite : NativeWindow, IDisposable
    {
        private bool _disposed;

        private LayeredFreezeSprite()
        {
        }

        public static LayeredFreezeSprite? TryCaptureAndShow(Form target)
        {
            try
            {
                Rectangle captureRect = GetVisibleWindowBounds(target);
                if (captureRect.Width < 20 || captureRect.Height < 20)
                {
                    return null;
                }

                using var bmp = new Bitmap(captureRect.Width, captureRect.Height, System.Drawing.Imaging.PixelFormat.Format32bppRgb);
                using (var g = Graphics.FromImage(bmp))
                {
                    g.CopyFromScreen(captureRect.Location, Point.Empty, captureRect.Size, CopyPixelOperation.SourceCopy);
                }

                var sprite = new LayeredFreezeSprite();
                const int wsPopup = unchecked((int)0x80000000);
                const int wsExLayered = 0x00080000;
                const int wsExTopMost = 0x00000008;
                const int wsExNoActivate = 0x08000000;
                const int wsExToolWindow = 0x00000080;
                const int wsExTransparent = 0x00000020;

                var cp = new CreateParams
                {
                    X = captureRect.X,
                    Y = captureRect.Y,
                    Width = captureRect.Width,
                    Height = captureRect.Height,
                    Style = wsPopup,
                    ExStyle = wsExLayered | wsExTopMost | wsExNoActivate | wsExToolWindow | wsExTransparent
                };

                sprite.CreateHandle(cp);
                if (sprite.Handle == IntPtr.Zero)
                {
                    return null;
                }

                try
                {
                    const int dwmwaTransitionsForceDisabled = 3;
                    int disable = 1;
                    DwmSetWindowAttribute(sprite.Handle, dwmwaTransitionsForceDisabled, ref disable, sizeof(int));
                }
                catch
                {
                    // Eski Windows sürümlerinde yoksay
                }

                IntPtr screenDc = GetDC(IntPtr.Zero);
                IntPtr memDc = CreateCompatibleDC(screenDc);
                IntPtr hBitmap = bmp.GetHbitmap();
                IntPtr oldBitmap = SelectObject(memDc, hBitmap);
                try
                {
                    var dstPt = new Win32Point { X = captureRect.X, Y = captureRect.Y };
                    var srcPt = new Win32Point { X = 0, Y = 0 };
                    var size = new Win32Size { Width = captureRect.Width, Height = captureRect.Height };
                    var blend = new BlendFunction
                    {
                        BlendOp = 0, // AC_SRC_OVER
                        BlendFlags = 0,
                        SourceConstantAlpha = 255,
                        AlphaFormat = 0 // Tam opak (CopyFromScreen alfa baytından bağımsız)
                    };

                    const int ulwAlpha = 0x00000002;
                    if (!UpdateLayeredWindow(sprite.Handle, screenDc, ref dstPt, ref size, memDc, ref srcPt, 0, ref blend, ulwAlpha))
                    {
                        sprite.Dispose();
                        return null;
                    }
                }
                finally
                {
                    SelectObject(memDc, oldBitmap);
                    DeleteObject(hBitmap);
                    DeleteDC(memDc);
                    ReleaseDC(IntPtr.Zero, screenDc);
                }

                const int swShowNoActivate = 4;
                ShowWindow(sprite.Handle, swShowNoActivate);
                return sprite;
            }
            catch
            {
                return null;
            }
        }

        private static Rectangle GetVisibleWindowBounds(Form target)
        {
            var screen = Screen.FromControl(target);
            if (target.WindowState == FormWindowState.Maximized)
            {
                return screen.WorkingArea;
            }

            const int dwmwaExtendedFrameBounds = 9;
            if (DwmGetWindowAttribute(target.Handle, dwmwaExtendedFrameBounds, out var rect, Marshal.SizeOf<Win32Rect>()) == 0)
            {
                var r = Rectangle.FromLTRB(rect.Left, rect.Top, rect.Right, rect.Bottom);
                if (r.Width > 20 && r.Height > 20)
                {
                    return Rectangle.Intersect(r, screen.Bounds);
                }
            }

            return Rectangle.Intersect(target.Bounds, screen.Bounds);
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            if (Handle != IntPtr.Zero)
            {
                DestroyHandle();
            }
        }
    }

    public static void ToggleMode()
        => SetMode(CurrentMode == AppThemeMode.Light ? AppThemeMode.Dark : AppThemeMode.Light);

    private static readonly Color[] DarkCourseAccents =
    {
        ColorTranslator.FromHtml("#5EEAD4"),
        ColorTranslator.FromHtml("#7DD3FC"),
        ColorTranslator.FromHtml("#FCD34D"),
        ColorTranslator.FromHtml("#CBD5E1"),
        ColorTranslator.FromHtml("#FDA4AF")
    };

    private static readonly Color[] LightCourseAccents =
    {
        ColorTranslator.FromHtml("#0F766E"),
        ColorTranslator.FromHtml("#0284C7"),
        ColorTranslator.FromHtml("#D97706"),
        ColorTranslator.FromHtml("#475569"),
        ColorTranslator.FromHtml("#E11D48")
    };

    public static Color GetCourseAccentColor(int courseId)
    {
        int index = Math.Abs(courseId) % DarkCourseAccents.Length;
        return CurrentMode == AppThemeMode.Dark ? DarkCourseAccents[index] : LightCourseAccents[index];
    }

    // Kısayol erişim özellikleri
    public static Color PageBackground => Current.PageBackground;
    public static Color Surface => Current.Surface;
    public static Color SurfaceSubtle => Current.SurfaceSubtle;
    public static Color SurfaceHover => Current.SurfaceHover;
    public static Color Border => Current.Border;
    public static Color SidebarBackground => Current.SidebarBackground;
    public static Color Primary => Current.Primary;
    public static Color PrimaryHover => Current.PrimaryHover;
    public static Color PrimarySoft => Current.PrimarySoft;
    public static Color PrimaryTextOnAccent => Current.PrimaryTextOnAccent;
    public static Color TextPrimary => Current.TextPrimary;
    public static Color TextSecondary => Current.TextSecondary;
    public static Color TextMuted => Current.TextMuted;
    public static Color SafeBack => Current.SafeBack;
    public static Color SafeFore => Current.SafeFore;
    public static Color WarningBack => Current.WarningBack;
    public static Color WarningFore => Current.WarningFore;
    public static Color CriticalBack => Current.CriticalBack;
    public static Color CriticalFore => Current.CriticalFore;
    public static Color ExceededBack => Current.ExceededBack;
    public static Color ExceededFore => Current.ExceededFore;
}

/// <summary>
/// Merkezi tipografi sistemi: Segoe UI Variable (bulunamazsa Segoe UI).
/// </summary>
public static class ThemeTypography
{
    private static readonly string RegularFamily;
    private static readonly string SemiBoldFamily;
    private static readonly FontStyle SemiBoldFallbackStyle;

    public static Font PageTitle { get; }
    public static Font SectionTitle { get; }
    public static Font Body { get; }
    public static Font BodyStrong { get; }
    public static Font Button { get; }
    public static Font Caption { get; }
    public static Font KpiValue { get; }

    static ThemeTypography()
    {
        using var installed = new InstalledFontCollection();
        var families = installed.Families
            .Select(f => f.Name)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        RegularFamily = PickFirst(families, "Segoe UI Variable Text", "Segoe UI Variable", "Segoe UI");

        if (families.Contains("Segoe UI Variable Display Semib"))
        {
            SemiBoldFamily = "Segoe UI Variable Display Semib";
            SemiBoldFallbackStyle = FontStyle.Regular;
        }
        else if (families.Contains("Segoe UI Variable Text Semib"))
        {
            SemiBoldFamily = "Segoe UI Variable Text Semib";
            SemiBoldFallbackStyle = FontStyle.Regular;
        }
        else if (families.Contains("Segoe UI Semibold"))
        {
            SemiBoldFamily = "Segoe UI Semibold";
            SemiBoldFallbackStyle = FontStyle.Regular;
        }
        else
        {
            SemiBoldFamily = RegularFamily;
            SemiBoldFallbackStyle = FontStyle.Bold;
        }

        PageTitle = new Font(SemiBoldFamily, 16f, SemiBoldFallbackStyle);
        SectionTitle = new Font(SemiBoldFamily, 11.5f, SemiBoldFallbackStyle);
        Body = new Font(RegularFamily, 9.5f, FontStyle.Regular);
        BodyStrong = new Font(SemiBoldFamily, 9.5f, SemiBoldFallbackStyle);
        Button = new Font(SemiBoldFamily, 9f, SemiBoldFallbackStyle);
        Caption = new Font(RegularFamily, 8.5f, FontStyle.Regular);
        KpiValue = new Font(SemiBoldFamily, 20f, SemiBoldFallbackStyle);
    }

    private static string PickFirst(HashSet<string> available, params string[] candidates)
    {
        foreach (var candidate in candidates)
        {
            if (available.Contains(candidate))
            {
                return candidate;
            }
        }

        return "Segoe UI";
    }
}

/// <summary>
/// 8px tabanlı merkezi boşluk ve ölçü sistemi.
/// </summary>
public static class ThemeSpacing
{
    public const int Unit = 8;
    public const int OuterMargin = 16;
    public const int ItemGap = 12;
    public const int CardPadding = 16;
    public const int GridRowHeight = 34;
    public const int GridHeaderHeight = 36;
    public const int SidebarWidth = 272;
    public const int HeaderHeight = 78;
    public const int ButtonHeight = 34;
    public const int CardCornerRadius = 10;
    public const int ButtonCornerRadius = 7;
    public const int PillCornerRadius = 6;
}
