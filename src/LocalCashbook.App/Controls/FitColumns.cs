using Avalonia;
using Avalonia.Controls;

namespace LocalCashbook.App.Controls;

/// <summary>Columns of equal width. When they would get too narrow, the last ones move to the next row.</summary>
public sealed class FitColumns : Panel
{
    public static readonly StyledProperty<double> MinColumnWidthProperty =
        AvaloniaProperty.Register<FitColumns, double>(nameof(MinColumnWidth), 300);

    public static readonly StyledProperty<double> ColumnSpacingProperty =
        AvaloniaProperty.Register<FitColumns, double>(nameof(ColumnSpacing), 36);

    public static readonly StyledProperty<double> RowSpacingProperty =
        AvaloniaProperty.Register<FitColumns, double>(nameof(RowSpacing), 28);

    static FitColumns() => AffectsMeasure<FitColumns>(MinColumnWidthProperty, ColumnSpacingProperty, RowSpacingProperty);

    public double MinColumnWidth
    {
        get => GetValue(MinColumnWidthProperty);
        set => SetValue(MinColumnWidthProperty, value);
    }

    public double ColumnSpacing
    {
        get => GetValue(ColumnSpacingProperty);
        set => SetValue(ColumnSpacingProperty, value);
    }

    public double RowSpacing
    {
        get => GetValue(RowSpacingProperty);
        set => SetValue(RowSpacingProperty, value);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var (_, width) = Divide(availableSize.Width);
        foreach (var child in Children)
        {
            child.Measure(new Size(width, double.PositiveInfinity));
        }

        return new Size(availableSize.Width, Place(availableSize.Width, (_, _) => { }));
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        Place(finalSize.Width, (child, area) => child.Arrange(area));
        return finalSize;
    }

    private (int Count, double Width) Divide(double width)
    {
        var fitting = (int)((width + ColumnSpacing) / (MinColumnWidth + ColumnSpacing));
        var count = Math.Clamp(fitting, 1, Math.Max(1, Children.Count));
        return (count, Math.Max(0, (width - ((count - 1) * ColumnSpacing)) / count));
    }

    /// <returns>The height of all rows together.</returns>
    private double Place(double totalWidth, Action<Control, Rect> place)
    {
        var (count, width) = Divide(totalWidth);
        var top = 0.0;
        foreach (var row in Children.Chunk(count))
        {
            var height = row.Max(child => child.DesiredSize.Height);
            for (var i = 0; i < row.Length; i++)
            {
                place(row[i], new Rect(i * (width + ColumnSpacing), top, width, height));
            }

            top += height + RowSpacing;
        }

        return Math.Max(0, top - RowSpacing);
    }
}
