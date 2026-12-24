using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Input;
using Avalonia.Media;
using LocalCashbook.Core.Rules;

namespace LocalCashbook.App.Charts;

/// <summary>What all charts share: colours, text, and an explanation of the part that the pointer is on.</summary>
public abstract class Chart : Control
{
    public static readonly StyledProperty<ChartColors> ColorsProperty =
        AvaloniaProperty.Register<Chart, ChartColors>(nameof(Colors), new ChartColors());

    public static readonly StyledProperty<FontFamily> FontFamilyProperty = TextElement.FontFamilyProperty.AddOwner<Chart>();

    protected const int Nothing = -1;

    private const double FontSize = 12;
    private const double Gap = 8;
    private const double Rounding = 4;

    // A chart that is not visible yet has no size at all.
    private const double SmallestSize = 80;

    private static readonly Thickness ExplanationPadding = new(8, 5);

    private int _hovered = Nothing;

    static Chart() => AffectsRender<Chart>(ColorsProperty, FontFamilyProperty);

    public ChartColors Colors
    {
        get => GetValue(ColorsProperty);
        set => SetValue(ColorsProperty, value);
    }

    public FontFamily FontFamily
    {
        get => GetValue(FontFamilyProperty);
        set => SetValue(FontFamilyProperty, value);
    }

    public sealed override void Render(DrawingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        // Without this, the pointer would only be noticed on the lines and bars themselves.
        context.FillRectangle(Brushes.Transparent, new Rect(Bounds.Size));
        if (Bounds.Width >= SmallestSize && Bounds.Height >= SmallestSize)
        {
            Draw(context, _hovered);
            if (_hovered != Nothing)
            {
                DrawExplanation(context, _hovered);
            }
        }
    }

    /// <param name="hovered">The part that the pointer is on, or <see cref="Nothing"/>.</param>
    protected abstract void Draw(DrawingContext context, int hovered);

    /// <returns>The number of the part at this position, or <see cref="Nothing"/>.</returns>
    protected abstract int FindPart(Point position);

    /// <returns>What to say about a part, and the point that it is about.</returns>
    protected abstract (string Text, Point Position) Explain(int part);

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        Hover(FindPart(e.GetPosition(this)));
    }

    protected override void OnPointerExited(PointerEventArgs e)
    {
        base.OnPointerExited(e);
        Hover(Nothing);
    }

    protected FormattedText Write(string text, IBrush brush, FontWeight weight = FontWeight.Normal) => new(
        text,
        CultureInfo.InvariantCulture,
        FlowDirection.LeftToRight,
        new Typeface(FontFamily, FontStyle.Normal, weight),
        FontSize,
        brush);

    /// <summary>Draws lines at round amounts, with the amounts on the left of them.</summary>
    /// <returns>The area next to those amounts.</returns>
    protected Rect DrawAxis(DrawingContext context, long lowest, long highest, Thickness margin)
    {
        ArgumentNullException.ThrowIfNull(context);
        var ticks = Axis.Ticks(lowest, highest).Select(tick => (Amount: tick, Label: Write(AmountText.Abbreviate(tick), Colors.MutedInk))).ToList();
        var plot = new Rect(Bounds.Size).Deflate(margin + new Thickness(ticks.Max(tick => tick.Label.Width) + Gap, 0, 0, 0));
        var line = new Pen(Colors.Rule);
        foreach (var (amount, label) in ticks)
        {
            var y = Math.Round(HeightOf(amount, lowest, highest, plot)) + 0.5;
            context.DrawLine(line, new Point(plot.Left, y), new Point(plot.Right, y));
            context.DrawText(label, new Point(plot.Left - Gap - label.Width, y - (label.Height / 2)));
        }

        return plot;
    }

    protected static double HeightOf(long amount, long lowest, long highest, Rect plot) =>
        plot.Bottom - ((double)(amount - lowest) / Math.Max(highest - lowest, 1) * plot.Height);

    private void Hover(int part)
    {
        if (part == _hovered)
        {
            return;
        }

        _hovered = part;
        InvalidateVisual();
    }

    // Part of the drawing itself. A tooltip is a window of its own, which gets in the way of the pointer.
    private void DrawExplanation(DrawingContext context, int part)
    {
        var (text, position) = Explain(part);
        var words = Write(text, Colors.Page, FontWeight.Medium);
        var size = new Size(words.Width, words.Height).Inflate(ExplanationPadding);
        var left = Math.Clamp(position.X - (size.Width / 2), 0, Math.Max(0, Bounds.Width - size.Width));
        var box = new Rect(new Point(left, Math.Max(0, position.Y - Gap - size.Height)), size);
        context.DrawRectangle(Colors.Ink, null, new RoundedRect(box, Rounding));
        context.DrawText(words, box.Deflate(ExplanationPadding).TopLeft);
    }
}
