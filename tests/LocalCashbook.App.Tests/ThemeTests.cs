using Avalonia;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Styling;

namespace LocalCashbook.App.Tests;

public class ThemeTests
{
    /// <summary>The contrast that WCAG 2 asks for normal text (level AA).</summary>
    private const double MinimumContrast = 4.5;

    private static readonly (string Text, string Background)[] Pairs =
    [
        ("Ink", "Page"), ("MutedInk", "Page"), ("Blue", "Page"), ("Red", "Page"),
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

    private static Color ColorOf(string name, string theme)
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
