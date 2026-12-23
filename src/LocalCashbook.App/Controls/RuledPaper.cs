using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace LocalCashbook.App.Controls;

/// <summary>The empty lines below the last transaction, like the rest of a page in a real cashbook.</summary>
public sealed class RuledPaper : Control
{
    public static readonly StyledProperty<IBrush?> LineProperty = AvaloniaProperty.Register<RuledPaper, IBrush?>(nameof(Line));

    public static readonly StyledProperty<double> LineHeightProperty = AvaloniaProperty.Register<RuledPaper, double>(nameof(LineHeight), 38);

    static RuledPaper() => AffectsRender<RuledPaper>(LineProperty, LineHeightProperty);

    public IBrush? Line
    {
        get => GetValue(LineProperty);
        set => SetValue(LineProperty, value);
    }

    public double LineHeight
    {
        get => GetValue(LineHeightProperty);
        set => SetValue(LineHeightProperty, value);
    }

    public override void Render(DrawingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (Line is not { } line)
        {
            return;
        }

        for (var bottom = LineHeight; bottom <= Bounds.Height; bottom += LineHeight)
        {
            context.FillRectangle(line, new Rect(0, bottom - 1, Bounds.Width, 1));
        }
    }
}
