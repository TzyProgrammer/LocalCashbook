using System.Diagnostics;
using LocalCashbook.Core.Contracts;
using LocalCashbook.Core.Storage;
using static LocalCashbook.Core.Tests.OpenLedger;

namespace LocalCashbook.Core.Tests.Storage;

public class LedgerFilterTests(LedgerFilterTests.Example example) : IClassFixture<LedgerFilterTests.Example>
{
    [Fact]
    public async Task The_newest_line_comes_first_and_every_line_has_the_balance_after_it()
    {
        var page = await example.Ledger.PageAsync();
        Assert.Equal(
            ["Bensin", "Sewa kamar", "Nasi padang", "Biaya transfer", "Isi e-wallet", "Gaji Januari"],
            page.Rows.Select(row => row.Entry.Note));
        Assert.Equal([5_904_000, 5_954_000, 7_154_000, 7_199_000, 7_200_000, 7_200_000], page.Rows.Select(row => row.Balance));
    }

    [Fact]
    public async Task One_wallet_reads_like_a_bank_statement()
    {
        var ewallet = await example.Ledger.PageAsync(wallet: Ewallet);
        Assert.Equal(["Nasi padang", "Isi e-wallet"], ewallet.Rows.Select(row => row.Entry.Note));
        Assert.Equal([255_000, 300_000], ewallet.Rows.Select(row => row.Balance));
        Assert.Equal((0, 45_000, 255_000), (ewallet.Income, ewallet.Expense, ewallet.Balance));

        var bank = await example.Ledger.PageAsync(wallet: Bank);
        Assert.Equal([5_499_000, 6_699_000, 6_700_000, 7_000_000], bank.Rows.Select(row => row.Balance));
        Assert.Equal((5_000_000, 1_201_000), (bank.Income, bank.Expense));
    }

    [Fact]
    public async Task Hidden_lines_still_count_in_the_balance_but_not_in_the_totals()
    {
        var page = await example.Ledger.PageAsync(type: EntryType.Expense, search: "sewa");
        Assert.Equal(5_954_000, Assert.Single(page.Rows).Balance);
        Assert.Equal((0, 1_200_000, 5_904_000), (page.Income, page.Expense, page.Balance));
    }

    [Fact]
    public async Task A_month_starts_with_the_balance_of_the_month_before()
    {
        using var ledger = await CreateAsync();
        await ledger.AddExampleAsync();
        ledger.Time.Advance(TimeSpan.FromDays(5));
        await ledger.AddAsync(ledger.Expense(6, "Makan", "Soto", Cash, 4_000) with { Date = new DateOnly(2027, 2, 2) });

        var february = await ledger.Ledger.GetAsync(new LedgerFilter(Period.MonthOf(new DateOnly(2027, 2, 14))));
        Assert.Equal(5_900_000, Assert.Single(february.Rows).Balance);
        Assert.Equal((0, 4_000, 5_900_000), (february.Income, february.Expense, february.Balance));
        Assert.Equal(5_904_000, (await ledger.PageAsync()).Balance);

        var december = await ledger.Ledger.GetAsync(new LedgerFilter(Period.MonthOf(new DateOnly(2026, 12, 1))));
        Assert.Empty(december.Rows);
        Assert.Equal(2_200_000, december.Balance);
    }

    [Theory]
    [InlineData("nasi", "Nasi padang")]
    [InlineData("PADANG nasi", "Nasi padang")]
    [InlineData("transportasi", "Bensin")]
    [InlineData("tunai", "Bensin")]
    [InlineData("e-wallet", "Nasi padang|Isi e-wallet")]
    [InlineData("transfer", "Biaya transfer|Isi e-wallet")]
    [InlineData("5", "Sewa kamar")]
    [InlineData("05/01", "Sewa kamar")]
    [InlineData("5-1-2027", "Sewa kamar")]
    [InlineData("5/1/27", "Sewa kamar")]
    [InlineData("5/2", "")]
    [InlineData("3 januari", "Nasi padang")]
    [InlineData("min 3", "Nasi padang")]
    [InlineData("sen", "")]
    [InlineData("bensin 2027", "Bensin")]
    [InlineData("bensin 2026", "")]
    [InlineData("bensin februari", "")]
    [InlineData("100%", "")]
    [InlineData("_", "")]
    [InlineData(@"\", "")]
    [InlineData("'", "")]
    public async Task Every_word_has_to_be_found_somewhere_in_the_line(string search, string expected)
    {
        var found = await example.Ledger.Ledger.GetAsync(new LedgerFilter(Period.Everything, Search: search));
        Assert.Equal(expected, string.Join('|', found.Rows.Select(row => row.Entry.Note)));
    }

    [Fact]
    public async Task Five_years_of_transactions_are_searched_within_a_second()
    {
        using var ledger = await CreateAsync();
        await ledger.Vault.ChangeAsync(c => c.Execute(
            """
            WITH RECURSIVE n(i) AS (SELECT 0 UNION ALL SELECT i + 1 FROM n WHERE i < 19999)
            INSERT INTO transactions (date, type, amount, wallet_id, category_id, note)
            SELECT date('2021-08-10', '+' || (i / 10) || ' days'), 'expense', 1000 + i % 90 * 500, 1 + i % 3, 1 + i % 10, 'Belanja ke-' || i
            FROM n
            """));

        var watch = Stopwatch.StartNew();
        var everything = await ledger.Ledger.GetAsync(new LedgerFilter(Period.Everything, Search: "belanja ke-77"));
        Assert.Equal(111, everything.Rows.Count);
        await ledger.PageAsync();
        Assert.True(watch.Elapsed < TimeSpan.FromSeconds(1), $"It took {watch.Elapsed}.");
    }

    /// <summary>The worked example, shared by the tests that only read it.</summary>
    public sealed class Example : IAsyncLifetime
    {
        private OpenLedger? _ledger;

        internal OpenLedger Ledger => _ledger!;

        public async ValueTask InitializeAsync()
        {
            _ledger = await CreateAsync();
            await _ledger.AddExampleAsync();
        }

        public ValueTask DisposeAsync()
        {
            _ledger?.Dispose();
            return ValueTask.CompletedTask;
        }
    }
}
