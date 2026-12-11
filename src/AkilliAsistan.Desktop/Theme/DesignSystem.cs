using System.Drawing.Drawing2D;
using AkilliAsistan.Core.Enums;
using AkilliAsistan.Desktop.Controls;
using DevExpress.LookAndFeel;
using DevExpress.Utils;
using DevExpress.XtraBars.Navigation;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Base;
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

        ApplyRoundedButtonCorners(button, ThemeSpacing.ButtonCornerRadius, borderColor: null);
    }

    public static void StyleSecondaryButton(SimpleButton button)
    {
        button.LookAndFeel.UseDefaultLookAndFeel = false;
        button.LookAndFeel.Style = LookAndFeelStyle.Flat;
        button.ButtonStyle = BorderStyles.NoBorder;
        button.Height = ThemeSpacing.ButtonHeight;
        button.Cursor = Cursors.Hand;

        button.Appearance.BackColor = ThemePalette.Surface;
        button.Appearance.ForeColor = ThemePalette.TextPrimary;
        button.Appearance.Font = ThemeTypography.Body;
        button.Appearance.Options.UseBackColor = true;
        button.Appearance.Options.UseForeColor = true;
        button.Appearance.Options.UseFont = true;

        button.AppearanceHovered.BackColor = ThemePalette.SurfaceHover;
        button.AppearanceHovered.ForeColor = ThemePalette.TextPrimary;
        button.AppearanceHovered.Options.UseBackColor = true;
        button.AppearanceHovered.Options.UseForeColor = true;

        ApplyRoundedButtonCorners(button, ThemeSpacing.ButtonCornerRadius, borderColor: ThemePalette.Border);
    }

    public static void StyleGrid(GridControl grid, GridView view, bool highlightFocusedRow = true)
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
        view.OptionsSelection.EnableAppearanceFocusedRow = highlightFocusedRow;
        view.FocusRectStyle = DrawFocusRectStyle.None;

        view.RowHeight = ThemeSpacing.GridRowHeight;
        view.ColumnPanelRowHeight = ThemeSpacing.GridHeaderHeight;
        view.UserCellPadding = new Padding(8, 0, 8, 0);

        view.Appearance.HorzLine.BackColor = ThemePalette.Border;
        view.Appearance.HorzLine.Options.UseBackColor = true;

        view.Appearance.HeaderPanel.Font = ThemeTypography.Caption;
        view.Appearance.HeaderPanel.ForeColor = ThemePalette.TextSecondary;
        view.Appearance.HeaderPanel.BackColor = ThemePalette.PageBackground;
        view.Appearance.HeaderPanel.Options.UseFont = true;
        view.Appearance.HeaderPanel.Options.UseForeColor = true;
        view.Appearance.HeaderPanel.Options.UseBackColor = true;
        view.Appearance.HeaderPanel.TextOptions.HAlignment = HorzAlignment.Near;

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
        accordion.Appearance.Item.Normal.TextOptions.WordWrap = WordWrap.NoWrap;

        accordion.Appearance.Item.Hovered.BackColor = ThemePalette.SurfaceHover;
        accordion.Appearance.Item.Hovered.ForeColor = ThemePalette.TextPrimary;
        accordion.Appearance.Item.Hovered.Options.UseBackColor = true;
        accordion.Appearance.Item.Hovered.Options.UseForeColor = true;
        accordion.Appearance.Item.Hovered.TextOptions.WordWrap = WordWrap.NoWrap;

        accordion.Appearance.Item.Pressed.BackColor = ThemePalette.PrimarySoft;
        accordion.Appearance.Item.Pressed.ForeColor = ThemePalette.Primary;
        accordion.Appearance.Item.Pressed.Font = ThemeTypography.BodyStrong;
        accordion.Appearance.Item.Pressed.Options.UseBackColor = true;
        accordion.Appearance.Item.Pressed.Options.UseForeColor = true;
        accordion.Appearance.Item.Pressed.Options.UseFont = true;
        accordion.Appearance.Item.Pressed.TextOptions.WordWrap = WordWrap.NoWrap;

        accordion.Appearance.Group.Normal.Font = ThemeTypography.Caption;
        accordion.Appearance.Group.Normal.ForeColor = ThemePalette.TextMuted;
        accordion.Appearance.Group.Normal.Options.UseFont = true;
        accordion.Appearance.Group.Normal.Options.UseForeColor = true;
    }

    /// <summary>
    /// Tablo hücresinin tamamını boyamak yerine modern, yumuşak köşeli durum rozeti (pill badge) çizer.
    /// </summary>
    public static void DrawStatusPill(RowCellCustomDrawEventArgs e, string text, Color backColor, Color foreColor)
    {
        e.DefaultDraw();
        using (var bgBrush = new SolidBrush(ThemePalette.Surface))
        {
            e.Graphics.FillRectangle(bgBrush, e.Bounds);
        }

        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;

        var textSize = TextRenderer.MeasureText(text, ThemeTypography.Caption);
        int pillWidth = Math.Min(e.Bounds.Width - 10, textSize.Width + 14);
        int pillHeight = 22;
        int x = e.Bounds.X + 6;
        int y = e.Bounds.Y + (e.Bounds.Height - pillHeight) / 2;

        var pillRect = new RectangleF(x, y, pillWidth, pillHeight);
        using var path = ModernCardPanel.CreateRoundedPath(pillRect, ThemeSpacing.PillCornerRadius);
        using var pillBrush = new SolidBrush(backColor);
        e.Graphics.FillPath(pillBrush, path);

        var textRect = new Rectangle(x, y, pillWidth, pillHeight);
        TextRenderer.DrawText(
            e.Graphics,
            text,
            ThemeTypography.Caption,
            textRect,
            foreColor,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);

        e.Handled = true;
    }

    public static (Color Back, Color Fore) GetRiskColors(AbsenceRiskLevel risk) => risk switch
    {
        AbsenceRiskLevel.Safe => (ThemePalette.SafeBack, ThemePalette.SafeFore),
        AbsenceRiskLevel.Warning => (ThemePalette.WarningBack, ThemePalette.WarningFore),
        AbsenceRiskLevel.Critical => (ThemePalette.CriticalBack, ThemePalette.CriticalFore),
        AbsenceRiskLevel.Exceeded => (ThemePalette.ExceededBack, ThemePalette.ExceededFore),
        _ => (ThemePalette.SurfaceHover, ThemePalette.TextSecondary)
    };

    public static string GetRiskLabel(AbsenceRiskLevel risk) => risk switch
    {
        AbsenceRiskLevel.Safe => "Güvenli",
        AbsenceRiskLevel.Warning => "Dikkat",
        AbsenceRiskLevel.Critical => "Son Sınır",
        AbsenceRiskLevel.Exceeded => "Sınır Aşıldı",
        _ => "-"
    };

    /// <summary>
    /// Pencere başlık çubuğu ve sistem tepsisi için sade Deep Teal monogram uygulama ikonu üretir.
    /// </summary>
    public static Icon CreateAppIcon()
    {
        using var bmp = new Bitmap(32, 32);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);

            using var path = ModernCardPanel.CreateRoundedPath(new RectangleF(1, 1, 29, 29), 7f);
            using var brush = new SolidBrush(ThemePalette.Primary);
            g.FillPath(brush, path);

            using var font = new Font("Segoe UI Semibold", 15f, FontStyle.Regular, GraphicsUnit.Pixel);
            TextRenderer.DrawText(
                g,
                "A",
                font,
                new Rectangle(0, 0, 32, 31),
                ThemePalette.PrimaryTextOnAccent,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }

        return Icon.FromHandle(bmp.GetHicon());
    }

    private static void ApplyRoundedButtonCorners(SimpleButton button, int radius, Color? borderColor)
    {
        void UpdateRegion()
        {
            if (button.Width <= 0 || button.Height <= 0)
            {
                return;
            }

            using var path = ModernCardPanel.CreateRoundedPath(
                new RectangleF(0, 0, button.Width, button.Height),
                radius);
            button.Region = new Region(path);
        }

        button.SizeChanged += (_, _) => UpdateRegion();
        button.HandleCreated += (_, _) => UpdateRegion();

        if (borderColor.HasValue)
        {
            button.Paint += (_, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                var rect = new RectangleF(0.5f, 0.5f, button.Width - 1.5f, button.Height - 1.5f);
                using var path = ModernCardPanel.CreateRoundedPath(rect, radius);
                using var pen = new Pen(borderColor.Value, 1f);
                e.Graphics.DrawPath(pen, path);
            };
        }
    }
}
