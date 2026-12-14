using AkilliAsistan.Desktop.Theme;
using DevExpress.XtraEditors;

namespace AkilliAsistan.Desktop.Views;

/// <summary>
/// Stitch tasarımına uygun birleşik "Sınavlar ve Ödevler" ekranı:
/// üst yarıda Sınav Takvimi, alt yarıda Ödev Takibi.
/// </summary>
public sealed class ExamsAndAssignmentsView : XtraUserControl
{
    private readonly ExamsView _examsView;
    private readonly AssignmentsView _assignmentsView;
    private readonly TableLayoutPanel _root;
    private readonly LabelControl _examsHeader;
    private readonly LabelControl _assignmentsHeader;

    public event EventHandler? DataChanged;

    public ExamsAndAssignmentsView(ExamsView examsView, AssignmentsView assignmentsView)
    {
        _examsView = examsView;
        _assignmentsView = assignmentsView;

        Dock = DockStyle.Fill;
        Padding = new Padding(ThemeSpacing.OuterMargin, 8, ThemeSpacing.OuterMargin, ThemeSpacing.OuterMargin);

        _examsView.SetEmbeddedMode();
        _examsView.Dock = DockStyle.Fill;
        _examsView.ExamsChanged += (_, _) => DataChanged?.Invoke(this, EventArgs.Empty);

        _assignmentsView.SetEmbeddedMode();
        _assignmentsView.Dock = DockStyle.Fill;
        _assignmentsView.AssignmentsChanged += (_, _) => DataChanged?.Invoke(this, EventArgs.Empty);

        _root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 4,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        _root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        _root.RowStyles.Add(new RowStyle(SizeType.Absolute, 28f));
        _root.RowStyles.Add(new RowStyle(SizeType.Percent, 50f));
        _root.RowStyles.Add(new RowStyle(SizeType.Absolute, 36f));
        _root.RowStyles.Add(new RowStyle(SizeType.Percent, 50f));

        _examsHeader = new LabelControl
        {
            Text = "Sınav Takvimi",
            Dock = DockStyle.Fill,
            AutoSizeMode = LabelAutoSizeMode.None
        };
        _examsHeader.Appearance.Font = ThemeTypography.SectionTitle;
        _examsHeader.Appearance.Options.UseFont = true;
        _examsHeader.Appearance.Options.UseForeColor = true;

        _assignmentsHeader = new LabelControl
        {
            Text = "Ödev Takibi",
            Dock = DockStyle.Fill,
            AutoSizeMode = LabelAutoSizeMode.None,
            Padding = new Padding(0, 8, 0, 0)
        };
        _assignmentsHeader.Appearance.Font = ThemeTypography.SectionTitle;
        _assignmentsHeader.Appearance.Options.UseFont = true;
        _assignmentsHeader.Appearance.Options.UseForeColor = true;

        _root.Controls.Add(_examsHeader, 0, 0);
        _root.Controls.Add(_examsView, 0, 1);
        _root.Controls.Add(_assignmentsHeader, 0, 2);
        _root.Controls.Add(_assignmentsView, 0, 3);

        Controls.Add(_root);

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
        _root.BackColor = p.PageBackground;
        _examsHeader.Appearance.ForeColor = p.TextPrimary;
        _assignmentsHeader.Appearance.ForeColor = p.TextPrimary;
    }

    public async Task RefreshDataAsync()
    {
        await _examsView.RefreshDataAsync();
        await _assignmentsView.RefreshDataAsync();
    }
}
