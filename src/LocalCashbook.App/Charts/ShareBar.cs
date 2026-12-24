using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace LocalCashbook.App.Charts;

/// <summary>A bar in a table, as long as its share of the largest amount.</summary>
public sealed class ShareBar : Control
{
    public static readonly StyledProperty<double> ShareProperty = AvaloniaProperty.Register<ShareBar, double>(nameof(Share));

    public static readonly StyledProperty<IBrush?> FillProperty = AvaloniaProperty.Register<ShareBar, IBrush?>(nameof(Fill));

    private const double Shortest = 2;
    private const double Rounding = 4;

    static ShareBar() => AffectsRender<ShareBar>(ShareProperty, FillProperty);

    /// <summary>Between 0 and 1.</summary>
    public double Share
    {
        get => GetValue(ShareProperty);
        set => SetValue(ShareProperty, value);
    }

    public IBrush? Fill
    {
        get => GetValue(FillProperty);
        set => SetValue(FillProperty, value);
    }

    public override void Render(DrawingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var bar = new Rect(0, 0, Math.Max(Shortest, Bounds.Width * Share), Bounds.Height);
        var rounding = Math.Min(Rounding, bar.Width / 2);
        context.DrawRectangle(Fill, null, new RoundedRect(bar, 0, rounding, rounding, 0));
    }
}
