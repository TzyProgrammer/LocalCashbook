using Avalonia;
using Avalonia.Media;
using LocalCashbook.Core.Contracts;
using LocalCashbook.Core.Rules;

namespace LocalCashbook.App.Charts;

/// <param name="Title">The month with its year, for the explanation of a bar.</param>
/// <param name="Name">What stands below the bars.</param>
/// <param name="ShortName">What stands there when the name does not fit.</param>
public sealed record MonthBars(string Title, string Name, string ShortName, Totals Totals);

/// <summary>Income and expenses of several months, next to each other.</summary>
public sealed class MonthlyChart : Chart
{
    public static readonly StyledProperty<IReadOnlyList<MonthBars>> MonthsProperty =
        AvaloniaProperty.Register<MonthlyChart, IReadOnlyList<MonthBars>>(nameof(Months), []);

    private const double WidestBar = 24;
    private const double WidestGap = 10;
    private const double Rounding = 4;

    private static readonly Thickness Margins = new(0, 24, 0, 24);

    private Rect _plot;

    static MonthlyChart() => AffectsRender<MonthlyChart>(MonthsProperty);

    public IReadOnlyList<MonthBars> Months
    {
        get => GetValue(MonthsProperty);
        set => SetValue(MonthsProperty, value);
    }

    private double Step => _plot.Width / Months.Count;

    private double BarWidth => Math.Min(WidestBar, Step * 0.3);

    private double GapWidth => Math.Min(WidestGap, Step * 0.1);

    private long Highest => Months.Max(month => Math.Max(month.Totals.Income, month.Totals.Expense));

    protected override void Draw(DrawingContext context, int hovered)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (Months.Count == 0)
        {
            return;
        }

        // Few months have room for the amounts themselves, which says more than an axis.
        _plot = new Rect(Bounds.Size).Deflate(Margins);
        var values = WriteValues();
        if (values is null)
        {
            _plot = DrawAxis(context, 0, Highest, Margins);
        }

        for (var part = 0; part < 2 * Months.Count; part++)
        {
            var bar = AreaOf(part);
            var rounding = Math.Min(Rounding, Math.Min(bar.Width, bar.Height) / 2);
            context.DrawRectangle(part % 2 == 0 ? Colors.Income : Colors.Expense, null, new RoundedRect(bar, rounding, rounding, 0, 0));
            if (values?[part] is { } value)
            {
                context.DrawText(value, new Point(bar.Center.X - (value.Width / 2), bar.Top - value.Height - 3));
            }
        }

        var bottom = Math.Round(_plot.Bottom) + 0.5;
        context.DrawLine(new Pen(Colors.Edge), new Point(_plot.Left, bottom), new Point(_plot.Right, bottom));
        DrawNames(context);
    }

    protected override int FindPart(Point position)
    {
        if (Months.Count == 0 || position.X < _plot.Left || position.X >= _plot.Right)
        {
            return Nothing;
        }

        // The left half of a month is its income, and the right half its expenses.
        return (int)((position.X - _plot.Left) / Step * 2);
    }

    protected override (string Text, Point Position) Explain(int part)
    {
        var (title, isIncome) = (Months[part / 2].Title, part % 2 == 0);
        var bar = AreaOf(part);
        return (DashboardStrings.DescribedMonth(title, isIncome, AmountOf(part)), new Point(bar.Center.X, bar.Top));
    }

    private long AmountOf(int part) => part % 2 == 0 ? Months[part / 2].Totals.Income : Months[part / 2].Totals.Expense;

    private Rect AreaOf(int part)
    {
        var center = _plot.Left + (((part / 2) + 0.5) * Step);
        var left = part % 2 == 0 ? center - (GapWidth / 2) - BarWidth : center + (GapWidth / 2);
        var top = HeightOf(AmountOf(part), 0, Highest, _plot);
        return new Rect(left, top, BarWidth, _plot.Bottom - top);
    }

    /// <returns>The amount of every bar, or <see langword="null"/> when they would run into each other.</returns>
    private List<FormattedText>? WriteValues()
    {
        for (var decimals = 2; decimals > 0; decimals--)
        {
            var values = Enumerable.Range(0, 2 * Months.Count).Select(part => Write(AmountText.Millions(AmountOf(part), decimals), Colors.Ink)).ToList();
            if (values.Max(value => value.Width) <= BarWidth + GapWidth - 2)
            {
                return values;
            }
        }

        return null;
    }

    private void DrawNames(DrawingContext context)
    {
        var names = Months.Select(month => Write(month.Name, Colors.MutedInk)).ToList();
        if (names.Max(name => name.Width) > Step - 4)
        {
            names = [.. Months.Select(month => Write(month.ShortName, Colors.MutedInk))];
        }

        // Twelve names do not fit in a narrow chart. The last month always keeps its own.
        var interval = (int)Math.Ceiling((names.Max(name => name.Width) + 4) / Step);
        for (var i = names.Count - 1; i >= 0; i -= interval)
        {
            context.DrawText(names[i], new Point(_plot.Left + ((i + 0.5) * Step) - (names[i].Width / 2), _plot.Bottom + 6));
        }
    }
}
