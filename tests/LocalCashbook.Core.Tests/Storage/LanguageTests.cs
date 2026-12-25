using LocalCashbook.Core.Contracts;
using LocalCashbook.Core.Rules;
using LocalCashbook.Core.Storage;
using static LocalCashbook.Core.Tests.OpenLedger;

namespace LocalCashbook.Core.Tests.Storage;

/// <summary>The names that came with the application follow the language. Everything that somebody wrote stays as it is.</summary>
public class LanguageTests
{
    private static readonly string[] EnglishNames =
    [
        "Bank fees", "Bills and internet", "Education", "Entertainment", "Food", "Freelance work", "Gifts", "Health", "Housing",
        "Other", "Other", "Salary", "Shopping", "Social", "Transport", "Unrecorded", "Unrecorded",
    ];

    [Fact]
    public async Task The_built_in_names_change_there_and_back()
    {
        using var ledger = await CreateAsync();
        await ledger.AddExampleAsync();
        var before = await ledger.Catalog.GetCategoriesAsync(includeArchived: true);
        var balances = await ledger.BalancesAsync();

        Languages.Keep(Language.English);
        await ledger.Catalog.TranslateAsync();
        Assert.Equal(EnglishNames, (await NamesAsync(ledger)).Order(StringComparer.Ordinal));
        Assert.Equal(["Bank", "E-wallet", "Cash"], (await ledger.Catalog.GetWalletsAsync()).Select(wallet => wallet.Name));
        Assert.Equal(balances, await ledger.BalancesAsync());
        var entries = (await ledger.PageAsync()).Rows.Select(row => row.Entry).ToList();
        Assert.Contains(entries, entry => entry.Note == "Nasi padang");

        // A second time changes nothing, and neither does opening the ledger again.
        await ledger.Catalog.TranslateAsync();
        ledger.Vault.Lock();
        Assert.Equal(UnlockResult.Success, await ledger.Vault.UnlockAsync(Password));
        Assert.Equal(EnglishNames, (await NamesAsync(ledger)).Order(StringComparer.Ordinal));

        Languages.Keep(Language.Indonesian);
        await ledger.Catalog.TranslateAsync();
        Assert.Equal(before, await ledger.Catalog.GetCategoriesAsync(includeArchived: true));
        Assert.Equal(["Bank", "E-wallet", "Tunai"], (await ledger.Catalog.GetWalletsAsync()).Select(wallet => wallet.Name));
        Assert.Equal(entries, (await ledger.PageAsync()).Rows.Select(row => row.Entry));
    }

    [Fact]
    public async Task What_the_owner_has_named_stays_as_it_is()
    {
        using var ledger = await CreateAsync();
        await ledger.Catalog.RenameCategoryAsync(ledger.Category("Makan"), "Makan dan minum");
        await ledger.Catalog.RenameCategoryAsync(ledger.Category("Belanja"), "BELANJA");
        await ledger.Catalog.AddCategoryAsync("Pajak", EntryType.Expense);

        // "Kesehatan" cannot become "Health", because that already is something else. For income there is no such name yet.
        await ledger.Catalog.AddCategoryAsync("health", EntryType.Expense);
        await ledger.Catalog.AddCategoryAsync("Makan", EntryType.Income);
        await ledger.Catalog.UpdateWalletAsync(Cash, new NewWallet("Dompet kulit", WalletKind.Cash, 200_000));
        await ledger.Catalog.SetArchivedAsync(ledger.Category("Hiburan"), isArchived: true);

        Languages.Keep(Language.English);
        await ledger.Catalog.TranslateAsync();
        var names = await NamesAsync(ledger);
        Assert.All((string[])["Makan dan minum", "BELANJA", "Pajak", "Kesehatan", "health", "Makan", "Entertainment"], name => Assert.Contains(name, names));
        Assert.All((string[])["Food", "Shopping", "Health", "Hiburan"], name => Assert.DoesNotContain(name, names));
        Assert.Contains(await ledger.Catalog.GetWalletsAsync(), wallet => wallet.Name == "Dompet kulit");
    }

    /// <summary>A fee or a difference that is recorded later ends up in the same category as the ones from before.</summary>
    [Fact]
    public async Task Fees_and_differences_stay_together()
    {
        using var ledger = await CreateAsync();
        await ledger.TransferAsync(2, 300_000, Bank, Ewallet, fee: 1_000);
        await ledger.Catalog.ReconcileAsync(new Dictionary<long, long> { [Cash] = 190_000 });

        Languages.Keep(Language.English);
        await ledger.Catalog.TranslateAsync();
        await ledger.TransferAsync(4, 200_000, Bank, Ewallet, fee: 2_500);
        await ledger.Catalog.ReconcileAsync(new Dictionary<long, long> { [Cash] = 185_000 });

        var system = (await ledger.Catalog.GetCategoriesAsync(includeArchived: true)).Where(category => category is { IsSystem: true, Type: EntryType.Expense });
        Assert.Equal([("Bank fees", 2), ("Unrecorded", 2)], system.Select(category => (category.Name, category.UseCount)).Order());
        var notes = (await ledger.PageAsync()).Rows.Where(row => row.Entry.Type == EntryType.Expense).Select(row => row.Entry.Note);
        Assert.Equal(["Balance adjustment", "Penyesuaian saldo", "Transfer fee", "Biaya transfer"], notes);
    }

    /// <summary>A backup is in the language of the day it was made. Opening it is enough to change that.</summary>
    [Fact]
    public async Task An_old_ledger_changes_when_it_is_opened()
    {
        using var ledger = await CreateAsync();
        await ledger.AddExampleAsync();

        // A ledger from before there was a choice does not know which language it is in.
        await ledger.Vault.ChangeAsync(connection => connection.Execute("DELETE FROM settings WHERE key = 'language'"));
        ledger.Vault.Lock();
        Languages.Keep(Language.English);
        Assert.Equal(UnlockResult.Success, await ledger.Vault.UnlockAsync(Password));
        Assert.Equal(EnglishNames, (await NamesAsync(ledger)).Order(StringComparer.Ordinal));
    }

    [Fact]
    public async Task A_new_ledger_starts_in_the_chosen_language()
    {
        Languages.Keep(Language.English);
        using var folder = new TemporaryFolder();
        using var vault = new Vault(folder.Data, new ManualTime());
        await vault.CreateAsync(Password, RecoveryKey.Generate(), [new("Cash", WalletKind.Cash, 0)]);
        var catalog = new Catalog(vault, new ManualTime());
        Assert.Equal(EnglishNames, (await catalog.GetCategoriesAsync(includeArchived: true)).Select(category => category.Name).Order(StringComparer.Ordinal));
    }

    private static async Task<List<string>> NamesAsync(OpenLedger ledger) =>
        [.. (await ledger.Catalog.GetCategoriesAsync(includeArchived: true)).Select(category => category.Name)];
}
