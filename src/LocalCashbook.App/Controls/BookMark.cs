using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Immutable;

namespace LocalCashbook.App.Controls;

/// <summary>The logo: a small cashbook with one blue and one red line. Its colours never change with the theme.</summary>
public sealed class BookMark : Control
{
    /// <summary>Adds a dark cover, for use on a light background.</summary>
    public static readonly StyledProperty<bool> HasCoverProperty = AvaloniaProperty.Register<BookMark, bool>(nameof(HasCover));

    private static readonly ImmutableSolidColorBrush Navy = new(Color.Parse("#1E2C7A"));
    private static readonly ImmutableSolidColorBrush LightSpine = new(Color.Parse("#8FA1F2"));
    private static readonly ImmutablePen Blue = new(new ImmutableSolidColorBrush(Color.Parse("#2A3FB5")), 2.4, lineCap: PenLineCap.Round);
    private static readonly ImmutablePen Red = new(new ImmutableSolidColorBrush(Color.Parse("#BE1E2D")), 2.4, lineCap: PenLineCap.Round);
    private static readonly ImmutablePen Cover = new(Navy, 1.4);

    static BookMark() => AffectsRender<BookMark>(HasCoverProperty);

    public bool HasCover
    {
        get => GetValue(HasCoverProperty);
        set => SetValue(HasCoverProperty, value);
    }

    public override void Render(DrawingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var page = new Rect(1, 1, 24, 26);
        var spine = new RoundedRect(new Rect(1, 1, HasCover ? 7 : 6, 26), 3, 0, 0, 3);

        using (context.PushTransform(Matrix.CreateScale(Bounds.Width / 26, Bounds.Height / 28)))
        {
            context.DrawRectangle(Brushes.White, HasCover ? Cover : null, page, 3, 3);
            context.DrawRectangle(HasCover ? Navy : LightSpine, null, spine);

            var left = HasCover ? 12 : 11;
            context.DrawLine(Blue, new Point(left, 10), new Point(21, 10));
            context.DrawLine(Red, new Point(left, 17), new Point(21, 17));
        }
    }
}
