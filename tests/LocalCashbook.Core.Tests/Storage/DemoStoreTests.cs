using LocalCashbook.Core.Contracts;
using LocalCashbook.Core.Rules;
using LocalCashbook.Core.Storage;

namespace LocalCashbook.Core.Tests.Storage;

public class DemoStoreTests
{
    /// <summary>Whatever the date is, the made-up person never spends money that is not there.</summary>
    [Fact]
    public async Task The_sample_data_is_believable_on_every_day_of_the_year()
    {
        var time = new ManualTime();
        for (var i = 0; i < 53; i++, time.Advance(TimeSpan.FromDays(7)))
        {
            var today = time.Today();
            using var demo = await DemoStore.OpenAsync(time);
            var rows = (await new Ledger(demo, time).GetAsync(new LedgerFilter(Period.Everything))).Rows;
            Assert.InRange(rows.Count, 350, 480);
            Assert.All(rows, row => Assert.InRange(row.Entry.Date, Period.MonthOf(today).From.AddMonths(-5), today));

            var balances = new Dictionary<long, long> { [1] = 2_000_000, [2] = 250_000, [3] = 300_000 };
            foreach (var day in rows.Select(row => row.Entry).GroupBy(entry => entry.Date).OrderBy(day => day.Key))
            {
                foreach (var entry in day)
                {
                    balances[entry.WalletId] += entry.Type == EntryType.Income ? entry.Amount : -entry.Amount;
                    if (entry.ToWalletId is { } to)
                    {
                        balances[to] += entry.Amount;
                    }
                }

                Assert.All(balances, wallet => Assert.True(wallet.Value >= 0, $"Wallet {wallet.Key} has {wallet.Value} on {day.Key}, seen from {today}."));
            }
        }
    }

    [Fact]
    public async Task Every_page_has_something_to_show()
    {
        var time = new ManualTime();
        time.Advance(TimeSpan.FromDays(76));
        using var demo = await DemoStore.OpenAsync(time);
        var dashboard = await new Insights(demo, time).GetDashboardAsync(Period.MonthOf(time.Today()));
        Assert.Equal(6, dashboard.Months.Count);
        Assert.All(dashboard.Months, month => Assert.True(month.Totals is { Income: >= 5_000_000, Expense: > 0 }));
        Assert.Equal(5, dashboard.Largest.Count);
        Assert.NotNull(dashboard.Previous);

        Assert.All(await new Catalog(demo, time).GetWalletsAsync(), wallet => Assert.NotNull(wallet.CheckedOn));
        Assert.Equal(2, (await new Ledger(demo, time).GetTrashAsync()).Count);
    }

    [Fact]
    public async Task The_same_day_gives_the_same_transactions()
    {
        var time = new ManualTime();
        using var first = await DemoStore.OpenAsync(time);
        using var second = await DemoStore.OpenAsync(time);
        var everything = new LedgerFilter(Period.Everything);
        Assert.Equal((await new Ledger(first, time).GetAsync(everything)).Rows, (await new Ledger(second, time).GetAsync(everything)).Rows);
    }

    /// <summary>The figures are the same in both languages. Only some dishes have the same name everywhere.</summary>
    [Fact]
    public async Task The_words_are_in_the_chosen_language()
    {
        var indonesian = await ReadAsync(Language.Indonesian);
        var english = await ReadAsync(Language.English);
        Assert.Equal(indonesian.Select(row => (row.Entry.Date, row.Entry.Type, row.Entry.Amount, row.Entry.CategoryId)), english.Select(row => (row.Entry.Date, row.Entry.Type, row.Entry.Amount, row.Entry.CategoryId)));
        Assert.Contains(english, row => row.Entry.Note == "Salary January");
        Assert.Equal(["Gado-gado", "Martabak", "Nasi padang"], NotesIn(english).Intersect(NotesIn(indonesian)).Order());

        static IEnumerable<string> NotesIn(IEnumerable<LedgerRow> rows) => rows.Select(row => row.Entry.Note).Distinct();

        static async Task<IReadOnlyList<LedgerRow>> ReadAsync(Language language)
        {
            Languages.Keep(language);
            var time = new ManualTime();
            using var demo = await DemoStore.OpenAsync(time);
            var category = (await new Catalog(demo, time).GetCategoriesAsync(includeArchived: false))[0];
            Assert.Equal(StartingData.Food.In(language), category.Name);
            return (await new Ledger(demo, time).GetAsync(new LedgerFilter(Period.Everything))).Rows;
        }
    }

    [Fact]
    public async Task It_can_be_changed_like_a_real_ledger_and_is_gone_afterwards()
    {
        var time = new ManualTime();
        var demo = await DemoStore.OpenAsync(time);
        var ledger = new Ledger(demo, time);
        var food = (await new Catalog(demo, time).GetCategoriesAsync(includeArchived: false)).First(category => category.Name == "Makan");
        Assert.Null((await ledger.AddAsync(new NewEntry(time.Today(), EntryType.Expense, 20_000, 1, food.Id, "Rendang"))).Reason);
        await new Settings(demo).SaveAsync(new Preferences(AutoLockMinutes: 15));

        demo.Dispose();
        await Assert.ThrowsAsync<VaultLockedException>(() => ledger.GetTrashAsync());
        using var again = await DemoStore.OpenAsync(time);
        Assert.Empty((await new Ledger(again, time).GetAsync(new LedgerFilter(Period.Everything, Search: "Rendang"))).Rows);
        Assert.Equal(new Preferences(), await new Settings(again).GetAsync());
    }
}
