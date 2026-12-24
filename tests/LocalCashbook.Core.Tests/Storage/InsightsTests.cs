using System.Diagnostics;
using LocalCashbook.Core.Contracts;
using LocalCashbook.Core.Storage;
using static LocalCashbook.Core.Tests.OpenLedger;

namespace LocalCashbook.Core.Tests.Storage;

public class InsightsTests
{
    private static readonly DateOnly MidMarch = new(2027, 3, 18);

    [Fact]
    public async Task The_worked_example_gives_the_figures_from_the_requirements()
    {
        using var ledger = await CreateAsync(today: Day(6));
        await ledger.AddExampleAsync();

        var dashboard = await ledger.Insights.GetDashboardAsync(January);
        Assert.Equal(new Totals(5_000_000, 1_296_000), dashboard.Totals);
        Assert.Equal(3_704_000, dashboard.Totals.Difference);
        Assert.Equal(0.7408m, dashboard.Totals.SavingsRate);
        Assert.Equal(216_000, dashboard.AveragePerDay);
        Assert.Equal(5_904_000, dashboard.Balance);
        Assert.Equal([new("Bank", 5_499_000), new("E-wallet", 255_000), new("Tunai", 150_000)], dashboard.Wallets);

        Assert.Equal([1_000, 45_000, 1_200_000, 50_000], dashboard.Days.Select(day => day.Expense));
        Assert.Equal("Sewa kamar", dashboard.Days[2].Largest.Note);
        Assert.Equal(["Tempat tinggal", "Transportasi", "Makan", "Biaya admin"], dashboard.Categories.Select(category => category.Name));
        Assert.Equal(["Sewa kamar", "Bensin", "Nasi padang", "Biaya transfer"], dashboard.Largest.Select(one => one.Note));

        // There is no month before the first one, so there is nothing to compare with.
        Assert.Null(dashboard.Previous);
        Assert.All(dashboard.Categories, category => Assert.Null(category.Before));
        Assert.Equal([new(Day(1), 7_200_000), new(Day(2), 7_199_000), new(Day(3), 7_154_000), new(Day(5), 5_954_000), new(Day(6), 5_904_000)], dashboard.Balances);
        Assert.Equal([new(Day(1), dashboard.Totals)], dashboard.Months);
    }

    [Fact]
    public async Task A_running_month_is_compared_with_the_same_days_of_the_month_before()
    {
        using var ledger = await CreateAsync(MidMarch);
        await SpendAsync(ledger, new(2027, 2, 10), "Makan", 20_000);
        await SpendAsync(ledger, new(2027, 2, 12), "Sosial", 150_000);
        await SpendAsync(ledger, new(2027, 2, 19), "Makan", 999_000);
        await SpendAsync(ledger, new(2027, 3, 4), "Makan", 25_000);
        await SpendAsync(ledger, new(2027, 3, 4), "Belanja", 40_000);

        var march = await ledger.Insights.GetDashboardAsync(Period.MonthOf(MidMarch));
        Assert.Equal((Period.MonthOf(MidMarch), MidMarch), (march.Period, march.LastDay));
        Assert.Equal(new Comparison(new(new(2027, 2, 1), new(2027, 2, 18)), new(0, 170_000)), march.Previous);
        Assert.Equal([new("Belanja", 40_000, 0), new("Makan", 25_000, 20_000)], march.Categories);
        Assert.Equal(3_611, march.AveragePerDay);
        Assert.Null(march.Totals.SavingsRate);

        // February is over, so all of it counts. Nothing was recorded in January.
        var february = await ledger.Insights.GetDashboardAsync(Period.MonthOf(new(2027, 2, 1)));
        Assert.Equal((new DateOnly(2027, 2, 28), 1_169_000, null), (february.LastDay, february.Totals.Expense, february.Previous));
        Assert.Equal(1_031_000, february.Balance);
    }

    [Fact]
    public async Task The_trend_starts_with_the_first_transaction_and_shows_six_months_at_most()
    {
        using var ledger = await CreateAsync(MidMarch);
        await SpendAsync(ledger, new(2027, 1, 10), "Makan", 100_000);
        await SpendAsync(ledger, new(2027, 3, 5), "Makan", 50_000);

        var march = await ledger.Insights.GetDashboardAsync(Period.MonthOf(MidMarch));
        Assert.Equal([100_000, 0, 50_000], march.Months.Select(month => month.Totals.Expense));
        Assert.Equal([new(new(2027, 1, 1), 2_200_000), new(new(2027, 1, 10), 2_100_000), new(new(2027, 3, 5), 2_050_000)], march.Balances);

        await SpendAsync(ledger, new(2026, 5, 5), "Makan", 10_000);
        march = await ledger.Insights.GetDashboardAsync(Period.MonthOf(MidMarch));
        Assert.Equal(new DateOnly(2026, 10, 1), march.Months[0].Month);
        Assert.Equal(6, march.Months.Count);
        Assert.Equal(new(new(2026, 10, 1), 2_190_000), march.Balances[0]);
    }

    [Fact]
    public async Task A_year_and_any_other_stretch_have_their_own_trend()
    {
        using var ledger = await CreateAsync(MidMarch);
        await SpendAsync(ledger, new(2026, 3, 18), "Makan", 30_000);
        await SpendAsync(ledger, new(2026, 3, 19), "Makan", 40_000);
        await SpendAsync(ledger, new(2027, 2, 27), "Makan", 50_000);
        await SpendAsync(ledger, new(2027, 3, 2), "Makan", 60_000);

        var year = await ledger.Insights.GetDashboardAsync(Period.YearOf(MidMarch));
        Assert.Equal((MidMarch, 110_000, 30_000), (year.LastDay, year.Totals.Expense, year.Previous?.Totals.Expense));
        Assert.Equal([0, 50_000, 60_000], year.Months.Select(month => month.Totals.Expense));
        Assert.Equal(2_130_000, year.Balances[0].Balance);

        // Months are always complete calendar months, also when the stretch starts in the middle of one.
        var stretch = await ledger.Insights.GetDashboardAsync(new Period(new(2027, 3, 1), new(2027, 3, 3)));
        Assert.Equal((60_000, 50_000), (stretch.Totals.Expense, stretch.Previous?.Totals.Expense));
        Assert.Equal(new Period(new(2027, 2, 26), new(2027, 2, 28)), stretch.Previous?.Period);

        var longStretch = await ledger.Insights.GetDashboardAsync(new Period(new(2025, 1, 1), MidMarch));
        Assert.Equal((12, new DateOnly(2026, 4, 1)), (longStretch.Months.Count, longStretch.Months[0].Month));
    }

    [Fact]
    public async Task An_empty_ledger_only_has_its_opening_balances()
    {
        using var ledger = await CreateAsync();
        var dashboard = await ledger.Insights.GetDashboardAsync(January);

        Assert.Equal((new Totals(0, 0), 0, 2_200_000), (dashboard.Totals, dashboard.AveragePerDay, dashboard.Balance));
        Assert.Empty(dashboard.Days);
        Assert.Empty(dashboard.Categories);
        Assert.Empty(dashboard.Largest);
        Assert.Equal([new(Day(1), 2_200_000)], dashboard.Balances);
        Assert.Equal([new(Day(1), new(0, 0))], dashboard.Months);
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => ledger.Insights.GetDashboardAsync(Period.MonthOf(new(2027, 2, 1))));
    }

    [Fact]
    public async Task What_is_in_the_trash_does_not_count()
    {
        using var ledger = await CreateAsync();
        await ledger.AddExampleAsync();
        var transfer = await ledger.TransferAsync(7, 100_000, Bank, Cash, fee: 2_500);
        await ledger.Ledger.DeleteAsync(transfer.Id);

        var dashboard = await ledger.Insights.GetDashboardAsync(January);
        Assert.Equal((1_296_000, 5_904_000, 5_904_000), (dashboard.Totals.Expense, dashboard.Balance, dashboard.Balances[^1].Balance));
        Assert.Equal(4, dashboard.Days.Count);
    }

    [Fact]
    public async Task Five_years_of_transactions_are_added_up_within_a_second()
    {
        using var ledger = await CreateAsync(MidMarch);
        await ledger.Vault.ChangeAsync(c => c.Execute(
            """
            WITH RECURSIVE n(i) AS (SELECT 0 UNION ALL SELECT i + 1 FROM n WHERE i < 19999)
            INSERT INTO transactions (date, type, amount, wallet_id, category_id, note)
            SELECT date('2021-09-25', '+' || (i / 10) || ' days'), 'expense', 1000 + i % 90 * 500, 1 + i % 3, 1 + i % 10, 'Belanja ke-' || i
            FROM n
            """));

        var watch = Stopwatch.StartNew();
        var everything = await ledger.Insights.GetDashboardAsync(new Period(new(2021, 9, 25), MidMarch));
        Assert.Equal(20_000, everything.Days.Count * 10);
        await ledger.Insights.GetDashboardAsync(Period.MonthOf(MidMarch));
        Assert.True(watch.Elapsed < TimeSpan.FromSeconds(1), $"It took {watch.Elapsed}.");
    }

    private static Task<Entry> SpendAsync(OpenLedger ledger, DateOnly date, string category, long amount) =>
        ledger.AddAsync(new NewEntry(date, EntryType.Expense, amount, Cash, ledger.Category(category), category));
}
