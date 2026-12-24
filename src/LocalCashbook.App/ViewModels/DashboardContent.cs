using LocalCashbook.App.Charts;
using LocalCashbook.Core.Contracts;
using LocalCashbook.Core.Rules;

namespace LocalCashbook.App.ViewModels;

/// <param name="Share">The length of the bar, from 0 to 1.</param>
/// <param name="Note">The difference with the period before. Without such a period, the part of all expenses.</param>
public sealed record CategoryRow(string Name, double Share, string Amount, string Note);

public sealed record SpendingRow(string Title, string Date, string Amount);

/// <summary>The figures of one period, written out for the screen.</summary>
public sealed class DashboardContent
{
    private const int MostCategories = 8;
    private const int Five = 5;
    private const int LongestLargeFigure = 10;

    private readonly Dashboard _data;
    private readonly DateOnly _today;

    public DashboardContent(Dashboard data, DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(data);
        (_data, _today) = (data, today);
        Spending = SpendingOverview.Create(data, today);
        Categories = CreateCategories(data);
        Months = [.. data.Months.Select(CreateMonth)];
    }

    public string Income => AmountText.Format(_data.Totals.Income);

    public string Expense => AmountText.Format(_data.Totals.Expense);

    public string Difference => AmountText.Format(_data.Totals.Difference);

    /// <summary>From a hundred million on, the three figures are written a little smaller.</summary>
    public bool HasLongFigures => Math.Max(Income.Length, Math.Max(Expense.Length, Difference.Length)) > LongestLargeFigure;

    public string SavingsRate => _data.Totals.SavingsRate is { } rate ? AmountText.Percent(rate) : DashboardStrings.Unknown;

    public string AveragePerDay => AmountText.Format(_data.AveragePerDay);

    public string Comparison
    {
        get
        {
            var earlier = DateText.Range(_data.Period.Previous(_today), _data.Period.To.Year);
            return _data.Previous is { } previous
                ? DashboardStrings.Compared(earlier, _data.Totals, previous.Totals)
                : DashboardStrings.NothingToCompare(earlier);
        }
    }

    public bool HasSpending => _data.Days.Count > 0;

    public SpendingOverview Spending { get; }

    public string SpendingDescription => DashboardStrings.ChartDescription(Spending.Title, Spending.Summary);

    public string CategorySummary => _data.Categories is [var largest, ..]
        ? DashboardStrings.LargestCategory(largest.Name, (decimal)largest.Expense / _data.Totals.Expense)
        : string.Empty;

    /// <summary>Dibanding Feb, Dibanding 2026, or Bagian when there is nothing to compare with.</summary>
    public string CategoryNoteHeader => _data switch
    {
        { Previous: null } => DashboardStrings.Share,
        { Period.IsMonth: true } => DashboardStrings.ComparedTo(DateText.ShortMonth(_data.Period.From.AddMonths(-1))),
        { Period.IsYear: true } => DashboardStrings.ComparedTo(DateText.Year(_data.Period.From.AddYears(-1))),
        _ => DashboardStrings.Changed,
    };

    public IReadOnlyList<CategoryRow> Categories { get; }

    public string BalanceTitle => DashboardStrings.Balance(_data.Balance);

    public string BalanceSummary
    {
        get
        {
            var wallets = string.Join(", ", _data.Wallets.Select(wallet => $"{wallet.Name} {AmountText.Format(wallet.Balance)}"));
            return LastDay == _today ? wallets : DashboardStrings.BalanceOn(LastDay, wallets);
        }
    }

    public string BalanceDescription => DashboardStrings.ChartDescription(BalanceTitle, BalanceSummary);

    public IReadOnlyList<BalancePoint> Balances => _data.Balances;

    public DateOnly LastDay => _data.LastDay;

    public IReadOnlyList<MonthBars> Months { get; }

    /// <summary>Explains the star behind the month that is not over yet.</summary>
    public string MonthsNote => _data.Months.Any(IsRunning) ? DashboardStrings.UntilToday(_today) : string.Empty;

    public string MonthsDescription => DashboardStrings.ChartDescription(DashboardStrings.Months, string.Join(". ", Months.Select(month =>
        $"{DashboardStrings.DescribedMonth(month.Title, isIncome: true, month.Totals.Income)}, {DashboardStrings.DescribedMonth(month.Title, isIncome: false, month.Totals.Expense)}")));

    public string LargestTitle => _data.Largest.Count == Five ? DashboardStrings.FiveLargest : DashboardStrings.Largest;

    public IReadOnlyList<SpendingRow> Largest =>
    [
        .. _data.Largest.Select(one => new SpendingRow(
            one.Title,
            WriteDate(one.Date),
            AmountText.Format(one.Amount))),
    ];

    /// <summary>Kam 18 in a month, 18 Mar in a year, and 18 Mar 27 when the period is about more than one year.</summary>
    private string WriteDate(DateOnly date) => _data.Period switch
    {
        { IsMonth: true } => DateText.Day(date),
        var (from, to) when from.Year == to.Year => DateText.DateAndShortMonth(date),
        _ => DateText.Compact(date),
    };

    /// <summary>The small ones at the end are taken together, so the table does not get longer than the chart next to it.</summary>
    private static List<CategoryRow> CreateCategories(Dashboard data)
    {
        var categories = data.Categories;
        var shown = categories.Count <= MostCategories ? categories.Count : MostCategories - 1;
        var others = categories.Skip(shown).Sum(category => category.Expense);
        var longest = Math.Max(others, categories is [var largest, ..] ? largest.Expense : 0);
        var rows = categories.Take(shown).Select(category => CreateRow(category.Name, category.Expense, DescribeChange(category))).ToList();
        if (others > 0)
        {
            rows.Add(CreateRow(DashboardStrings.OtherCategories(categories.Count - shown), others, change: string.Empty));
        }

        return rows;

        CategoryRow CreateRow(string name, long expense, string change) => new(
            name,
            (double)expense / longest,
            AmountText.Format(expense),
            data.Previous is null ? AmountText.Percent((decimal)expense / data.Totals.Expense) : change);
    }

    private static string DescribeChange(CategoryTotal category) => (category.Expense - category.Before) switch
    {
        null => string.Empty,
        _ when category.Before == 0 => DashboardStrings.New,
        0 => DashboardStrings.Same,
        > 0 and var more => DashboardStrings.MoreThanBefore(more),
        < 0 and var less => DashboardStrings.LessThanBefore(-less),
    };

    private MonthBars CreateMonth(MonthTotal month)
    {
        var star = IsRunning(month) ? "*" : string.Empty;
        return new MonthBars(DateText.Month(month.Month), DateText.MonthName(month.Month) + star, DateText.ShortMonth(month.Month) + star, month.Totals);
    }

    private bool IsRunning(MonthTotal month) => Period.MonthOf(month.Month) is var days && days.Contains(_today) && days.To > _today;
}
