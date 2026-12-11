using System.Drawing.Text;

namespace AkilliAsistan.Desktop.Theme;

/// <summary>
/// Slate & Deep Teal merkezi renk paleti.
/// Uygulamanın tüm ekranları yalnızca bu sabitleri kullanır.
/// </summary>
public static class ThemePalette
{
    // Yüzey ve zeminler
    public static readonly Color PageBackground = ColorTranslator.FromHtml("#F7F8FA");
    public static readonly Color Surface = ColorTranslator.FromHtml("#FFFFFF");
    public static readonly Color SidebarBackground = ColorTranslator.FromHtml("#FFFFFF");
    public static readonly Color SurfaceHover = ColorTranslator.FromHtml("#F1F5F9");
    public static readonly Color Border = ColorTranslator.FromHtml("#E5E7EB");

    // Birincil vurgu (Deep Teal)
    public static readonly Color Primary = ColorTranslator.FromHtml("#0F766E");
    public static readonly Color PrimaryHover = ColorTranslator.FromHtml("#115E59");
    public static readonly Color PrimarySoft = ColorTranslator.FromHtml("#F0FDFA");
    public static readonly Color PrimaryTextOnAccent = ColorTranslator.FromHtml("#FFFFFF");

    // Metin hiyerarşisi
    public static readonly Color TextPrimary = ColorTranslator.FromHtml("#111827");
    public static readonly Color TextSecondary = ColorTranslator.FromHtml("#6B7280");
    public static readonly Color TextMuted = ColorTranslator.FromHtml("#9CA3AF");

    // Devamsızlık risk rozetleri (yumuşak zemin + koyu metin)
    public static readonly Color SafeBack = ColorTranslator.FromHtml("#ECFDF5");
    public static readonly Color SafeFore = ColorTranslator.FromHtml("#15803D");

    public static readonly Color WarningBack = ColorTranslator.FromHtml("#FFFBEB");
    public static readonly Color WarningFore = ColorTranslator.FromHtml("#B45309");

    public static readonly Color CriticalBack = ColorTranslator.FromHtml("#FEF2F2");
    public static readonly Color CriticalFore = ColorTranslator.FromHtml("#B91C1C");

    public static readonly Color ExceededBack = ColorTranslator.FromHtml("#FEE2E2");
    public static readonly Color ExceededFore = ColorTranslator.FromHtml("#991B1B");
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
    public const int SidebarWidth = 240;
    public const int HeaderHeight = 72;
    public const int ButtonHeight = 34;
    public const int CardCornerRadius = 8;
    public const int ButtonCornerRadius = 6;
    public const int PillCornerRadius = 6;
}
