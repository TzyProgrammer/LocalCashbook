using System.Diagnostics;
using System.Globalization;
using LocalCashbook.Core.Contracts;
using LocalCashbook.Core.Rules;
using LocalCashbook.Core.Storage;
using static LocalCashbook.Core.Tests.OpenLedger;

namespace LocalCashbook.Core.Tests;

/// <summary>
/// The time limits from the requirements, with ten transactions on every day. The very first try also compiles the
/// code, and the tests of the screens may keep the computer busy at the same time. Neither says anything about the
/// application, so what counts is the fastest of a few tries. Nothing else in this project runs in the meantime.
/// </summary>
[Collection<SpeedTests>]
[CollectionDefinition(DisableParallelization = true)]
public class SpeedTests
{
    private const int MostTries = 6;

    private static readonly DateOnly MidMarch = new(2027, 3, 18);

    [Fact]
    public async Task Five_years_are_searched_within_a_second()
    {
        using var ledger = await CreateAsync(MidMarch);
        await FillAsync(ledger, MidMarch, days: 2_000);
        await ExpectWithinAsync(seconds: 1, async () =>
        {
            Assert.Equal(111, (await ledger.Ledger.GetAsync(new LedgerFilter(Period.Everything, Search: "belanja ke-77"))).Rows.Count);
            await ledger.Ledger.GetAsync(new LedgerFilter(Period.MonthOf(MidMarch)));
        });
    }

    [Fact]
    public async Task Five_years_are_added_up_within_a_second()
    {
        using var ledger = await CreateAsync(MidMarch);
        await FillAsync(ledger, MidMarch, days: 2_000);
        await ExpectWithinAsync(seconds: 1, async () =>
        {
            Assert.Equal(2_000, (await ledger.Insights.GetDashboardAsync(new Period(MidMarch.AddDays(-1_999), MidMarch))).Days.Count);
            await ledger.Insights.GetDashboardAsync(Period.MonthOf(MidMarch));
        });
    }

    [Fact]
    public async Task Five_years_are_backed_up_within_a_second()
    {
        using var ledger = await CreateAsync(MidMarch);
        await FillAsync(ledger, MidMarch, days: 2_000);
        await ExpectWithinAsync(
            seconds: 1,
            () =>
            {
                ledger.Vault.Lock();
                return Task.CompletedTask;
            },
            prepareNext: async () =>
            {
                // Without a change, there would be nothing to back up.
                Assert.Equal(UnlockResult.Success, await ledger.Vault.UnlockAsync(Password));
                await ledger.Settings.SaveAsync(new Preferences());
            });
        Assert.Equal(20_000, (await ledger.Backups.ListAsync())[0].Transactions);
    }

    [Fact]
    public async Task A_year_is_exported_within_five_seconds()
    {
        using var folder = new TemporaryFolder();
        using var ledger = await CreateAsync(MidMarch);
        await FillAsync(ledger, new DateOnly(2026, 12, 31), days: 365);
        await ExpectWithinAsync(seconds: 5, async () =>
        {
            var report = await ledger.Reports.GetAsync(Period.YearOf(new DateOnly(2026, 1, 1)));
            Assert.Equal(3_650, report.Lines.Count);
            await ledger.Reports.ExportExcelAsync(report, folder.Data.PathOf("laporan.xlsx"));
        });
    }

    [Fact]
    public async Task The_demo_is_ready_within_a_second() => await ExpectWithinAsync(seconds: 1, async () =>
    {
        using var demo = await DemoStore.OpenAsync(new ManualTime());
    });

    private static async Task ExpectWithinAsync(int seconds, Func<Task> work, Func<Task>? prepareNext = null)
    {
        var (limit, fastest) = (TimeSpan.FromSeconds(seconds), TimeSpan.MaxValue);
        for (var i = 0; i < MostTries && fastest > limit; i++)
        {
            if (i > 0 && prepareNext is not null)
            {
                await prepareNext();
            }

            var watch = Stopwatch.StartNew();
            await work();
            fastest = TimeSpan.FromTicks(Math.Min(fastest.Ticks, watch.Elapsed.Ticks));
        }

        Assert.True(fastest <= limit, $"The fastest of {MostTries} tries took {fastest}.");
    }

    /// <summary>Writes ten expenses on each of the days before and on the last one.</summary>
    private static Task<int> FillAsync(OpenLedger ledger, DateOnly last, int days) => ledger.Vault.ChangeAsync(connection => connection.Execute(
        """
        WITH RECURSIVE n(i) AS (SELECT 0 UNION ALL SELECT i + 1 FROM n WHERE i < 10 * $days - 1)
        INSERT INTO transactions (date, type, amount, wallet_id, category_id, note)
        SELECT date($first, '+' || (i / 10) || ' days'), 'expense', 1000 + i % 90 * 500, 1 + i % 3, 1 + i % 10, 'Belanja ke-' || i
        FROM n
        """,
        ("$days", days),
        ("$first", last.AddDays(1 - days))));
}
