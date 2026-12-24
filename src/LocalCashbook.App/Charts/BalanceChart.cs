using Avalonia;
using Avalonia.Media;
using LocalCashbook.Core.Contracts;
using LocalCashbook.Core.Rules;

namespace LocalCashbook.App.Charts;

/// <summary>The money in all wallets together. It moves in steps, because it only changes when something is recorded.</summary>
public sealed class BalanceChart : Chart
{
    public static readonly StyledProperty<IReadOnlyList<BalancePoint>> PointsProperty =
        AvaloniaProperty.Register<BalanceChart, IReadOnlyList<BalancePoint>>(nameof(Points), []);

    public static readonly StyledProperty<DateOnly> LastDayProperty = AvaloniaProperty.Register<BalanceChart, DateOnly>(nameof(LastDay));

    private const double DotRadius = 4.5;

    // Half a dot fits next to the last day.
    private static readonly Thickness Margins = new(0, 12, DotRadius + 1, 24);

    private Rect _plot;

    static BalanceChart() => AffectsRender<BalanceChart>(PointsProperty, LastDayProperty);

    /// <summary>The days on which something changed, starting with the first day of the chart.</summary>
    public IReadOnlyList<BalancePoint> Points
    {
        get => GetValue(PointsProperty);
        set => SetValue(PointsProperty, value);
    }

    public DateOnly LastDay
    {
        get => GetValue(LastDayProperty);
        set => SetValue(LastDayProperty, value);
    }

    private DateOnly FirstDay => Points[0].Date;

    private int LastPart => LastDay.DayNumber - FirstDay.DayNumber;

    private long Lowest => Math.Min(0, Points.Min(point => point.Balance));

    private long Highest => Math.Max(0, Points.Max(point => point.Balance));

    protected override void Draw(DrawingContext context, int hovered)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (Points.Count == 0)
        {
            return;
        }

        _plot = DrawAxis(context, Lowest, Highest, Margins);
        DrawLabels(context);
        context.DrawGeometry(null, new Pen(Colors.Ink, 2, lineJoin: PenLineJoin.Round), CreateLine());
        DrawDot(context, LastPart);
        if (hovered >= 0 && hovered != LastPart)
        {
            var x = Math.Round(LeftOf(hovered)) + 0.5;
            context.DrawLine(new Pen(Colors.Edge), new Point(x, _plot.Top), new Point(x, _plot.Bottom));
            DrawDot(context, hovered);
        }
    }

    protected override int FindPart(Point position) => Points.Count > 0 && position.X >= _plot.Left - DotRadius
        ? Math.Clamp((int)Math.Round((position.X - _plot.Left) / _plot.Width * LastPart), 0, LastPart)
        : Nothing;

    protected override (string Text, Point Position) Explain(int part)
    {
        var date = FirstDay.AddDays(part);
        return (DashboardStrings.Described(DateText.Range(new Period(date, date), LastDay.Year), BalanceOn(part)), new Point(LeftOf(part), TopOf(BalanceOn(part))));
    }

    private double LeftOf(int day) => _plot.Left + ((double)day / Math.Max(LastPart, 1) * _plot.Width);

    private double TopOf(long balance) => HeightOf(balance, Lowest, Highest, _plot);

    private long BalanceOn(int day) => Points.Last(point => point.Date <= FirstDay.AddDays(day)).Balance;

    private StreamGeometry CreateLine()
    {
        var line = new StreamGeometry();
        using var pen = line.Open();
        pen.BeginFigure(new Point(_plot.Left, TopOf(Points[0].Balance)), isFilled: false);
        var height = TopOf(Points[0].Balance);
        foreach (var point in Points)
        {
            var left = LeftOf(point.Date.DayNumber - FirstDay.DayNumber);
            pen.LineTo(new Point(left, height));
            height = TopOf(point.Balance);
            pen.LineTo(new Point(left, height));
        }

        pen.LineTo(new Point(LeftOf(LastPart), height));
        pen.EndFigure(isClosed: false);
        return line;
    }

    private void DrawDot(DrawingContext context, int day) =>
        context.DrawEllipse(Colors.Ink, new Pen(Colors.Page, 2), new Point(LeftOf(day), TopOf(BalanceOn(day))), DotRadius, DotRadius);

    /// <summary>The start of every month, of every second or third month, or only of every year when there are many.</summary>
    private List<(int Day, string Text)> FindLabels()
    {
        var labels = new List<(int Day, string Text)>();
        if (FirstDay.Day != 1)
        {
            labels.Add((0, DateText.DateAndShortMonth(FirstDay)));
        }

        var months = (12 * (LastDay.Year - FirstDay.Year)) + LastDay.Month - FirstDay.Month + 1;
        var interval = months switch { <= 6 => 1, <= 12 => 2, <= 24 => 3, _ => 12 };
        for (var day = FirstDay.Day == 1 ? FirstDay : Period.MonthOf(FirstDay).To.AddDays(1); day <= LastDay; day = day.AddMonths(1))
        {
            if ((day.Month - 1) % interval == 0)
            {
                labels.Add((day.DayNumber - FirstDay.DayNumber, months > 12 && day.Month == 1 ? DateText.Year(day) : DateText.ShortMonth(day)));
            }
        }

        // One name on its own does not tell how long the chart is.
        if (labels.Count == 1)
        {
            labels.Add((LastPart, DateText.DateAndShortMonth(LastDay)));
        }

        return labels;
    }

    private void DrawLabels(DrawingContext context)
    {
        var free = 0.0;
        foreach (var (day, text) in FindLabels())
        {
            var label = Write(text, Colors.MutedInk);
            var left = Math.Min(LeftOf(day), Bounds.Width - label.Width);
            if (left >= free)
            {
                context.DrawText(label, new Point(left, _plot.Bottom + 6));
                free = left + label.Width + 6;
            }
        }
    }
}
