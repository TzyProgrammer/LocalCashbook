using LocalCashbook.Core.Contracts;
using LocalCashbook.Core.Rules;
using Microsoft.Data.Sqlite;

namespace LocalCashbook.Core.Storage;

public sealed class Insights(Vault vault, TimeProvider? time = null) : IInsights
{
    private const int LargestExpenses = 5;

    /// <summary>How many months a single month is shown together with, itself included.</summary>
    private const int MonthsOfTrend = 6;

    private const int MostMonths = 12;

    private const string Change = "CASE type WHEN 'income' THEN amount WHEN 'expense' THEN -amount ELSE 0 END";

    private const string IncomeAndExpense =
        "COALESCE(SUM(CASE type WHEN 'income' THEN amount END), 0), COALESCE(SUM(CASE type WHEN 'expense' THEN amount END), 0)";

    private readonly TimeProvider _time = time ?? TimeProvider.System;

    public Task<Dashboard> GetDashboardAsync(Period period)
    {
        ArgumentNullException.ThrowIfNull(period);
        var today = _time.Today();
        ArgumentOutOfRangeException.ThrowIfGreaterThan(period.From, today, nameof(period));
        return vault.QueryAsync(connection => Read(connection, period, today));
    }

    private static Dashboard Read(SqliteConnection connection, Period period, DateOnly today)
    {
        var passed = period.Until(today);
        var spending = connection.Query(
            """
            SELECT t.date, t.amount, c.name, t.note
            FROM transactions t
            JOIN categories c ON c.id = t.category_id
            WHERE t.deleted_at IS NULL AND t.type = 'expense' AND t.date BETWEEN $from AND $to
            ORDER BY t.date, t.id
            """,
            row => new Spending(row.GetFieldValue<DateOnly>(0), row.GetInt64(1), row.GetString(2), row.GetString(3)),
            Between(passed));

        var earlier = period.Previous(today);
        var before = ReadTotals(connection, earlier);
        var hasBefore = before is not { Income: 0, Expense: 0 };
        var trend = new Period(StartOfTrend(connection, period, passed.To), passed.To);

        return new Dashboard(
            period,
            passed.To,
            ReadTotals(connection, passed),
            hasBefore ? new Comparison(earlier, before) : null,
            [.. spending.GroupBy(one => one.Date).Select(day => new DayTotal(day.Key, day.Sum(one => one.Amount), day.MaxBy(one => one.Amount)!))],
            SumPerCategory(spending, hasBefore ? ReadCategories(connection, earlier) : null),
            [.. spending.OrderByDescending(one => one.Amount).ThenByDescending(one => one.Date).Take(LargestExpenses)],
            ReadWallets(connection, passed.To),
            ReadBalances(connection, trend),
            ReadMonths(connection, trend));
    }

    private static (string, object?)[] Between(Period period) => [("$from", period.From), ("$to", period.To)];

    private static Totals ReadTotals(SqliteConnection connection, Period period) => connection.Query(
        $"SELECT {IncomeAndExpense} FROM transactions WHERE deleted_at IS NULL AND date BETWEEN $from AND $to",
        row => new Totals(row.GetInt64(0), row.GetInt64(1)),
        Between(period)).Single();

    private static Dictionary<string, long> ReadCategories(SqliteConnection connection, Period period) => connection.Query(
        """
        SELECT c.name, SUM(t.amount)
        FROM transactions t
        JOIN categories c ON c.id = t.category_id
        WHERE t.deleted_at IS NULL AND t.type = 'expense' AND t.date BETWEEN $from AND $to
        GROUP BY c.id
        """,
        row => (Name: row.GetString(0), Expense: row.GetInt64(1)),
        Between(period)).ToDictionary(category => category.Name, category => category.Expense);

    private static List<CategoryTotal> SumPerCategory(List<Spending> spending, Dictionary<string, long>? before) =>
    [
        .. spending
            .GroupBy(one => one.Category)
            .Select(category => new CategoryTotal(category.Key, category.Sum(one => one.Amount), before?.GetValueOrDefault(category.Key)))
            .OrderByDescending(category => category.Expense)
            .ThenBy(category => category.Name, StringComparer.Ordinal),
    ];

    private static List<WalletBalance> ReadWallets(SqliteConnection connection, DateOnly lastDay) => connection.Query(
        """
        SELECT w.name, w.opening_balance + COALESCE(SUM(m.change), 0)
        FROM wallets w
        LEFT JOIN (
          SELECT wallet_id, CASE type WHEN 'income' THEN amount ELSE -amount END AS change
          FROM transactions WHERE deleted_at IS NULL AND date <= $to
          UNION ALL
          SELECT to_wallet_id, amount
          FROM transactions WHERE deleted_at IS NULL AND date <= $to AND type = 'transfer'
        ) m ON m.wallet_id = w.id
        GROUP BY w.id
        ORDER BY w.id
        """,
        row => new WalletBalance(row.GetString(0), row.GetInt64(1)),
        ("$to", lastDay));

    /// <summary>A month on its own says little about the trend. Months before the very first transaction say nothing at all.</summary>
    private static DateOnly StartOfTrend(SqliteConnection connection, Period period, DateOnly lastDay)
    {
        var first = connection.Query(
            "SELECT MIN(date) FROM transactions WHERE deleted_at IS NULL AND date <= $to",
            row => row.IsDBNull(0) ? lastDay : row.GetFieldValue<DateOnly>(0),
            ("$to", lastDay)).Single();
        var firstMonth = Period.MonthOf(first).From;
        var start = period.IsMonth ? period.From.AddMonths(1 - MonthsOfTrend) : period.From;
        return start > firstMonth ? start : firstMonth;
    }

    private static List<BalancePoint> ReadBalances(SqliteConnection connection, Period trend)
    {
        var balance = connection.Number(
            $"""
            SELECT (SELECT COALESCE(SUM(opening_balance), 0) FROM wallets) + COALESCE(SUM({Change}), 0)
            FROM transactions WHERE deleted_at IS NULL AND date < $from
            """,
            ("$from", trend.From));
        var changes = connection.Query(
            $"SELECT date, SUM({Change}) FROM transactions WHERE deleted_at IS NULL AND date BETWEEN $from AND $to GROUP BY date ORDER BY date",
            row => (Date: row.GetFieldValue<DateOnly>(0), Change: row.GetInt64(1)),
            Between(trend));

        var points = new List<BalancePoint>();
        if (changes is not [var first, ..] || first.Date > trend.From)
        {
            points.Add(new BalancePoint(trend.From, balance));
        }

        foreach (var (date, change) in changes)
        {
            balance += change;
            points.Add(new BalancePoint(date, balance));
        }

        return points;
    }

    private static List<MonthTotal> ReadMonths(SqliteConnection connection, Period trend)
    {
        var last = Period.MonthOf(trend.To);
        var first = Period.MonthOf(trend.From).From;
        if (first < last.From.AddMonths(1 - MostMonths))
        {
            first = last.From.AddMonths(1 - MostMonths);
        }

        var totals = connection.Query(
            $"""
            SELECT strftime('%Y-%m-01', date) AS month, {IncomeAndExpense}
            FROM transactions WHERE deleted_at IS NULL AND date BETWEEN $from AND $to
            GROUP BY month
            """,
            row => (Month: row.GetFieldValue<DateOnly>(0), Totals: new Totals(row.GetInt64(1), row.GetInt64(2))),
            Between(new Period(first, last.To))).ToDictionary(month => month.Month, month => month.Totals);

        var months = new List<MonthTotal>();
        for (var month = first; month <= last.From; month = month.AddMonths(1))
        {
            months.Add(new MonthTotal(month, totals.GetValueOrDefault(month, new Totals(0, 0))));
        }

        return months;
    }
}
