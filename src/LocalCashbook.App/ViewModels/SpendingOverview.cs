using LocalCashbook.App.Charts;
using LocalCashbook.Core.Contracts;
using LocalCashbook.Core.Rules;

namespace LocalCashbook.App.ViewModels;

/// <summary>
/// The expenses of a period, cut into days. A longer period is cut into weeks or months instead, because the bars
/// would get too thin.
/// </summary>
/// <param name="Summary">The highest bar in words.</param>
public sealed record SpendingOverview(string Title, string Summary, IReadOnlyList<SpendingBar> Bars)
{
    private const int MostDays = 62;
    private const int MostDaysInWeeks = 366;
    private const int MostDaysWithMonthNames = 2 * 366;
    private const int MostDaysWithLabels = 16;
    private const int DaysBetweenLabels = 5;
    private const int LastEvenLabel = 25;

    public static SpendingOverview Create(Dashboard data, DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(data);
        var period = data.Period;
        return period.Days switch
        {
            <= MostDays => Create(DashboardStrings.PerDay, data, today, day => day, part => LabelOfDay(part.From, period)),
            <= MostDaysInWeeks => Create(DashboardStrings.PerWeek, data, today, EndOfWeek, part => LabelOfWeek(part, period)),
            _ => Create(DashboardStrings.PerMonth, data, today, day => Period.MonthOf(day).To, part => LabelOfMonth(part.From, period)),
        };
    }

    private static SpendingOverview Create(
        string title, Dashboard data, DateOnly today, Func<DateOnly, DateOnly> findEnd, Func<Period, string> writeLabel)
    {
        var parts = Split(data.Period, findEnd).Select(part => (Period: part, Expense: data.Days.Where(day => part.Contains(day.Date)).Sum(day => day.Expense))).ToList();
        var highest = parts.MaxBy(part => part.Expense);
        var names = NameHighestDays(data);
        return new SpendingOverview(
            title,
            highest.Expense == 0 ? string.Empty : DashboardStrings.Highest(Describe(highest.Period, data, isLong: true), highest.Expense),
            [
                .. parts.Select(part => new SpendingBar(
                    part.Expense,
                    part.Period == new Period(today, today) ? DateText.DayNumber(today) : writeLabel(part.Period),
                    Explain(Describe(part.Period, data, isLong: false), part.Period, part.Expense, today),
                    part.Period.Days == 1 ? names.GetValueOrDefault(part.Period.From) : null,
                    part.Period == new Period(today, today))),
            ]);
    }

    private static IEnumerable<Period> Split(Period period, Func<DateOnly, DateOnly> findEnd)
    {
        for (var from = period.From; from <= period.To;)
        {
            var part = new Period(from, period.To).Until(findEnd(from));
            yield return part;
            from = part.To.AddDays(1);
        }
    }

    /// <summary>What made the highest day so high. The second one only gets a name when it stands out as well.</summary>
    private static Dictionary<DateOnly, string> NameHighestDays(Dashboard data)
    {
        var highest = data.Days.OrderByDescending(day => day.Expense).Take(2).ToList();
        return highest.Where(day => 3 * day.Expense >= highest[0].Expense).ToDictionary(day => day.Date, day => day.Largest.Title);
    }

    /// <summary>The year is only left out when the whole period lies in that year.</summary>
    private static string Describe(Period part, Dashboard data, bool isLong)
    {
        var (from, to) = data.Period;
        return isLong && part.Days == 1 ? DateText.DayAndMonth(part.From) : DateText.Range(part, from.Year == to.Year ? to.Year : 0);
    }

    private static string Explain(string when, Period part, long expense, DateOnly today) =>
        part.From > today ? DashboardStrings.NotYet(when)
        : expense == 0 ? DashboardStrings.WithoutSpending(when)
        : DashboardStrings.Described(when, expense);

    private static DateOnly EndOfWeek(DateOnly day) => day.AddDays((7 - (int)day.DayOfWeek) % 7);

    /// <summary>1, 5, 10, and so on up to the last day of the month. Any other period starts with 25 Jan, so the month is known.</summary>
    private static string LabelOfDay(DateOnly day, Period period)
    {
        var isStart = day == period.From || day.Day == 1;
        var isEven = day.Day % DaysBetweenLabels == 0 && day.Day <= LastEvenLabel;
        return !period.IsMonth && isStart ? DateText.DateAndShortMonth(day)
            : isStart || isEven || period.Days <= MostDaysWithLabels || (period.IsMonth && day == period.To) ? DateText.DayNumber(day)
            : string.Empty;
    }

    private static string LabelOfWeek(Period week, Period period) =>
        week.From == period.From || week.From.Day == 1 || week.From.Month != week.To.Month ? DateText.ShortMonth(week.To) : string.Empty;

    /// <summary>2026, Apr, Jul, Okt, 2027, and so on. Many years only have room for the years themselves.</summary>
    private static string LabelOfMonth(DateOnly month, Period period) =>
        month == period.From || month.Month == 1 ? DateText.Year(month)
        : period.Days <= MostDaysWithMonthNames && month.Month % 3 == 1 ? DateText.ShortMonth(month)
        : string.Empty;
}
