using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Styling;
using LocalCashbook.Core.Contracts;

namespace LocalCashbook.App.Charts;

/// <summary>
/// Draws a chart without a window. It then finds no colours and no typeface by itself, so it gets both from here,
/// always the ones for white paper.
/// </summary>
internal static class ChartPrinter
{
    /// <summary>As wide as the text on A4 paper, in units of 1/96 inch.</summary>
    private const int Width = 642;

    /// <summary>Sharp enough for a printer.</summary>
    private const int Scale = 3;

    public static ChartImage Print(Chart chart, int height, string title, string summary, string description)
    {
        chart.Colors = Find<ChartColors>("ChartColors");
        chart.FontFamily = Find<FontFamily>("ContentControlThemeFontFamily");

        // Not see-through, because some programs draw dark edges around the letters of a picture that is.
        var paper = new Border { Background = Brushes.White, Child = chart };
        var size = new Size(Width, height);
        paper.Measure(size);
        paper.Arrange(new Rect(size));

        using var picture = new RenderTargetBitmap(new PixelSize(Width * Scale, height * Scale), new Vector(96 * Scale, 96 * Scale));
        picture.Render(paper);
        using var png = new MemoryStream();
        picture.Save(png, new PngBitmapEncoderOptions());
        return new ChartImage(title, summary, description, png.ToArray(), Width, height);
    }

    private static T Find<T>(string name) =>
        Application.Current!.TryGetResource(name, ThemeVariant.Light, out var resource) && resource is T found
            ? found
            : throw new InvalidOperationException($"{name} is missing.");
}
