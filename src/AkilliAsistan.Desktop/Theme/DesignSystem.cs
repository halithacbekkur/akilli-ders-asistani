using AkilliAsistan.Core.Enums;
using DevExpress.LookAndFeel;
using DevExpress.Utils;
using DevExpress.XtraBars.Navigation;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;

namespace AkilliAsistan.Desktop.Theme;

/// <summary>
/// Uygulama genelindeki tüm DevExpress bileşenlerine merkezi tasarım kurallarını uygular.
/// </summary>
public static class DesignSystem
{
    public static void Initialize()
    {
        WindowsFormsSettings.SetDPIAware();
        WindowsFormsSettings.EnableFormSkins();
        WindowsFormsSettings.DefaultFont = ThemeTypography.Body;
        WindowsFormsSettings.DefaultMenuFont = ThemeTypography.Body;
        WindowsFormsSettings.AllowRoundedWindowCorners = DefaultBoolean.True;
        UserLookAndFeel.Default.SetSkinStyle("WXI");
    }

    public static void StyleForm(XtraForm form)
    {
        form.BackColor = ThemePalette.PageBackground;
        form.Font = ThemeTypography.Body;
    }

    public static void StyleCard(PanelControl panel)
    {
        panel.Appearance.BackColor = ThemePalette.Surface;
        panel.Appearance.Options.UseBackColor = true;
        panel.Appearance.BorderColor = ThemePalette.Border;
        panel.Appearance.Options.UseBorderColor = true;
        panel.BorderStyle = BorderStyles.Simple;
        panel.Padding = new Padding(ThemeSpacing.CardPadding);
    }

    public static void StylePrimaryButton(SimpleButton button)
    {
        button.LookAndFeel.UseDefaultLookAndFeel = false;
        button.LookAndFeel.Style = LookAndFeelStyle.Flat;
        button.ButtonStyle = BorderStyles.NoBorder;
        button.Height = ThemeSpacing.ButtonHeight;
        button.Cursor = Cursors.Hand;

        button.Appearance.BackColor = ThemePalette.Primary;
        button.Appearance.ForeColor = ThemePalette.PrimaryTextOnAccent;
        button.Appearance.Font = ThemeTypography.BodyStrong;
        button.Appearance.Options.UseBackColor = true;
        button.Appearance.Options.UseForeColor = true;
        button.Appearance.Options.UseFont = true;

        button.AppearanceHovered.BackColor = ThemePalette.PrimaryHover;
        button.AppearanceHovered.ForeColor = ThemePalette.PrimaryTextOnAccent;
        button.AppearanceHovered.Options.UseBackColor = true;
        button.AppearanceHovered.Options.UseForeColor = true;

        button.AppearancePressed.BackColor = ThemePalette.PrimaryHover;
        button.AppearancePressed.ForeColor = ThemePalette.PrimaryTextOnAccent;
        button.AppearancePressed.Options.UseBackColor = true;
        button.AppearancePressed.Options.UseForeColor = true;
    }

    public static void StyleSecondaryButton(SimpleButton button)
    {
        button.LookAndFeel.UseDefaultLookAndFeel = false;
        button.LookAndFeel.Style = LookAndFeelStyle.Flat;
        button.ButtonStyle = BorderStyles.Simple;
        button.Height = ThemeSpacing.ButtonHeight;
        button.Cursor = Cursors.Hand;

        button.Appearance.BackColor = ThemePalette.Surface;
        button.Appearance.ForeColor = ThemePalette.TextPrimary;
        button.Appearance.BorderColor = ThemePalette.Border;
        button.Appearance.Font = ThemeTypography.Body;
        button.Appearance.Options.UseBackColor = true;
        button.Appearance.Options.UseForeColor = true;
        button.Appearance.Options.UseBorderColor = true;
        button.Appearance.Options.UseFont = true;

        button.AppearanceHovered.BackColor = ThemePalette.SurfaceHover;
        button.AppearanceHovered.ForeColor = ThemePalette.TextPrimary;
        button.AppearanceHovered.Options.UseBackColor = true;
        button.AppearanceHovered.Options.UseForeColor = true;
    }

    public static void StyleGrid(GridControl grid, GridView view)
    {
        grid.LookAndFeel.UseDefaultLookAndFeel = true;

        view.BorderStyle = BorderStyles.NoBorder;
        view.OptionsView.ShowGroupPanel = false;
        view.OptionsView.ShowIndicator = false;
        view.OptionsView.ShowVerticalLines = DefaultBoolean.False;
        view.OptionsView.ShowHorizontalLines = DefaultBoolean.True;
        view.OptionsView.EnableAppearanceEvenRow = false;
        view.OptionsBehavior.Editable = false;
        view.OptionsSelection.EnableAppearanceFocusedCell = false;
        view.FocusRectStyle = DrawFocusRectStyle.None;

        view.RowHeight = ThemeSpacing.GridRowHeight;
        view.ColumnPanelRowHeight = ThemeSpacing.GridHeaderHeight;

        view.Appearance.HorzLine.BackColor = ThemePalette.Border;
        view.Appearance.HorzLine.Options.UseBackColor = true;

        view.Appearance.HeaderPanel.Font = ThemeTypography.BodyStrong;
        view.Appearance.HeaderPanel.ForeColor = ThemePalette.TextSecondary;
        view.Appearance.HeaderPanel.BackColor = ThemePalette.PageBackground;
        view.Appearance.HeaderPanel.Options.UseFont = true;
        view.Appearance.HeaderPanel.Options.UseForeColor = true;
        view.Appearance.HeaderPanel.Options.UseBackColor = true;

        view.Appearance.Row.Font = ThemeTypography.Body;
        view.Appearance.Row.ForeColor = ThemePalette.TextPrimary;
        view.Appearance.Row.BackColor = ThemePalette.Surface;
        view.Appearance.Row.Options.UseFont = true;
        view.Appearance.Row.Options.UseForeColor = true;
        view.Appearance.Row.Options.UseBackColor = true;

        view.Appearance.FocusedRow.BackColor = ThemePalette.PrimarySoft;
        view.Appearance.FocusedRow.ForeColor = ThemePalette.TextPrimary;
        view.Appearance.FocusedRow.Options.UseBackColor = true;
        view.Appearance.FocusedRow.Options.UseForeColor = true;

        view.Appearance.HideSelectionRow.BackColor = ThemePalette.Surface;
        view.Appearance.HideSelectionRow.ForeColor = ThemePalette.TextPrimary;
        view.Appearance.HideSelectionRow.Options.UseBackColor = true;
        view.Appearance.HideSelectionRow.Options.UseForeColor = true;

        view.Appearance.Empty.BackColor = ThemePalette.Surface;
        view.Appearance.Empty.Options.UseBackColor = true;
    }

    public static void StyleSidebar(AccordionControl accordion)
    {
        accordion.Width = ThemeSpacing.SidebarWidth;
        accordion.ViewType = AccordionControlViewType.Standard;
        accordion.AllowItemSelection = true;
        accordion.ShowFilterControl = ShowFilterControl.Never;
        accordion.ScrollBarMode = ScrollBarMode.Auto;
        accordion.BorderStyle = BorderStyles.NoBorder;
        accordion.BackColor = ThemePalette.SidebarBackground;
        accordion.Appearance.AccordionControl.BackColor = ThemePalette.SidebarBackground;
        accordion.Appearance.AccordionControl.Options.UseBackColor = true;

        accordion.Appearance.Item.Normal.Font = ThemeTypography.Body;
        accordion.Appearance.Item.Normal.ForeColor = ThemePalette.TextPrimary;
        accordion.Appearance.Item.Normal.Options.UseFont = true;
        accordion.Appearance.Item.Normal.Options.UseForeColor = true;

        accordion.Appearance.Item.Hovered.BackColor = ThemePalette.SurfaceHover;
        accordion.Appearance.Item.Hovered.ForeColor = ThemePalette.TextPrimary;
        accordion.Appearance.Item.Hovered.Options.UseBackColor = true;
        accordion.Appearance.Item.Hovered.Options.UseForeColor = true;

        accordion.Appearance.Item.Pressed.BackColor = ThemePalette.PrimarySoft;
        accordion.Appearance.Item.Pressed.ForeColor = ThemePalette.Primary;
        accordion.Appearance.Item.Pressed.Font = ThemeTypography.BodyStrong;
        accordion.Appearance.Item.Pressed.Options.UseBackColor = true;
        accordion.Appearance.Item.Pressed.Options.UseForeColor = true;
        accordion.Appearance.Item.Pressed.Options.UseFont = true;

        accordion.Appearance.Group.Normal.Font = ThemeTypography.Caption;
        accordion.Appearance.Group.Normal.ForeColor = ThemePalette.TextMuted;
        accordion.Appearance.Group.Normal.Options.UseFont = true;
        accordion.Appearance.Group.Normal.Options.UseForeColor = true;
    }

    public static void ApplyRiskStyle(AppearanceObject appearance, AbsenceRiskLevel risk)
    {
        (Color back, Color fore) = risk switch
        {
            AbsenceRiskLevel.Safe => (ThemePalette.SafeBack, ThemePalette.SafeFore),
            AbsenceRiskLevel.Warning => (ThemePalette.WarningBack, ThemePalette.WarningFore),
            AbsenceRiskLevel.Critical => (ThemePalette.CriticalBack, ThemePalette.CriticalFore),
            AbsenceRiskLevel.Exceeded => (ThemePalette.ExceededBack, ThemePalette.ExceededFore),
            _ => (ThemePalette.Surface, ThemePalette.TextPrimary)
        };

        appearance.BackColor = back;
        appearance.ForeColor = fore;
        appearance.Font = ThemeTypography.BodyStrong;
        appearance.Options.UseBackColor = true;
        appearance.Options.UseForeColor = true;
        appearance.Options.UseFont = true;
    }

    public static string GetRiskLabel(AbsenceRiskLevel risk) => risk switch
    {
        AbsenceRiskLevel.Safe => "Güvenli",
        AbsenceRiskLevel.Warning => "Dikkat",
        AbsenceRiskLevel.Critical => "Son Sınır",
        AbsenceRiskLevel.Exceeded => "Sınır Aşıldı",
        _ => "-"
    };
}
