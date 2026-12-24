using LocalCashbook.Core.Contracts;
using static LocalCashbook.Core.Tests.OpenLedger;

namespace LocalCashbook.Core.Tests.Storage;

public class TrashTests
{
    [Fact]
    public async Task A_transaction_from_the_trash_counts_again_as_if_nothing_happened()
    {
        using var ledger = await CreateAsync(today: Day(6));
        await ledger.AddExampleAsync();
        var before = await ledger.PageAsync();
        Assert.Empty(await ledger.Ledger.GetTrashAsync());

        var transfer = before.Rows.Single(row => row.Entry.Type == EntryType.Transfer).Entry;
        var meal = before.Rows.Single(row => row.Entry.Note == "Nasi padang").Entry;
        await ledger.Ledger.DeleteAsync(transfer.Id);
        ledger.Time.Advance(TimeSpan.FromDays(1));
        await ledger.Ledger.DeleteAsync(meal.Id);
        Assert.Equal(3, (await ledger.PageAsync()).Rows.Count);

        // The last one first, and the fee is not a line of its own.
        Assert.Equal(
            [new DeletedEntry(meal, new DateOnly(2027, 2, 6)), new DeletedEntry(transfer, new DateOnly(2027, 2, 5))],
            await ledger.Ledger.GetTrashAsync());
        Assert.Equal(1_000, transfer.Fee);

        await ledger.Ledger.RestoreAsync(transfer.Id);
        await ledger.Ledger.RestoreAsync(meal.Id);
        Assert.Empty(await ledger.Ledger.GetTrashAsync());
        var after = await ledger.PageAsync();
        Assert.Equal(before.Rows, after.Rows);
        Assert.Equal((before.Income, before.Expense, before.Balance), (after.Income, after.Expense, after.Balance));
    }

    [Fact]
    public async Task Undo_never_puts_it_back_in_the_trash()
    {
        using var ledger = await CreateAsync(today: Day(6));
        var entry = await ledger.AddAsync(ledger.Expense(6, "Makan", "Bakso", Cash, 20_000));
        await ledger.Ledger.DeleteAsync(entry.Id);
        await ledger.Ledger.RestoreAsync(entry.Id);
        await ledger.Ledger.UndoAsync();
        Assert.Empty(await ledger.Ledger.GetTrashAsync());
        Assert.Equal(entry, Assert.Single((await ledger.PageAsync()).Rows).Entry);
    }

    [Fact]
    public async Task After_thirty_days_a_transaction_is_gone_together_with_its_fee()
    {
        using var ledger = await CreateAsync(today: Day(6));
        await ledger.AddExampleAsync();
        var transfer = (await ledger.PageAsync()).Rows.Single(row => row.Entry.Type == EntryType.Transfer).Entry;
        await ledger.Ledger.DeleteAsync(transfer.Id);
        var balances = await ledger.BalancesAsync();

        ledger.Time.Advance(TimeSpan.FromDays(29));
        await ledger.Ledger.ClearTrashAsync();
        Assert.Single(await ledger.Ledger.GetTrashAsync());
        Assert.Equal(6, await CountAsync());

        ledger.Time.Advance(TimeSpan.FromDays(1));
        await ledger.Ledger.ClearTrashAsync();
        Assert.Empty(await ledger.Ledger.GetTrashAsync());
        Assert.Equal(4, await CountAsync());
        Assert.Equal(balances, await ledger.BalancesAsync());

        Task<long> CountAsync() => ledger.Vault.QueryAsync(connection => Core.Storage.Sql.Number(connection, "SELECT count(*) FROM transactions"));
    }

    /// <summary>Otherwise every time that the ledger is opened would make another backup.</summary>
    [Fact]
    public async Task Clearing_an_empty_trash_is_not_a_change()
    {
        using var ledger = await CreateAsync(today: Day(6));
        await ledger.AddExampleAsync();
        await ledger.Backups.CreateDailyAsync();
        var backup = Assert.Single(await ledger.Backups.ListAsync());

        ledger.Time.Advance(TimeSpan.FromDays(1));
        await ledger.Ledger.ClearTrashAsync();
        await ledger.Backups.CreateDailyAsync();
        Assert.Equal(backup, Assert.Single(await ledger.Backups.ListAsync()));
    }
}
