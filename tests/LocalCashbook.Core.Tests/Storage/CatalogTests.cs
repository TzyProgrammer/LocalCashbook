using LocalCashbook.Core.Contracts;
using LocalCashbook.Core.Storage;
using static LocalCashbook.Core.Tests.OpenLedger;

namespace LocalCashbook.Core.Tests.Storage;

public class CatalogTests
{
    [Fact]
    public async Task A_wallet_can_be_added_and_corrected_later()
    {
        using var ledger = await CreateAsync();
        await ledger.AddExampleAsync();

        var added = (await ledger.Catalog.AddWalletAsync(new NewWallet(" Tabungan ", WalletKind.Bank, 750_000))).Value;
        Assert.Equal(new Wallet(4, "Tabungan", WalletKind.Bank, 750_000, 750_000, null), added);

        var corrected = (await ledger.Catalog.UpdateWalletAsync(Cash, new NewWallet("Dompet kulit", WalletKind.Cash, 210_000))).Value;
        Assert.Equal(new Wallet(Cash, "Dompet kulit", WalletKind.Cash, 210_000, 160_000, null), corrected);
        Assert.Equal([5_499_000, 255_000, 160_000, 750_000], await ledger.BalancesAsync());

        // Only the capitals of its own name may change.
        Assert.Equal("BANK", (await ledger.Catalog.UpdateWalletAsync(Bank, new NewWallet("BANK", WalletKind.Bank, 2_000_000))).Value?.Name);
        Assert.Equal(Rejection.NameTaken, (await ledger.Catalog.UpdateWalletAsync(Cash, new NewWallet("bank", WalletKind.Cash, 0))).Reason);
        Assert.Equal(Rejection.NameTaken, (await ledger.Catalog.AddWalletAsync(new NewWallet("e-Wallet", WalletKind.Ewallet, 0))).Reason);
        Assert.Equal(Rejection.NameMissing, (await ledger.Catalog.AddWalletAsync(new NewWallet("  ", WalletKind.Cash, 0))).Reason);
        Assert.Equal(4, (await ledger.Catalog.GetWalletsAsync()).Count);
    }

    [Fact]
    public async Task A_category_can_be_added_renamed_and_archived_without_touching_old_transactions()
    {
        using var ledger = await CreateAsync();
        var bakso = await ledger.AddAsync(ledger.Expense(5, "Makan", "Bakso", Cash, 20_000));

        var added = (await ledger.Catalog.AddCategoryAsync(" Pajak ", EntryType.Expense)).Value!;
        Assert.Equal(("Pajak", EntryType.Expense, false, false, 0), (added.Name, added.Type, added.IsSystem, added.Archived, added.UseCount));

        var renamed = (await ledger.Catalog.RenameCategoryAsync(ledger.Category("Makan"), "Makan dan minum")).Value!;
        Assert.Equal(("Makan dan minum", 1), (renamed.Name, renamed.UseCount));
        Assert.Equal(renamed.Id, (await ledger.Ledger.GetEntryAsync(bakso.Id)).CategoryId);

        await ledger.Catalog.SetArchivedAsync(renamed.Id, isArchived: true);
        Assert.DoesNotContain(await ledger.Catalog.GetCategoriesAsync(includeArchived: false), category => category.Id == renamed.Id);
        Assert.Equal(bakso, await ledger.Ledger.GetEntryAsync(bakso.Id));

        await ledger.Catalog.SetArchivedAsync(renamed.Id, isArchived: false);
        Assert.Contains(await ledger.Catalog.GetCategoriesAsync(includeArchived: false), category => category.Id == renamed.Id);
    }

    [Fact]
    public async Task A_category_name_exists_once_for_income_and_once_for_expenses()
    {
        using var ledger = await CreateAsync();
        await ledger.Catalog.SetArchivedAsync(ledger.Category("Hiburan"), isArchived: true);

        Assert.Equal(Rejection.NameMissing, (await ledger.Catalog.AddCategoryAsync(" ", EntryType.Expense)).Reason);
        Assert.Equal(Rejection.NameTaken, (await ledger.Catalog.AddCategoryAsync("makan", EntryType.Expense)).Reason);
        Assert.Equal(Rejection.NameTaken, (await ledger.Catalog.AddCategoryAsync("hiburan", EntryType.Expense)).Reason);
        Assert.Equal(Rejection.NameTaken, (await ledger.Catalog.RenameCategoryAsync(ledger.Category("Belanja"), "Makan")).Reason);
        Assert.Null((await ledger.Catalog.RenameCategoryAsync(ledger.Category("Belanja"), "BELANJA")).Reason);
        Assert.Null((await ledger.Catalog.AddCategoryAsync("Makan", EntryType.Income)).Reason);
    }

    [Fact]
    public async Task The_categories_of_the_application_itself_stay_as_they_are()
    {
        using var ledger = await CreateAsync();
        var fee = ledger.Category("Biaya admin");

        await Assert.ThrowsAsync<InvalidOperationException>(() => ledger.Catalog.RenameCategoryAsync(fee, "Ongkos"));
        await Assert.ThrowsAsync<InvalidOperationException>(() => ledger.Catalog.SetArchivedAsync(fee, isArchived: true));
        Assert.Contains(await ledger.Catalog.GetCategoriesAsync(includeArchived: false), category => category is { Name: "Biaya admin", IsSystem: true });
    }

    [Fact]
    public async Task Reconciling_records_what_is_missing_and_what_is_left_over()
    {
        using var ledger = await CreateAsync();
        await ledger.AddExampleAsync();

        // Bank is right, the e-wallet has too little, and there is more cash than expected.
        await ledger.Catalog.ReconcileAsync(new Dictionary<long, long> { [Bank] = 5_499_000, [Ewallet] = 238_000, [Cash] = 155_000 });

        Assert.Equal([5_499_000, 238_000, 155_000], await ledger.BalancesAsync());
        var page = await ledger.PageAsync(search: "tidak tercatat");
        Assert.Equal((5_000, 17_000), (page.Income, page.Expense));
        Assert.All(page.Rows, row => Assert.Equal((Day(31), "Penyesuaian saldo"), (row.Entry.Date, row.Entry.Note)));
        Assert.Equal([(EntryType.Income, Cash), (EntryType.Expense, Ewallet)], page.Rows.Select(row => (row.Entry.Type, row.Entry.WalletId)));
        Assert.All(await ledger.Catalog.GetWalletsAsync(), wallet => Assert.Equal(Day(31), wallet.CheckedOn));
    }

    [Fact]
    public async Task Only_the_wallets_that_were_counted_are_reconciled()
    {
        using var ledger = await CreateAsync();
        await ledger.Catalog.ReconcileAsync(new Dictionary<long, long> { [Cash] = 200_000 });
        ledger.Time.Advance(TimeSpan.FromDays(7));
        await ledger.Catalog.ReconcileAsync(new Dictionary<long, long> { [Cash] = 0 });

        Assert.Equal([null, null, new DateOnly(2027, 2, 7)], (await ledger.Catalog.GetWalletsAsync()).Select(wallet => wallet.CheckedOn));
        Assert.Equal([2_000_000, 0, 0], await ledger.BalancesAsync());
    }

    [Fact]
    public async Task A_full_disk_is_reported_and_changes_nothing()
    {
        using var ledger = await CreateAsync();
        await ledger.Vault.QueryAsync(c => c.Execute("PRAGMA max_page_count = 1"));

        await Assert.ThrowsAsync<IOException>(() => ledger.Catalog.AddCategoryAsync(new string('x', 20_000), EntryType.Expense));
        Assert.Equal(17, (await ledger.Catalog.GetCategoriesAsync(includeArchived: true)).Count);
    }
}
