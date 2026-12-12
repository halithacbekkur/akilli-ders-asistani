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
        PageBackground: ColorTranslator.FromHtml("#F3F6F6"),
        Surface: ColorTranslator.FromHtml("#FFFFFF"),
        SurfaceSubtle: ColorTranslator.FromHtml("#F8FAFA"),
        SurfaceHover: ColorTranslator.FromHtml("#EDF2F2"),
        Border: ColorTranslator.FromHtml("#E2E8F0"),
        SidebarBackground: ColorTranslator.FromHtml("#0B3B3C"),
        SidebarHover: ColorTranslator.FromHtml("#124C4D"),
        SidebarActiveBack: ColorTranslator.FromHtml("#FFFFFF"),
        SidebarActiveFore: ColorTranslator.FromHtml("#0B3B3C"),
        SidebarText: ColorTranslator.FromHtml("#D7ECEB"),
        SidebarMuted: ColorTranslator.FromHtml("#82B3B4"),
        Primary: ColorTranslator.FromHtml("#0F766E"),
        PrimaryHover: ColorTranslator.FromHtml("#115E59"),
        PrimarySoft: ColorTranslator.FromHtml("#E6F5F3"),
        PrimaryTextOnAccent: ColorTranslator.FromHtml("#FFFFFF"),
        TextPrimary: ColorTranslator.FromHtml("#0F172A"),
        TextSecondary: ColorTranslator.FromHtml("#64748B"),
        TextMuted: ColorTranslator.FromHtml("#94A3B8"),
        CalloutBack: ColorTranslator.FromHtml("#E6F5F3"),
        CalloutBorder: ColorTranslator.FromHtml("#B9E5DF"),
        CalloutFore: ColorTranslator.FromHtml("#0B3B3C"),
        SafeBack: ColorTranslator.FromHtml("#E6F6EC"),
        SafeFore: ColorTranslator.FromHtml("#15803D"),
        WarningBack: ColorTranslator.FromHtml("#FEF3C7"),
        WarningFore: ColorTranslator.FromHtml("#B45309"),
        CriticalBack: ColorTranslator.FromHtml("#FEE2E2"),
        CriticalFore: ColorTranslator.FromHtml("#B91C1C"),
        ExceededBack: ColorTranslator.FromHtml("#FECACA"),
        ExceededFore: ColorTranslator.FromHtml("#991B1B"),
        InfoBack: ColorTranslator.FromHtml("#E0F2FE"),
        InfoFore: ColorTranslator.FromHtml("#0369A1"),
        RingTrack: ColorTranslator.FromHtml("#E2E8F0"),
        RingProgress: ColorTranslator.FromHtml("#0F766E"));

    public static readonly ThemePaletteColors Dark = new(
        PageBackground: ColorTranslator.FromHtml("#081214"),
        Surface: ColorTranslator.FromHtml("#101C1F"),
        SurfaceSubtle: ColorTranslator.FromHtml("#152529"),
        SurfaceHover: ColorTranslator.FromHtml("#1A2D32"),
        Border: ColorTranslator.FromHtml("#1E3237"),
        SidebarBackground: ColorTranslator.FromHtml("#07191B"),
        SidebarHover: ColorTranslator.FromHtml("#0E2B2E"),
        SidebarActiveBack: ColorTranslator.FromHtml("#114B4B"),
        SidebarActiveFore: ColorTranslator.FromHtml("#E6FFFA"),
        SidebarText: ColorTranslator.FromHtml("#D6E4E5"),
        SidebarMuted: ColorTranslator.FromHtml("#94B4B6"),
        Primary: ColorTranslator.FromHtml("#14B8A6"),
        PrimaryHover: ColorTranslator.FromHtml("#0D9488"),
        PrimarySoft: ColorTranslator.FromHtml("#103235"),
        PrimaryTextOnAccent: ColorTranslator.FromHtml("#042F2E"),
        TextPrimary: ColorTranslator.FromHtml("#F1F5F9"),
        TextSecondary: ColorTranslator.FromHtml("#A8B8C8"),
        TextMuted: ColorTranslator.FromHtml("#8FA3B3"),
        CalloutBack: ColorTranslator.FromHtml("#0E2B2B"),
        CalloutBorder: ColorTranslator.FromHtml("#154B4A"),
        CalloutFore: ColorTranslator.FromHtml("#5EEAD4"),
        SafeBack: ColorTranslator.FromHtml("#0F2E22"),
        SafeFore: ColorTranslator.FromHtml("#34D399"),
        WarningBack: ColorTranslator.FromHtml("#33220B"),
        WarningFore: ColorTranslator.FromHtml("#FBBF24"),
        CriticalBack: ColorTranslator.FromHtml("#351418"),
        CriticalFore: ColorTranslator.FromHtml("#F87171"),
        ExceededBack: ColorTranslator.FromHtml("#45151B"),
        ExceededFore: ColorTranslator.FromHtml("#FCA5A5"),
        InfoBack: ColorTranslator.FromHtml("#0F2537"),
        InfoFore: ColorTranslator.FromHtml("#60A5FA"),
        RingTrack: ColorTranslator.FromHtml("#1E3237"),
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

    public static void SetMode(AppThemeMode mode)
    {
        if (CurrentMode == mode)
        {
            return;
        }

        CurrentMode = mode;
        _ = Task.Run(() => SaveMode(mode));

        var openForms = new List<Form>();
        foreach (Form form in Application.OpenForms)
        {
            if (form is { IsDisposed: false, IsHandleCreated: true, Visible: true })
            {
                openForms.Add(form);
            }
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
            }
        }
    }

    public static void ToggleMode()
        => SetMode(CurrentMode == AppThemeMode.Light ? AppThemeMode.Dark : AppThemeMode.Light);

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
    public const int SidebarWidth = 256;
    public const int HeaderHeight = 78;
    public const int ButtonHeight = 34;
    public const int CardCornerRadius = 10;
    public const int ButtonCornerRadius = 7;
    public const int PillCornerRadius = 6;
}
