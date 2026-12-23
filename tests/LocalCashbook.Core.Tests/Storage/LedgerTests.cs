using LocalCashbook.Core.Contracts;
using LocalCashbook.Core.Storage;
using static LocalCashbook.Core.Tests.OpenLedger;

namespace LocalCashbook.Core.Tests.Storage;

public class LedgerTests
{
    [Fact]
    public async Task The_worked_example_gives_the_figures_from_the_requirements()
    {
        using var ledger = await CreateAsync();
        await ledger.AddExampleAsync();

        var page = await ledger.PageAsync();
        Assert.Equal(5_000_000, page.Income);
        Assert.Equal(1_296_000, page.Expense);
        Assert.Equal(5_904_000, page.Balance);
        Assert.Equal([5_499_000, 255_000, 150_000], await ledger.BalancesAsync());
    }

    [Fact]
    public async Task A_transfer_only_costs_its_fee_which_stands_right_next_to_it()
    {
        using var ledger = await CreateAsync();
        var transfer = await ledger.TransferAsync(2, 300_000, Bank, Ewallet, fee: 1_000);
        Assert.Equal(1_000, transfer.Fee);
        await ledger.AddAsync(ledger.Expense(2, "Makan", "Bakso", Cash, 20_000));

        // The fee is added afterwards, and still belongs next to its transfer instead of on top.
        var other = await ledger.TransferAsync(1, 50_000, Bank, Cash);
        await ledger.AddAsync(ledger.Expense(1, "Makan", "Soto", Cash, 15_000));
        Saved(await ledger.Ledger.UpdateTransferAsync(other.Id, new NewTransfer(Day(1), 50_000, Bank, Cash, 2_500, "Tarik tunai")));

        var page = await ledger.PageAsync();
        Assert.Equal(["Bakso", "Biaya transfer", "Pindah dana", "Soto", "Biaya transfer", "Tarik tunai"], page.Rows.Select(row => row.Entry.Note));
        Assert.Equal([2_161_500, 2_181_500, 2_182_500, 2_182_500, 2_197_500, 2_200_000], page.Rows.Select(row => row.Balance));

        var fee = page.Rows[1].Entry;
        Assert.Equal((transfer.Id, Bank, ledger.Category("Biaya admin")), (fee.FeeOf, fee.WalletId, fee.CategoryId));
    }

    [Fact]
    public async Task What_cannot_be_right_is_refused_with_a_reason()
    {
        using var ledger = await CreateAsync();
        var good = ledger.Expense(5, "Makan", "Bakso", Cash, 20_000);
        await ledger.Vault.ChangeAsync(c => c.Execute("UPDATE categories SET archived = 1 WHERE name = 'Hiburan'"));

        await Refuses(Rejection.AmountNotPositive, good with { Amount = 0 });
        await Refuses(Rejection.AmountNotPositive, good with { Amount = -5 });
        await Refuses(Rejection.DateInFuture, good with { Date = new DateOnly(2027, 2, 1) });
        await Refuses(Rejection.CategoryMissing, good with { CategoryId = 999 });
        await Refuses(Rejection.CategoryWrongType, good with { Type = EntryType.Income });
        await Refuses(Rejection.CategoryArchived, good with { CategoryId = ledger.Category("Hiburan") });

        var transfer = new NewTransfer(Day(5), 100_000, Bank, Cash, 0, "Tarik tunai");
        await RefusesTransfer(Rejection.AmountNotPositive, transfer with { Amount = 0 });
        await RefusesTransfer(Rejection.AmountNotPositive, transfer with { Fee = -1 });
        await RefusesTransfer(Rejection.DateInFuture, transfer with { Date = new DateOnly(2027, 2, 1) });
        await RefusesTransfer(Rejection.SameWallet, transfer with { ToWalletId = Bank });

        Assert.Empty((await ledger.PageAsync()).Rows);

        async Task Refuses(Rejection reason, NewEntry entry) => Assert.Equal(reason, (await ledger.Ledger.AddAsync(entry)).Reason);
        async Task RefusesTransfer(Rejection reason, NewTransfer transfer) => Assert.Equal(reason, (await ledger.Ledger.AddTransferAsync(transfer)).Reason);
    }

    [Fact]
    public async Task A_transaction_can_be_changed_and_changed_back()
    {
        using var ledger = await CreateAsync();
        var entry = await ledger.AddAsync(ledger.Expense(5, "Makan", " Bakso ", Cash, 20_000));
        Assert.Equal("Bakso", entry.Note);

        var income = Saved(await ledger.Ledger.UpdateAsync(entry.Id, ledger.Income(4, "Hadiah", "Uang bakso", Bank, 25_000)));
        Assert.Equal((entry.Id, Day(4), EntryType.Income, 25_000L, "Uang bakso"), (income.Id, income.Date, income.Type, income.Amount, income.Note));
        Assert.Equal([2_025_000, 0, 200_000], await ledger.BalancesAsync());

        await ledger.Ledger.UndoAsync();
        Assert.Equal(entry, await ledger.Ledger.GetEntryAsync(entry.Id));
    }

    [Fact]
    public async Task An_old_transaction_keeps_a_category_that_was_archived_later()
    {
        using var ledger = await CreateAsync();
        var film = ledger.Expense(5, "Hiburan", "Bioskop", Cash, 45_000);
        var entry = await ledger.AddAsync(film);
        await ledger.Vault.ChangeAsync(c => c.Execute("UPDATE categories SET archived = 1 WHERE name = 'Hiburan'"));

        Assert.Equal("Bioskop malam", Saved(await ledger.Ledger.UpdateAsync(entry.Id, film with { Note = "Bioskop malam" })).Note);
    }

    [Theory]
    [InlineData(0, 2_500)]
    [InlineData(2_500, 6_500)]
    [InlineData(2_500, 0)]
    public async Task The_fee_follows_every_change_of_its_transfer(long before, long after)
    {
        using var ledger = await CreateAsync();
        var transfer = await ledger.TransferAsync(2, 300_000, Bank, Ewallet, before);

        var changed = Saved(await ledger.Ledger.UpdateTransferAsync(transfer.Id, new NewTransfer(Day(3), 100_000, Cash, Bank, after, "Setor tunai")));
        Assert.Equal((transfer.Id, 100_000L, after), (changed.Id, changed.Amount, changed.Fee));
        Assert.Equal([2_100_000, 0, 100_000 - after], await ledger.BalancesAsync());
        Assert.All((await ledger.PageAsync()).Rows, row => Assert.Equal((Day(3), Cash), (row.Entry.Date, row.Entry.WalletId)));

        await ledger.Ledger.UndoAsync();
        Assert.Equal(transfer, await ledger.Ledger.GetEntryAsync(transfer.Id));
        Assert.Equal([1_700_000 - before, 300_000, 200_000], await ledger.BalancesAsync());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_transfer_and_its_fee_are_deleted_and_brought_back_together(bool throughTheFee)
    {
        using var ledger = await CreateAsync();
        var transfer = await ledger.TransferAsync(2, 300_000, Bank, Ewallet, fee: 1_000);
        var fee = (await ledger.PageAsync(type: EntryType.Expense)).Rows.Single().Entry;

        await ledger.Ledger.DeleteAsync(throughTheFee ? fee.Id : transfer.Id);
        Assert.Empty((await ledger.PageAsync()).Rows);
        Assert.Equal([2_000_000, 0, 200_000], await ledger.BalancesAsync());

        await ledger.Ledger.UndoAsync();
        Assert.Equal(2, (await ledger.PageAsync()).Rows.Count);
        Assert.Equal([1_699_000, 300_000, 200_000], await ledger.BalancesAsync());
    }

    [Fact]
    public async Task Undo_takes_back_only_the_last_change()
    {
        using var ledger = await CreateAsync();
        await ledger.AddAsync(ledger.Expense(5, "Makan", "Bakso", Cash, 20_000));
        await ledger.TransferAsync(6, 300_000, Bank, Ewallet, fee: 1_000);

        // A refused change is not a change, so it leaves the last one in place.
        await ledger.Ledger.AddAsync(ledger.Expense(6, "Makan", "Gratis", Cash, 0));

        await ledger.Ledger.UndoAsync();
        Assert.Equal(["Bakso"], (await ledger.PageAsync()).Rows.Select(row => row.Entry.Note));

        await ledger.Ledger.UndoAsync();
        Assert.Single((await ledger.PageAsync()).Rows);
    }

    [Fact]
    public async Task Nothing_can_be_undone_after_locking()
    {
        using var ledger = await CreateAsync();
        await ledger.AddAsync(ledger.Expense(5, "Makan", "Bakso", Cash, 20_000));

        ledger.Vault.Lock();
        await Assert.ThrowsAsync<VaultLockedException>(() => ledger.PageAsync());
        await ledger.Ledger.UndoAsync();
        await ledger.Vault.UnlockAsync(Password);

        Assert.Single((await ledger.PageAsync()).Rows);
    }

    [Fact]
    public async Task A_full_disk_is_reported_and_leaves_the_ledger_as_it_was()
    {
        using var ledger = await CreateAsync();
        await ledger.AddAsync(ledger.Expense(5, "Makan", "Bakso", Cash, 20_000));
        await ledger.Vault.QueryAsync(c => c.Execute("PRAGMA max_page_count = 1"));

        var longNote = new string('x', 20_000);
        await Assert.ThrowsAsync<IOException>(() => ledger.Ledger.AddAsync(ledger.Expense(6, "Makan", longNote, Cash, 5_000)));
        Assert.Equal(["Bakso"], (await ledger.PageAsync()).Rows.Select(row => row.Entry.Note));

        // The change that did go through can still be undone.
        await ledger.Ledger.UndoAsync();
        Assert.Empty((await ledger.PageAsync()).Rows);
    }

    [Fact]
    public async Task The_last_wallet_is_the_one_of_the_newest_income_or_expense()
    {
        using var ledger = await CreateAsync();
        Assert.Null(await ledger.Ledger.GetLastWalletAsync());

        await ledger.AddAsync(ledger.Expense(9, "Makan", "Bakso", Ewallet, 20_000));
        await ledger.AddAsync(ledger.Expense(5, "Makan", "Soto", Cash, 20_000));
        await ledger.TransferAsync(10, 50_000, Bank, Ewallet, fee: 1_000);
        Assert.Equal(Cash, await ledger.Ledger.GetLastWalletAsync());
    }

    [Fact]
    public async Task Categories_count_how_often_they_are_used()
    {
        using var ledger = await CreateAsync();
        await ledger.AddAsync(ledger.Expense(5, "Makan", "Soto", Cash, 20_000));
        var deleted = await ledger.AddAsync(ledger.Expense(5, "Makan", "Bakso", Cash, 20_000));
        await ledger.Ledger.DeleteAsync(deleted.Id);
        await ledger.Vault.ChangeAsync(c => c.Execute("UPDATE categories SET archived = 1 WHERE name = 'Hiburan'"));

        var categories = await ledger.Catalog.GetCategoriesAsync(includeArchived: false);
        Assert.Equal(1, categories.Single(category => category.Name == "Makan").UseCount);
        Assert.DoesNotContain(categories, category => category.Name == "Hiburan");
        Assert.Contains(await ledger.Catalog.GetCategoriesAsync(includeArchived: true), category => category is { Name: "Hiburan", Archived: true });
    }
}
