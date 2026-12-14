using System.Drawing.Drawing2D;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using AkilliAsistan.Core.Enums;
using AkilliAsistan.Desktop.Controls;
using DevExpress.LookAndFeel;
using DevExpress.Utils;
using DevExpress.Utils.Svg;
using DevExpress.XtraBars.Navigation;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Base;
using DevExpress.XtraGrid.Views.Grid;

namespace AkilliAsistan.Desktop.Theme;

/// <summary>
/// Uygulama genelindeki tüm DevExpress bileşenlerine merkezi Açık/Koyu tasarım kurallarını uygular.
/// </summary>
public static class DesignSystem
{
    private static readonly List<(GridControl Grid, GridView View)> RegisteredGrids = new();
    private static readonly ConditionalWeakTable<SimpleButton, ButtonVisualState> ButtonStates = new();
    private static bool _gridDeselectFilterInstalled;

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int dwAttribute, ref int pvAttribute, int cbAttribute);

    public static void Initialize()
    {
        WindowsFormsSettings.SetDPIAware();
        WindowsFormsSettings.DefaultFont = ThemeTypography.Body;
        WindowsFormsSettings.DefaultMenuFont = ThemeTypography.Body;
        WindowsFormsSettings.AllowRoundedWindowCorners = DefaultBoolean.True;
        WindowsFormsSettings.ScrollUIMode = ScrollUIMode.Fluent;
    }

    public static void ApplyNativeTitleBarTheme(Form form)
    {
        if (form.IsDisposed || !form.IsHandleCreated)
        {
            return;
        }

        try
        {
            bool isDark = ThemePalette.CurrentMode == AppThemeMode.Dark;
            int darkFlag = isDark ? 1 : 0;
            const int dwmwaUseImmersiveDarkMode = 20;
            const int dwmwaCaptionColor = 35;
            const int dwmwaTextColor = 36;

            DwmSetWindowAttribute(form.Handle, dwmwaUseImmersiveDarkMode, ref darkFlag, sizeof(int));

            Color cap = ThemePalette.PageBackground;
            int capRef = cap.R | (cap.G << 8) | (cap.B << 16);
            DwmSetWindowAttribute(form.Handle, dwmwaCaptionColor, ref capRef, sizeof(int));

            Color txt = ThemePalette.TextPrimary;
            int txtRef = txt.R | (txt.G << 8) | (txt.B << 16);
            DwmSetWindowAttribute(form.Handle, dwmwaTextColor, ref txtRef, sizeof(int));
        }
        catch
        {
            // Eski Windows sürümlerinde varsayılan başlık çubuğu korunur
        }
    }

    public static void StyleForm(XtraForm form)
    {
        form.BackColor = ThemePalette.PageBackground;
        form.Font = ThemeTypography.Body;
        if (form.IsHandleCreated)
        {
            ApplyNativeTitleBarTheme(form);
        }
        else
        {
            form.HandleCreated += (_, _) => ApplyNativeTitleBarTheme(form);
        }
    }

    public static void StyleInput(BaseEdit edit)
    {
        edit.Properties.LookAndFeel.UseDefaultLookAndFeel = false;
        edit.Properties.LookAndFeel.Style = LookAndFeelStyle.Flat;
        edit.BorderStyle = BorderStyles.Simple;
        edit.Properties.Appearance.Font = ThemeTypography.Body;
        edit.Properties.Appearance.BackColor = ThemePalette.Surface;
        edit.Properties.Appearance.ForeColor = ThemePalette.TextPrimary;
        edit.Properties.Appearance.BorderColor = ThemePalette.Border;
        edit.Properties.Appearance.Options.UseFont = true;
        edit.Properties.Appearance.Options.UseBackColor = true;
        edit.Properties.Appearance.Options.UseForeColor = true;
        edit.Properties.Appearance.Options.UseBorderColor = true;
        edit.Properties.AppearanceFocused.BorderColor = ThemePalette.Primary;
        edit.Properties.AppearanceFocused.Options.UseBorderColor = true;
        edit.Properties.AutoHeight = false;
        edit.Height = ThemeSpacing.ButtonHeight;

        if (edit is PopupBaseEdit popup)
        {
            popup.Properties.AppearanceDropDown.BackColor = ThemePalette.Surface;
            popup.Properties.AppearanceDropDown.ForeColor = ThemePalette.TextPrimary;
            popup.Properties.AppearanceDropDown.Options.UseBackColor = true;
            popup.Properties.AppearanceDropDown.Options.UseForeColor = true;
        }
    }

    public static void StylePrimaryButton(SimpleButton button)
    {
        ApplyLinearButtonStyle(button, ButtonVisualVariant.Primary);
    }

    public static void StyleCheckEdit(CheckEdit check)
    {
        var p = ThemePalette.Current;
        check.Properties.LookAndFeel.UseDefaultLookAndFeel = false;
        check.Properties.LookAndFeel.Style = LookAndFeelStyle.Flat;
        check.Properties.CheckBoxOptions.Style = CheckBoxStyle.Custom;
        check.Properties.ImageOptions.SvgImageChecked = SvgIcons.Get("check-on", p.Primary);
        check.Properties.ImageOptions.SvgImageUnchecked = SvgIcons.Get("check-off", p.Border);
        check.Properties.ImageOptions.SvgImageSize = new Size(17, 17);
        check.Properties.Appearance.ForeColor = p.TextPrimary;
        check.Properties.Appearance.Options.UseForeColor = true;
    }

    public static void StyleSecondaryButton(SimpleButton button)
    {
        ApplyLinearButtonStyle(button, ButtonVisualVariant.Secondary);
    }

    public static void StyleDangerButton(SimpleButton button)
    {
        ApplyLinearButtonStyle(button, ButtonVisualVariant.Danger);
    }

    public static void StyleSoftActiveButton(SimpleButton button)
    {
        ApplyLinearButtonStyle(button, ButtonVisualVariant.SoftActive);
    }

    public static void StyleGrid(GridControl grid, GridView view, bool highlightFocusedRow = true)
    {
        bool alreadyRegistered = RegisteredGrids.Any(x => ReferenceEquals(x.Grid, grid) && ReferenceEquals(x.View, view));
        bool keepSelection = alreadyRegistered
            && highlightFocusedRow
            && view.OptionsSelection.EnableAppearanceFocusedRow
            && view.FocusedRowHandle >= 0;

        grid.LookAndFeel.UseDefaultLookAndFeel = false;
        grid.LookAndFeel.Style = LookAndFeelStyle.Flat;
        grid.BackColor = ThemePalette.Surface;
        view.PaintStyleName = "Flat";

        view.BorderStyle = BorderStyles.NoBorder;
        view.OptionsView.ShowGroupPanel = false;
        view.OptionsView.ShowIndicator = false;
        view.OptionsView.ShowVerticalLines = DefaultBoolean.False;
        view.OptionsView.ShowHorizontalLines = DefaultBoolean.True;
        view.OptionsView.EnableAppearanceEvenRow = false;
        view.OptionsBehavior.Editable = false;
        view.OptionsSelection.EnableAppearanceFocusedCell = false;
        view.OptionsSelection.EnableAppearanceFocusedRow = keepSelection;
        view.FocusRectStyle = DrawFocusRectStyle.None;

        view.RowHeight = ThemeSpacing.GridRowHeight;
        view.ColumnPanelRowHeight = ThemeSpacing.GridHeaderHeight;
        view.UserCellPadding = new Padding(8, 0, 8, 0);

        view.Appearance.HorzLine.BackColor = ThemePalette.Border;
        view.Appearance.HorzLine.Options.UseBackColor = true;

        view.Appearance.HeaderPanel.Font = ThemeTypography.Caption;
        view.Appearance.HeaderPanel.ForeColor = ThemePalette.TextSecondary;
        view.Appearance.HeaderPanel.BackColor = ThemePalette.SurfaceSubtle;
        view.Appearance.HeaderPanel.BorderColor = ThemePalette.Border;
        view.Appearance.HeaderPanel.Options.UseFont = true;
        view.Appearance.HeaderPanel.Options.UseForeColor = true;
        view.Appearance.HeaderPanel.Options.UseBackColor = true;
        view.Appearance.HeaderPanel.Options.UseBorderColor = true;
        view.Appearance.HeaderPanel.TextOptions.HAlignment = HorzAlignment.Near;

        view.Appearance.Row.Font = ThemeTypography.Body;
        view.Appearance.Row.ForeColor = ThemePalette.TextPrimary;
        view.Appearance.Row.BackColor = ThemePalette.Surface;
        view.Appearance.Row.Options.UseFont = true;
        view.Appearance.Row.Options.UseForeColor = true;
        view.Appearance.Row.Options.UseBackColor = true;

        view.Appearance.FocusedRow.BackColor = ThemePalette.Surface;
        view.Appearance.FocusedRow.ForeColor = ThemePalette.TextPrimary;
        view.Appearance.FocusedRow.Options.UseBackColor = true;
        view.Appearance.FocusedRow.Options.UseForeColor = true;

        view.Appearance.HideSelectionRow.BackColor = ThemePalette.Surface;
        view.Appearance.HideSelectionRow.ForeColor = ThemePalette.TextPrimary;
        view.Appearance.HideSelectionRow.Options.UseBackColor = true;
        view.Appearance.HideSelectionRow.Options.UseForeColor = true;

        view.Appearance.Empty.BackColor = ThemePalette.Surface;
        view.Appearance.Empty.Options.UseBackColor = true;

        if (highlightFocusedRow && !alreadyRegistered)
        {
            RegisterGridForDeselect(grid, view);
        }
    }

    private static void RegisterGridForDeselect(GridControl grid, GridView view)
    {
        RegisteredGrids.Add((grid, view));

        if (!_gridDeselectFilterInstalled)
        {
            _gridDeselectFilterInstalled = true;
            Application.AddMessageFilter(new GridDeselectMessageFilter());
        }

        void DeferClear()
        {
            if (grid.IsDisposed) return;
            if (grid.IsHandleCreated)
            {
                grid.BeginInvoke(() => ClearGridSelection(view));
            }
            else
            {
                ClearGridSelection(view);
            }
        }

        grid.DataSourceChanged += (_, _) => DeferClear();
        grid.HandleCreated += (_, _) => DeferClear();
        grid.Disposed += (_, _) => RegisteredGrids.RemoveAll(x => ReferenceEquals(x.Grid, grid));

        view.MouseDown += (_, e) =>
        {
            if (e.Button != MouseButtons.Left) return;

            var hit = view.CalcHitInfo(e.Location);
            if (hit.InRow && hit.RowHandle >= 0)
            {
                ClearOtherGridSelections(grid);
                view.OptionsSelection.EnableAppearanceFocusedRow = true;
                view.FocusedRowHandle = hit.RowHandle;
                view.InvalidateRow(hit.RowHandle);
            }
            else if (!hit.InColumn)
            {
                ClearGridSelection(view);
            }
        };

        view.CustomDrawCell += (_, e) =>
        {
            if (e.Handled || !IsRowSelectedVisual(view, e.RowHandle))
            {
                return;
            }

            FillCellBackground(e);

            var flags = TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;
            flags |= e.Appearance.TextOptions.HAlignment switch
            {
                HorzAlignment.Center => TextFormatFlags.HorizontalCenter,
                HorzAlignment.Far => TextFormatFlags.Right,
                _ => TextFormatFlags.Left
            };

            TextRenderer.DrawText(
                e.Graphics,
                e.DisplayText ?? string.Empty,
                e.Appearance.Font,
                new Rectangle(e.Bounds.X + 2, e.Bounds.Y, Math.Max(4, e.Bounds.Width - 4), e.Bounds.Height),
                e.Appearance.ForeColor,
                flags);

            e.Handled = true;
        };

        ClearGridSelection(view);
    }

    public static bool IsRowSelectedVisual(GridView? view, int rowHandle) =>
        view is not null &&
        view.OptionsSelection.EnableAppearanceFocusedRow &&
        rowHandle >= 0 &&
        rowHandle == view.FocusedRowHandle;

    public static void FillCellBackground(RowCellCustomDrawEventArgs e)
    {
        var view = e.Column?.View as GridView;
        var p = ThemePalette.Current;
        var viewInfo = view?.GetViewInfo() as DevExpress.XtraGrid.Views.Grid.ViewInfo.GridViewInfo;
        var rowInfo = viewInfo?.GetGridRowInfo(e.RowHandle);
        var cellInfo = e.Cell as DevExpress.XtraGrid.Views.Grid.ViewInfo.GridCellInfo;

        Rectangle baseCellRect = cellInfo is not null && cellInfo.Bounds.Width > 0
            ? cellInfo.Bounds
            : e.Bounds;

        Rectangle rowRect = rowInfo is not null && rowInfo.Bounds.Width > 0
            ? rowInfo.Bounds
            : baseCellRect;

        int top = rowRect.Top;
        int bottom = Math.Max(top + 1, rowRect.Bottom - 1);
        int left = e.Column is not null && e.Column.VisibleIndex == 0
            ? Math.Min(rowRect.Left, baseCellRect.Left)
            : baseCellRect.Left;
        int right = view is not null && e.Column is not null && e.Column.VisibleIndex == view.VisibleColumns.Count - 1
            ? Math.Max(rowRect.Right, baseCellRect.Right)
            : baseCellRect.Right + 1;

        var fillRect = Rectangle.FromLTRB(left, top, Math.Max(left + 1, right), bottom);

        if (view is null || !IsRowSelectedVisual(view, e.RowHandle))
        {
            using var surfaceBrush = new SolidBrush(p.Surface);
            e.Graphics.FillRectangle(surfaceBrush, fillRect);
            using var linePen = new Pen(p.Border);
            e.Graphics.DrawLine(linePen, fillRect.Left, bottom, fillRect.Right, bottom);
            return;
        }

        bool isDark = ThemePalette.CurrentMode == AppThemeMode.Dark;
        Color startColor = isDark
            ? BlendColor(p.Surface, p.Primary, 0.22f)
            : BlendColor(p.Surface, p.Primary, 0.16f);
        Color midColor = isDark
            ? BlendColor(p.Surface, p.Primary, 0.07f)
            : BlendColor(p.Surface, p.Primary, 0.05f);
        Color endColor = p.Surface;

        var gradRect = new Rectangle(rowRect.Left, top, Math.Max(4, rowRect.Width), Math.Max(1, bottom - top));
        using (var grad = new LinearGradientBrush(gradRect, startColor, endColor, LinearGradientMode.Horizontal))
        {
            grad.InterpolationColors = new ColorBlend
            {
                Colors = new[] { startColor, midColor, endColor },
                Positions = new[] { 0f, 0.50f, 1f }
            };
            e.Graphics.FillRectangle(grad, fillRect);
        }

        using (var linePen = new Pen(p.Border))
        {
            e.Graphics.DrawLine(linePen, fillRect.Left, bottom, fillRect.Right, bottom);
        }

        if (e.Column is not null && e.Column.VisibleIndex == 0)
        {
            using var barBrush = new SolidBrush(p.Primary);
            e.Graphics.FillRectangle(barBrush, baseCellRect.Left, top, 3, Math.Max(1, bottom - top));
        }
    }

    private static Color BlendColor(Color background, Color foreground, float alpha)
    {
        int r = (int)Math.Round(background.R * (1f - alpha) + foreground.R * alpha);
        int g = (int)Math.Round(background.G * (1f - alpha) + foreground.G * alpha);
        int b = (int)Math.Round(background.B * (1f - alpha) + foreground.B * alpha);
        return Color.FromArgb(Math.Clamp(r, 0, 255), Math.Clamp(g, 0, 255), Math.Clamp(b, 0, 255));
    }

    private static void ClearGridSelection(GridView view)
    {
        if (view.GridControl is null || view.GridControl.IsDisposed)
        {
            return;
        }

        view.OptionsSelection.EnableAppearanceFocusedRow = false;
        view.ClearSelection();
        if (view.FocusedRowHandle != GridControl.InvalidRowHandle)
        {
            view.FocusedRowHandle = GridControl.InvalidRowHandle;
        }
        view.GridControl.Invalidate();
    }

    private static void ClearOtherGridSelections(GridControl activeGrid)
    {
        for (int i = RegisteredGrids.Count - 1; i >= 0; i--)
        {
            var (g, v) = RegisteredGrids[i];
            if (g.IsDisposed)
            {
                RegisteredGrids.RemoveAt(i);
                continue;
            }

            if (!ReferenceEquals(g, activeGrid))
            {
                ClearGridSelection(v);
            }
        }
    }

    private static void ClearAllGridSelections()
    {
        for (int i = RegisteredGrids.Count - 1; i >= 0; i--)
        {
            var (g, v) = RegisteredGrids[i];
            if (g.IsDisposed)
            {
                RegisteredGrids.RemoveAt(i);
                continue;
            }

            ClearGridSelection(v);
        }
    }

    public static void StyleSidebar(AccordionControl accordion)
    {
        var p = ThemePalette.Current;
        accordion.LookAndFeel.UseDefaultLookAndFeel = false;
        accordion.LookAndFeel.Style = LookAndFeelStyle.Flat;
        accordion.Width = ThemeSpacing.SidebarWidth;
        accordion.ViewType = AccordionControlViewType.Standard;
        accordion.AllowItemSelection = true;
        accordion.ShowFilterControl = ShowFilterControl.Never;
        accordion.ScrollBarMode = ScrollBarMode.Auto;
        accordion.BorderStyle = BorderStyles.NoBorder;
        accordion.BackColor = p.SidebarBackground;
        accordion.Appearance.AccordionControl.BackColor = p.SidebarBackground;
        accordion.Appearance.AccordionControl.Options.UseBackColor = true;

        accordion.Appearance.Item.Normal.Font = ThemeTypography.Body;
        accordion.Appearance.Item.Normal.ForeColor = p.SidebarText;
        accordion.Appearance.Item.Normal.BackColor = p.SidebarBackground;
        accordion.Appearance.Item.Normal.Options.UseFont = true;
        accordion.Appearance.Item.Normal.Options.UseForeColor = true;
        accordion.Appearance.Item.Normal.TextOptions.WordWrap = WordWrap.NoWrap;

        accordion.Appearance.Item.Hovered.BackColor = p.SidebarHover;
        accordion.Appearance.Item.Hovered.ForeColor = p.TextPrimary;
        accordion.Appearance.Item.Hovered.Options.UseBackColor = true;
        accordion.Appearance.Item.Hovered.Options.UseForeColor = true;
        accordion.Appearance.Item.Hovered.TextOptions.WordWrap = WordWrap.NoWrap;

        accordion.Appearance.Item.Pressed.BackColor = p.SidebarActiveBack;
        accordion.Appearance.Item.Pressed.ForeColor = p.SidebarActiveFore;
        accordion.Appearance.Item.Pressed.Font = ThemeTypography.BodyStrong;
        accordion.Appearance.Item.Pressed.Options.UseBackColor = true;
        accordion.Appearance.Item.Pressed.Options.UseForeColor = true;
        accordion.Appearance.Item.Pressed.Options.UseFont = true;
        accordion.Appearance.Item.Pressed.TextOptions.WordWrap = WordWrap.NoWrap;

        accordion.Appearance.Group.Normal.Font = ThemeTypography.Caption;
        accordion.Appearance.Group.Normal.ForeColor = p.SidebarMuted;
        accordion.Appearance.Group.Normal.Options.UseFont = true;
        accordion.Appearance.Group.Normal.Options.UseForeColor = true;
    }

    public static void DrawStatusPill(RowCellCustomDrawEventArgs e, string text, Color backColor, Color foreColor)
    {
        FillCellBackground(e);

        int xOffset = 4;
        DrawPill(e.Graphics, e.Bounds.X + xOffset, e.Bounds.Y + (e.Bounds.Height - 22) / 2, e.Bounds.Width - xOffset - 4, 22, text, backColor, foreColor);
        e.Handled = true;
    }

    public static void DrawPill(Graphics g, int x, int y, int maxWidth, int height, string text, Color backColor, Color foreColor)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var textSize = TextRenderer.MeasureText(text, ThemeTypography.Caption);
        int pillWidth = Math.Min(maxWidth, textSize.Width + 16);

        var pillRect = new RectangleF(x, y, pillWidth, height);
        using var path = ModernCardPanel.CreateRoundedPath(pillRect, ThemeSpacing.PillCornerRadius);
        using var pillBrush = new SolidBrush(backColor);
        g.FillPath(pillBrush, path);

        TextRenderer.DrawText(
            g,
            text,
            ThemeTypography.Caption,
            new Rectangle(x, y, pillWidth, height),
            foreColor,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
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

    public static Icon CreateAppIcon()
    {
        using var bmp = new Bitmap(32, 32);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);

            using var path = ModernCardPanel.CreateRoundedPath(new RectangleF(1, 1, 29, 29), 7f);
            using var brush = new SolidBrush(ColorTranslator.FromHtml("#0F766E"));
            g.FillPath(brush, path);

            using var font = new Font("Segoe UI Semibold", 15f, FontStyle.Regular, GraphicsUnit.Pixel);
            TextRenderer.DrawText(
                g,
                "A",
                font,
                new Rectangle(0, 0, 32, 31),
                Color.White,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }

        return Icon.FromHandle(bmp.GetHicon());
    }

    private enum ButtonVisualVariant
    {
        Primary,
        Secondary,
        Danger,
        SoftActive
    }

    private sealed class ButtonVisualState
    {
        public ButtonVisualVariant Variant;
        public bool IsHovered;
        public bool IsPressed;
        public bool Wired;
    }

    private static void ApplyLinearButtonStyle(SimpleButton button, ButtonVisualVariant variant)
    {
        button.LookAndFeel.UseDefaultLookAndFeel = false;
        button.LookAndFeel.Style = LookAndFeelStyle.Flat;
        button.ButtonStyle = BorderStyles.NoBorder;
        button.ShowFocusRectangle = DefaultBoolean.False;
        button.Height = ThemeSpacing.ButtonHeight;
        button.Cursor = Cursors.Hand;
        button.Region = null;

        button.Appearance.Font = ThemeTypography.Button;
        button.Appearance.Options.UseFont = true;

        var state = ButtonStates.GetOrCreateValue(button);
        state.Variant = variant;

        if (!state.Wired)
        {
            state.Wired = true;
            button.MouseEnter += (_, _) => { state.IsHovered = true; button.Invalidate(); };
            button.MouseLeave += (_, _) => { state.IsHovered = false; state.IsPressed = false; button.Invalidate(); };
            button.MouseDown += (_, e) => { if (e.Button == MouseButtons.Left) { state.IsPressed = true; button.Invalidate(); } };
            button.MouseUp += (_, _) => { state.IsPressed = false; button.Invalidate(); };
            button.EnabledChanged += (_, _) => button.Invalidate();
            button.TextChanged += (_, _) => button.Invalidate();
            button.Paint += (_, e) => PaintLinearButton(button, state, e.Graphics);
        }

        button.Invalidate();
    }

    private static void PaintLinearButton(SimpleButton button, ButtonVisualState state, Graphics g)
    {
        if (button.Width <= 2 || button.Height <= 2)
        {
            return;
        }

        var p = ThemePalette.Current;
        bool isDark = ThemePalette.CurrentMode == AppThemeMode.Dark;
        Color outerBg = GetEffectiveParentBackColor(button);

        using (var bgBrush = new SolidBrush(outerBg))
        {
            g.FillRectangle(bgBrush, 0, 0, button.Width, button.Height);
        }

        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;

        Color topColor;
        Color bottomColor;
        Color borderColor;
        Color sheenColor;
        Color textColor;

        if (!button.Enabled)
        {
            topColor = bottomColor = isDark ? ColorTranslator.FromHtml("#20242A") : ColorTranslator.FromHtml("#E2E8F0");
            borderColor = isDark ? ColorTranslator.FromHtml("#2B3038") : ColorTranslator.FromHtml("#CBD5E1");
            sheenColor = Color.Transparent;
            textColor = isDark ? ColorTranslator.FromHtml("#64748B") : ColorTranslator.FromHtml("#94A3B8");
        }
        else
        {
            switch (state.Variant)
            {
                case ButtonVisualVariant.Primary:
                    if (isDark)
                    {
                        (topColor, bottomColor, borderColor, sheenColor) = state.IsPressed
                            ? (ColorTranslator.FromHtml("#0E8075"), ColorTranslator.FromHtml("#0A665E"), ColorTranslator.FromHtml("#149689"), Color.FromArgb(24, 255, 255, 255))
                            : state.IsHovered
                                ? (ColorTranslator.FromHtml("#17A89A"), ColorTranslator.FromHtml("#0F8B80"), ColorTranslator.FromHtml("#2DD4BF"), Color.FromArgb(72, 255, 255, 255))
                                : (ColorTranslator.FromHtml("#149689"), ColorTranslator.FromHtml("#0D7A70"), ColorTranslator.FromHtml("#1BB2A3"), Color.FromArgb(56, 255, 255, 255));
                    }
                    else
                    {
                        (topColor, bottomColor, borderColor, sheenColor) = state.IsPressed
                            ? (ColorTranslator.FromHtml("#0B6E65"), ColorTranslator.FromHtml("#085750"), ColorTranslator.FromHtml("#085750"), Color.FromArgb(24, 255, 255, 255))
                            : state.IsHovered
                                ? (ColorTranslator.FromHtml("#119489"), ColorTranslator.FromHtml("#0D7A70"), ColorTranslator.FromHtml("#0D7A70"), Color.FromArgb(68, 255, 255, 255))
                                : (ColorTranslator.FromHtml("#0F847A"), ColorTranslator.FromHtml("#0B6B63"), ColorTranslator.FromHtml("#0B665E"), Color.FromArgb(56, 255, 255, 255));
                    }
                    textColor = Color.White;
                    break;

                case ButtonVisualVariant.Danger:
                    if (isDark)
                    {
                        Color red = ColorTranslator.FromHtml("#EF4444");
                        (topColor, bottomColor, borderColor, sheenColor, textColor) = state.IsPressed
                            ? (BlendColor(outerBg, red, 0.26f), BlendColor(outerBg, red, 0.22f), Color.FromArgb(150, 248, 113, 113), Color.Transparent, ColorTranslator.FromHtml("#FECACA"))
                            : state.IsHovered
                                ? (BlendColor(outerBg, red, 0.21f), BlendColor(outerBg, red, 0.16f), Color.FromArgb(135, 248, 113, 113), Color.FromArgb(20, 255, 255, 255), ColorTranslator.FromHtml("#FCA5A5"))
                                : (BlendColor(outerBg, red, 0.13f), BlendColor(outerBg, red, 0.09f), Color.FromArgb(86, 239, 68, 68), Color.FromArgb(14, 255, 255, 255), ColorTranslator.FromHtml("#F87171"));
                    }
                    else
                    {
                        (topColor, bottomColor, borderColor, sheenColor, textColor) = state.IsPressed
                            ? (ColorTranslator.FromHtml("#FECACA"), ColorTranslator.FromHtml("#FCA5A5"), ColorTranslator.FromHtml("#F87171"), Color.Transparent, ColorTranslator.FromHtml("#991B1B"))
                            : state.IsHovered
                                ? (ColorTranslator.FromHtml("#FEE2E2"), ColorTranslator.FromHtml("#FECACA"), ColorTranslator.FromHtml("#FCA5A5"), Color.FromArgb(160, 255, 255, 255), ColorTranslator.FromHtml("#B91C1C"))
                                : (ColorTranslator.FromHtml("#FFF5F5"), ColorTranslator.FromHtml("#FEF2F2"), ColorTranslator.FromHtml("#FECACA"), Color.FromArgb(190, 255, 255, 255), ColorTranslator.FromHtml("#DC2626"));
                    }
                    break;

                case ButtonVisualVariant.SoftActive:
                    if (isDark)
                    {
                        (topColor, bottomColor, borderColor, sheenColor, textColor) = state.IsHovered
                            ? (BlendColor(outerBg, p.Primary, 0.24f), BlendColor(outerBg, p.Primary, 0.18f), Color.FromArgb(130, 45, 212, 191), Color.FromArgb(28, 255, 255, 255), ColorTranslator.FromHtml("#5EEAD4"))
                            : (BlendColor(outerBg, p.Primary, 0.17f), BlendColor(outerBg, p.Primary, 0.12f), Color.FromArgb(95, 45, 212, 191), Color.FromArgb(20, 255, 255, 255), ColorTranslator.FromHtml("#2DD4BF"));
                    }
                    else
                    {
                        (topColor, bottomColor, borderColor, sheenColor, textColor) = state.IsHovered
                            ? (ColorTranslator.FromHtml("#CCFBF1"), ColorTranslator.FromHtml("#99F6E4"), ColorTranslator.FromHtml("#2DD4BF"), Color.FromArgb(180, 255, 255, 255), ColorTranslator.FromHtml("#0F766E"))
                            : (ColorTranslator.FromHtml("#F0FDFA"), ColorTranslator.FromHtml("#CCFBF1"), ColorTranslator.FromHtml("#5EEAD4"), Color.FromArgb(200, 255, 255, 255), ColorTranslator.FromHtml("#0F766E"));
                    }
                    break;

                default: // Secondary
                    if (isDark)
                    {
                        (topColor, bottomColor, borderColor, sheenColor, textColor) = state.IsPressed
                            ? (ColorTranslator.FromHtml("#1B1F25"), ColorTranslator.FromHtml("#171A20"), ColorTranslator.FromHtml("#2B313B"), Color.Transparent, ColorTranslator.FromHtml("#E5E7EB"))
                            : state.IsHovered
                                ? (ColorTranslator.FromHtml("#2B3038"), ColorTranslator.FromHtml("#232830"), ColorTranslator.FromHtml("#3E4652"), Color.FromArgb(26, 255, 255, 255), Color.White)
                                : (ColorTranslator.FromHtml("#23272E"), ColorTranslator.FromHtml("#1C2026"), ColorTranslator.FromHtml("#303640"), Color.FromArgb(16, 255, 255, 255), ColorTranslator.FromHtml("#E5E7EB"));
                    }
                    else
                    {
                        (topColor, bottomColor, borderColor, sheenColor, textColor) = state.IsPressed
                            ? (ColorTranslator.FromHtml("#F1F5F9"), ColorTranslator.FromHtml("#E2E8F0"), ColorTranslator.FromHtml("#94A3B8"), Color.Transparent, ColorTranslator.FromHtml("#0F172A"))
                            : state.IsHovered
                                ? (ColorTranslator.FromHtml("#F8FAFC"), ColorTranslator.FromHtml("#F1F5F9"), ColorTranslator.FromHtml("#94A3B8"), Color.FromArgb(230, 255, 255, 255), ColorTranslator.FromHtml("#0F172A"))
                                : (ColorTranslator.FromHtml("#FFFFFF"), ColorTranslator.FromHtml("#F8FAFC"), ColorTranslator.FromHtml("#CBD5E1"), Color.FromArgb(210, 255, 255, 255), ColorTranslator.FromHtml("#1E293B"));
                    }
                    break;
            }
        }

        var rect = new RectangleF(0.5f, 0.5f, button.Width - 1.5f, button.Height - 1.5f);
        float radius = ThemeSpacing.ButtonCornerRadius;

        using (var path = ModernCardPanel.CreateRoundedPath(rect, radius))
        {
            using (var fill = new LinearGradientBrush(
                new RectangleF(0f, 0f, button.Width, button.Height),
                topColor,
                bottomColor,
                LinearGradientMode.Vertical))
            {
                g.FillPath(fill, path);
            }

            if (sheenColor.A > 0)
            {
                var prevClip = g.Clip;
                g.SetClip(path, CombineMode.Intersect);
                using var sheenPen = new Pen(sheenColor, 1f);
                g.DrawLine(sheenPen, rect.Left + 2f, rect.Top + 1f, rect.Right - 2f, rect.Top + 1f);
                g.Clip = prevClip;
            }

            using (var borderPen = new Pen(borderColor, 1f))
            {
                g.DrawPath(borderPen, path);
            }
        }

        int yShift = state.IsPressed ? 1 : 0;
        var svg = button.ImageOptions.SvgImage;
        string text = button.Text ?? string.Empty;
        Font font = ThemeTypography.Button;

        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        using var textBrush = new SolidBrush(textColor);
        using var sf = new StringFormat(StringFormat.GenericTypographic)
        {
            FormatFlags = StringFormatFlags.NoWrap | StringFormatFlags.MeasureTrailingSpaces,
            Trimming = StringTrimming.EllipsisCharacter,
            LineAlignment = StringAlignment.Center
        };

        if (svg is not null)
        {
            Size iconSize = button.ImageOptions.SvgImageSize.Width > 0 && button.ImageOptions.SvgImageSize.Height > 0
                ? button.ImageOptions.SvgImageSize
                : new Size(14, 14);

            using var bmp = SvgBitmap.Create(svg).Render(iconSize, null);
            if (string.IsNullOrEmpty(text))
            {
                int ix = (button.Width - iconSize.Width) / 2;
                int iy = (button.Height - iconSize.Height) / 2 + yShift;
                g.DrawImage(bmp, ix, iy, iconSize.Width, iconSize.Height);
            }
            else
            {
                const float gap = 6f;
                SizeF textSize = g.MeasureString(text, font, int.MaxValue, sf);
                float totalW = iconSize.Width + gap + textSize.Width;
                float startX = Math.Max(9f, (button.Width - totalW) / 2f);
                float iy = (button.Height - iconSize.Height) / 2f + yShift;
                g.DrawImage(bmp, startX, iy, iconSize.Width, iconSize.Height);

                sf.Alignment = StringAlignment.Near;
                var textRect = new RectangleF(
                    startX + iconSize.Width + gap,
                    yShift,
                    Math.Max(10f, button.Width - (startX + iconSize.Width + gap) - 7f),
                    button.Height);
                g.DrawString(text, font, textBrush, textRect, sf);
            }
        }
        else if (!string.IsNullOrEmpty(text))
        {
            sf.Alignment = StringAlignment.Center;
            var textRect = new RectangleF(6f, yShift, Math.Max(10f, button.Width - 12f), button.Height);
            g.DrawString(text, font, textBrush, textRect, sf);
        }
    }

    private static Color GetEffectiveParentBackColor(Control control)
    {
        Control? cursor = control.Parent;
        while (cursor is not null)
        {
            if (cursor is ModernCardPanel)
            {
                return ThemePalette.Surface;
            }

            if (cursor.BackColor != Color.Transparent && cursor.BackColor.A == 255)
            {
                return cursor.BackColor;
            }

            cursor = cursor.Parent;
        }

        return ThemePalette.PageBackground;
    }

    private sealed class GridDeselectMessageFilter : IMessageFilter
    {
        private const int WmLButtonDown = 0x0201;

        public bool PreFilterMessage(ref Message m)
        {
            if (m.Msg != WmLButtonDown || RegisteredGrids.Count == 0)
            {
                return false;
            }

            Control? target = Control.FromHandle(m.HWnd);
            Control? cursor = target;
            while (cursor is not null)
            {
                if (cursor is SimpleButton or ButtonBase)
                {
                    return false;
                }

                if (cursor is GridControl clickedGrid)
                {
                    ClearOtherGridSelections(clickedGrid);
                    return false;
                }

                cursor = cursor.Parent;
            }

            ClearAllGridSelections();
            return false;
        }
    }
}
