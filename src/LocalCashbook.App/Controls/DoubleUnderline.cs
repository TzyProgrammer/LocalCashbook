using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Layout;
using Avalonia.Media;

namespace LocalCashbook.App.Controls;

/// <summary>
/// Draws two thin lines under a total, the way bookkeepers close a column. The lines sit below the text and take
/// no space of their own, so the total stays level with its label.
/// </summary>
public sealed class DoubleUnderline : Decorator
{
    private const double Gap = 2;
    private const double Line = 1;

    static DoubleUnderline() => VerticalAlignmentProperty.OverrideDefaultValue<DoubleUnderline>(VerticalAlignment.Center);

    public override void Render(DrawingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (Child is { } child && TextElement.GetForeground(this) is { } brush)
        {
            var first = new Rect(child.Bounds.X, child.Bounds.Bottom + Gap, child.Bounds.Width, Line);
            context.FillRectangle(brush, first);
            context.FillRectangle(brush, first.Translate(new Vector(0, 2 * Line)));
        }
    }
}
