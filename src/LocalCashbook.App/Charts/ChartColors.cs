using Avalonia.Media;

namespace LocalCashbook.App.Charts;

/// <summary>
/// The colours of a chart. They come as one set, so a chart in a report can be drawn without a window, and always
/// on white paper.
/// </summary>
public sealed class ChartColors
{
    public IBrush Page { get; set; } = Brushes.White;

    public IBrush Ink { get; set; } = Brushes.Black;

    public IBrush MutedInk { get; set; } = Brushes.Black;

    public IBrush Rule { get; set; } = Brushes.Gray;

    public IBrush Edge { get; set; } = Brushes.Gray;

    /// <summary>Behind the part of the chart that the pointer is on.</summary>
    public IBrush Hover { get; set; } = Brushes.Transparent;

    public IBrush Income { get; set; } = Brushes.Blue;

    public IBrush Expense { get; set; } = Brushes.Red;
}
