using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.VisualTree;
using LocalCashbook.App.Charts;
using LocalCashbook.App.Views;
using LocalCashbook.Core.Storage;
using static LocalCashbook.App.Tests.LedgerSteps;

namespace LocalCashbook.App.Tests;

public class ThemeTests
{
    /// <summary>The contrast that WCAG 2 asks for normal text (level AA).</summary>
    private const double MinimumContrast = 4.5;

    private static readonly (string Text, string Background)[] Pairs =
    [
        ("Ink", "Page"), ("MutedInk", "Page"), ("Blue", "Page"), ("Red", "Page"), ("Green", "Page"),
        ("Ink", "Selection"), ("MutedInk", "Selection"), ("Blue", "Selection"), ("Red", "Selection"),
        ("Ink", "Hover"), ("MutedInk", "Hover"), ("Blue", "Hover"), ("Red", "Hover"),
        ("Ink", "Highlight"), ("Blue", "Highlight"), ("Red", "Highlight"), ("HighlightInk", "Highlight"), ("HighlightMutedInk", "Highlight"),
        ("SpineText", "Spine"), ("#FFFFFF", "Spine"), ("#FFFFFF", "SpineStep"),
        ("#FFFFFF", "Primary"), ("#FFFFFF", "PrimaryHover"), ("Page", "MutedInk"),
        ("Ink", "Desk"), ("MutedInk", "Desk"),

        // Charts: the explanation of a bar, and the bars themselves.
        ("Page", "Ink"), ("BlueFill", "Page"), ("RedFill", "Page"), ("BlueFill", "Hover"), ("RedFill", "Hover"),
    ];

    [AvaloniaTheory]
    [InlineData("Light")]
    [InlineData("Dark")]
    public void Every_text_can_be_read_in_both_themes(string theme)
    {
        foreach (var (text, background) in Pairs)
        {
            var contrast = Contrast(ColorOf(text, theme), ColorOf(background, theme));
            Assert.True(contrast >= MinimumContrast, $"{text} on {background} in {theme}: {contrast:0.00}");
        }
    }

    [AvaloniaFact]
    public async Task The_chosen_theme_is_also_there_before_the_ledger_is_opened()
    {
        DataFolder? folder = null;
        using var app = await RunningApp.StartUnlockedAsync(today: new DateOnly(2027, 3, 18), prepare: prepared => folder = prepared);
        app.Open("Pengaturan");
        await app.WaitForAsync(() => app.FindAll<RadioButton>("Karbon").Count == 1);
        Assert.Equal((ThemeVariant.Light, true), (app.Window.ActualThemeVariant, app.Find<RadioButton>("Kertas").IsChecked));
        app.Find<RadioButton>("Karbon").Focus();
        app.Press(Key.Space);
        Assert.Equal((ThemeVariant.Dark, false), (app.Window.ActualThemeVariant, app.Find<RadioButton>("Kertas").IsChecked));
        app.Photograph("8-pengaturan-karbon");

        app.Press(Key.L, RawInputModifiers.Control);
        Assert.Equal(ThemeVariant.Dark, app.Window.ActualThemeVariant);
        app.Photograph("5-terkunci-karbon");
        Assert.Equal(Theme.Dark, new Appearance(folder!).Theme);

        // Whatever the operating system uses, and no surprises from a file that something else has written.
        app.Services.Appearance.Choose(Theme.System);
        Assert.Equal((ThemeVariant.Default, Theme.System), (app.Window.RequestedThemeVariant, new Appearance(folder!).Theme));
        await File.WriteAllTextAsync(Path.Combine(folder!.Path, "theme.txt"), "7", TestContext.Current.CancellationToken);
        Assert.Equal(Theme.Light, new Appearance(folder).Theme);
    }

    /// <summary>However often somebody goes back and forth, the screen always has the colours that were chosen last.</summary>
    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Every_click_on_a_theme_counts(bool withKeyboard)
    {
        using var app = await RunningApp.StartUnlockedAsync(today: new DateOnly(2027, 3, 18));
        app.Open("Pengaturan");
        await app.WaitForAsync(() => app.FindAll<RadioButton>("Karbon").Count == 1);
        (string Name, ThemeVariant Variant)[] themes = [("Kertas", ThemeVariant.Light), ("Karbon", ThemeVariant.Dark), ("Ikuti sistem", ThemeVariant.Default)];
        foreach (var next in (int[])[1, 0, 1, 0, 1, 2, 0, 1, 2, 0, 2, 1, 0, 2, 1, 2, 1])
        {
            var button = app.Find<RadioButton>(themes[next].Name);
            if (withKeyboard)
            {
                button.Focus();
                app.Press(Key.Space);
            }
            else
            {
                app.Click(button);
            }

            Assert.Equal(themes[next].Variant, app.Window.RequestedThemeVariant);
            Assert.Equal([themes[next].Name], themes.Select(theme => theme.Name).Where(name => app.Find<RadioButton>(name).IsChecked == true));
        }
    }

    /// <summary>What is going to be printed has the colours of paper, also when the screen is dark.</summary>
    [AvaloniaFact]
    public async Task Paper_stays_white_in_the_dark()
    {
        using var app = await RunningApp.StartUnlockedAsync(today: new DateOnly(2027, 3, 18));
        await RecordAsync(app, 6, "Makan", "Bakso", wallet: 3, 20_000);
        app.Services.Appearance.Choose(Theme.Dark);
        app.Open("Laporan");
        await app.WaitForAsync(() => app.VisibleTexts.Contains("Laporan keuangan Maret 2027"));
        app.Photograph("6-laporan-pdf-karbon");
        var inside = app.Window.GetVisualDescendants().OfType<ReportPageView>().First().GetVisualDescendants().ToList();
        var paper = inside.OfType<Border>().First(border => border.Classes.Contains("paper"));
        Assert.Equal((ColorOf("Page", "Light"), ColorOf("Ink", "Light")), (ColorOf(paper.Background), ColorOf(TextElement.GetForeground(paper))));
        var charts = inside.OfType<Chart>().ToList();
        Assert.NotEmpty(charts);
        Assert.All(charts, chart => Assert.Equal(ColorOf("RedFill", "Light"), ColorOf(chart.Colors.Expense)));
    }

    internal static Color ColorOf(IBrush? brush) => Assert.IsType<ISolidColorBrush>(brush, exactMatch: false).Color;

    internal static Color ColorOf(string name, string theme = "Light")
    {
        if (name.StartsWith('#'))
        {
            return Color.Parse(name);
        }

        var variant = theme == "Dark" ? ThemeVariant.Dark : ThemeVariant.Light;
        Assert.True(Application.Current!.TryGetResource(name, variant, out var brush), $"{name} is missing.");
        return Assert.IsType<SolidColorBrush>(brush).Color;
    }

    private static double Contrast(Color a, Color b)
    {
        var (light, dark) = (Math.Max(Luminance(a), Luminance(b)), Math.Min(Luminance(a), Luminance(b)));
        return (light + 0.05) / (dark + 0.05);
    }

    private static double Luminance(Color color)
    {
        return (0.2126 * Linear(color.R)) + (0.7152 * Linear(color.G)) + (0.0722 * Linear(color.B));

        static double Linear(byte channel)
        {
            var value = channel / 255.0;
            return value <= 0.04045 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);
        }
    }
}
