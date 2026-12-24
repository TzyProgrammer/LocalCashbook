using Avalonia;
using Avalonia.Media;

namespace LocalCashbook.App.Charts;

/// <param name="Label">What stands below the bar. Most bars have none, because there is not enough room.</param>
/// <param name="Description">The bar in words, shown when the pointer is on it.</param>
/// <param name="Name">What the money went to, for the few bars that stand out.</param>
public sealed record SpendingBar(long Amount, string Label, string Description, string? Name = null, bool IsToday = false);

/// <summary>One bar for each day, week, or month.</summary>
public sealed class SpendingChart : Chart
{
    public static readonly StyledProperty<IReadOnlyList<SpendingBar>> BarsProperty =
        AvaloniaProperty.Register<SpendingChart, IReadOnlyList<SpendingBar>>(nameof(Bars), []);

    private const double WidestBar = 24;
    private const double Rounding = 3;

    private static readonly Thickness Margins = new(0, 16, 0, 38);

    private Rect _plot;

    static SpendingChart() => AffectsRender<SpendingChart>(BarsProperty);

    public IReadOnlyList<SpendingBar> Bars
    {
        get => GetValue(BarsProperty);
        set => SetValue(BarsProperty, value);
    }

    private double Step => _plot.Width / Bars.Count;

    private long Highest => Bars.Max(bar => bar.Amount);

    protected override void Draw(DrawingContext context, int hovered)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (Bars.Count == 0)
        {
            return;
        }

        _plot = DrawAxis(context, 0, Highest, Margins);
        if (hovered >= 0)
        {
            context.FillRectangle(Colors.Hover, new Rect(_plot.Left + (hovered * Step), _plot.Top, Step, _plot.Height));
        }

        var bars = Bars.Select((_, i) => AreaOf(i)).ToList();
        foreach (var bar in bars.Where(bar => bar.Height > 0))
        {
            var rounding = Math.Min(Rounding, Math.Min(bar.Width, bar.Height) / 2);
            context.DrawRectangle(Colors.Expense, null, new RoundedRect(bar, rounding, rounding, 0, 0));
        }

        DrawLabels(context);
        DrawNames(context, bars);
    }

    protected override int FindPart(Point position) =>
        Bars.Count > 0 && position.X >= _plot.Left && position.X < _plot.Right ? (int)((position.X - _plot.Left) / Step) : Nothing;

    protected override (string Text, Point Position) Explain(int part) => (Bars[part].Description, new Point(CenterOf(part), AreaOf(part).Top));

    private double CenterOf(int bar) => _plot.Left + ((bar + 0.5) * Step);

    private Rect AreaOf(int bar)
    {
        var width = Math.Min(WidestBar, Step * 0.57);
        var top = HeightOf(Bars[bar].Amount, 0, Highest, _plot);
        return new Rect(CenterOf(bar) - (width / 2), top, width, _plot.Bottom - top);
    }

    /// <summary>Today comes first. Labels that would run into it, or into each other, are left out.</summary>
    private void DrawLabels(DrawingContext context)
    {
        var taken = new List<Rect>();
        foreach (var (bar, i) in Bars.Select((bar, i) => (bar, i)).Where(one => one.bar.Label.Length > 0).OrderByDescending(one => one.bar.IsToday))
        {
            var label = Write(bar.Label, bar.IsToday ? Colors.Ink : Colors.MutedInk, bar.IsToday ? FontWeight.Bold : FontWeight.Normal);
            var left = Math.Clamp(CenterOf(i) - (label.Width / 2), 0, Bounds.Width - label.Width);
            var area = new Rect(left, _plot.Bottom + 6, label.Width, label.Height);
            if (taken.Any(other => other.Inflate(3).Intersects(area)))
            {
                continue;
            }

            taken.Add(area);
            context.DrawText(label, area.TopLeft);
            if (bar.IsToday)
            {
                var today = Write(DashboardStrings.Today, Colors.MutedInk);
                context.DrawText(today, new Point(Math.Clamp(CenterOf(i) - (today.Width / 2), 0, Bounds.Width - today.Width), area.Bottom + 1));
            }
        }
    }

    /// <summary>Above the bar, or next to its top. A name that fits nowhere is left out.</summary>
    private void DrawNames(DrawingContext context, List<Rect> bars)
    {
        var taken = new List<Rect>(bars);
        foreach (var i in Enumerable.Range(0, Bars.Count).Where(i => Bars[i].Name is not null).OrderByDescending(i => Bars[i].Amount))
        {
            var name = Write(Bars[i].Name!, Colors.Ink);
            Point[] places =
            [
                new(bars[i].Center.X - (name.Width / 2), bars[i].Top - name.Height - 2),
                new(bars[i].Right + 6, bars[i].Top - 2),
                new(bars[i].Left - 6 - name.Width, bars[i].Top - 2),
            ];
            var free = places
                .Select(place => new Rect(place, new Size(name.Width, name.Height)))
                .Where(area => area.Left >= _plot.Left && area.Right <= _plot.Right && area.Top >= 0 && !taken.Any(other => other.Intersects(area)))
                .Take(1);
            foreach (var area in free)
            {
                // The lines of the axis stop where the name is.
                taken.Add(area);
                context.FillRectangle(Colors.Page, area.Inflate(new Thickness(3, 0)));
                context.DrawText(name, area.TopLeft);
            }
        }
    }
}
