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
/// Uygulama genelindeki tüm DevExpress bileşenlerine merkezi Açık/Koyu tasarım kurallarını uygular.
/// </summary>
public static class DesignSystem
{
    private static readonly List<(GridControl Grid, GridView View)> RegisteredGrids = new();
    private static bool _gridDeselectFilterInstalled;

    public static void Initialize()
    {
        WindowsFormsSettings.SetDPIAware();
        WindowsFormsSettings.EnableFormSkins();
        WindowsFormsSettings.DefaultFont = ThemeTypography.Body;
        WindowsFormsSettings.DefaultMenuFont = ThemeTypography.Body;
        WindowsFormsSettings.AllowRoundedWindowCorners = DefaultBoolean.True;
        ApplyDevExpressSkin(ThemePalette.CurrentMode);
    }

    public static void ApplyDevExpressSkin(AppThemeMode mode)
    {
        if (mode == AppThemeMode.Dark)
        {
            UserLookAndFeel.Default.SetSkinStyle(SkinStyle.WXI, SkinSvgPalette.WXI.Darkness);
        }
        else
        {
            UserLookAndFeel.Default.SetSkinStyle(SkinStyle.WXI, SkinSvgPalette.WXI.Default);
        }
    }

    public static void StyleForm(XtraForm form)
    {
        form.BackColor = ThemePalette.PageBackground;
        form.Font = ThemeTypography.Body;
    }

    public static void StyleInput(BaseEdit edit)
    {
        edit.Properties.Appearance.Font = ThemeTypography.Body;
        edit.Properties.Appearance.BackColor = ThemePalette.Surface;
        edit.Properties.Appearance.ForeColor = ThemePalette.TextPrimary;
        edit.Properties.Appearance.Options.UseFont = true;
        edit.Properties.Appearance.Options.UseBackColor = true;
        edit.Properties.Appearance.Options.UseForeColor = true;
        edit.Properties.AutoHeight = false;
        edit.Height = ThemeSpacing.ButtonHeight;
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

        button.AppearanceDisabled.BackColor = ThemePalette.Border;
        button.AppearanceDisabled.ForeColor = ThemePalette.TextMuted;
        button.AppearanceDisabled.Options.UseBackColor = true;
        button.AppearanceDisabled.Options.UseForeColor = true;

        ApplyRoundedButtonCorners(button, ThemeSpacing.ButtonCornerRadius, drawBorder: false);
    }

    public static void StyleCheckEdit(CheckEdit check)
    {
        var p = ThemePalette.Current;
        check.Properties.CheckBoxOptions.Style = CheckBoxStyle.Custom;
        check.Properties.ImageOptions.SvgImageChecked = SvgIcons.Get("check-on", p.Primary);
        check.Properties.ImageOptions.SvgImageUnchecked = SvgIcons.Get("check-off", p.Border);
        check.Properties.ImageOptions.SvgImageSize = new Size(17, 17);
        check.Properties.Appearance.ForeColor = p.TextPrimary;
        check.Properties.Appearance.Options.UseForeColor = true;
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

        ApplyRoundedButtonCorners(button, ThemeSpacing.ButtonCornerRadius, drawBorder: true);
    }

    public static void StyleGrid(GridControl grid, GridView view, bool highlightFocusedRow = true)
    {
        bool alreadyRegistered = RegisteredGrids.Any(x => ReferenceEquals(x.Grid, grid) && ReferenceEquals(x.View, view));
        bool keepSelection = alreadyRegistered
            && highlightFocusedRow
            && view.OptionsSelection.EnableAppearanceFocusedRow
            && view.FocusedRowHandle >= 0;

        grid.LookAndFeel.UseDefaultLookAndFeel = true;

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
        accordion.LookAndFeel.SetSkinStyle(
            SkinStyle.WXI,
            ThemePalette.CurrentMode == AppThemeMode.Dark ? SkinSvgPalette.WXI.Darkness : SkinSvgPalette.WXI.Default);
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
        accordion.Appearance.Item.Normal.BackColor = Color.Transparent;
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

    private static void ApplyRoundedButtonCorners(SimpleButton button, int radius, bool drawBorder)
    {
        if (button.Tag as string == "rounded-wired")
        {
            button.Invalidate();
            return;
        }

        button.Tag = "rounded-wired";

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
        UpdateRegion();

        if (drawBorder)
        {
            button.Paint += (_, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                var rect = new RectangleF(1f, 1f, button.Width - 2.5f, button.Height - 2.5f);
                using var path = ModernCardPanel.CreateRoundedPath(rect, radius);
                using var pen = new Pen(ThemePalette.Border, 1f);
                e.Graphics.DrawPath(pen, path);
            };
        }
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
