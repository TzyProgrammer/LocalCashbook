using Avalonia.Controls;
using Avalonia.Input;
using LocalCashbook.Core.Contracts;
using LocalCashbook.Core.Storage;

namespace LocalCashbook.App.Tests;

/// <summary>What people do on the page with the transactions, for every test that needs some.</summary>
internal static class LedgerSteps
{
    /// <summary>Writes one line from the category to the amount, like a person who never touches the mouse.</summary>
    /// <param name="wallet">Pressed in the list of wallets, which Enter normally skips.</param>
    public static async Task WriteAsync(RunningApp app, string category, string note, string amount, Key? wallet = null)
    {
        Assert.Equal("Kategori", app.FocusedName);
        app.Type(category);
        app.Press(Key.Enter);
        Assert.Equal("Catatan", app.FocusedName);
        app.Type(note);
        if (wallet is { } key)
        {
            app.Press(Key.Tab);
            Assert.Equal("Dompet", app.FocusedName);
            app.Press(key);
        }

        app.Press(Key.Enter);
        app.Type(amount);
        await SaveAsync(app);
    }

    public static async Task TransferAsync(RunningApp app, string amount, string fee)
    {
        app.Press(Key.T, RawInputModifiers.Control);
        app.Type(amount);
        app.Press(Key.Enter);
        Assert.Equal("Biaya admin", app.FocusedName);
        app.Type(fee);
        await SaveAsync(app);
    }

    public static async Task ChangeDateAsync(RunningApp app, string typed, string shown)
    {
        app.Find<TextBox>("Kategori").Focus();
        app.Press(Key.Tab, RawInputModifiers.Shift);
        Assert.Equal("Tanggal", app.FocusedName);
        app.Type(typed);
        app.Press(Key.Enter);
        Assert.Equal((shown, "Kategori"), (app.Page.Draft.DateInput, app.FocusedName));
        await Task.CompletedTask;
    }

    public static async Task SaveAsync(RunningApp app)
    {
        app.Press(Key.Enter);
        await app.WaitForAsync(() => app.Page.CanUndo && app.FocusedName == "Kategori");
        Assert.StartsWith("Tersimpan.", app.Page.Message, StringComparison.Ordinal);
    }

    /// <summary>Puts a transaction in the ledger without typing it.</summary>
    /// <param name="day">A day in March 2027.</param>
    public static Task RecordAsync(RunningApp app, int day, string category, string note, long wallet, long amount, EntryType type = EntryType.Expense) =>
        RecordAsync(app, new DateOnly(2027, 3, day), category, note, wallet, amount, type);

    public static async Task RecordAsync(
        RunningApp app, DateOnly date, string category, string note, long wallet, long amount, EntryType type = EntryType.Expense)
    {
        var categories = await new Catalog(app.Vault).GetCategoriesAsync(includeArchived: false);
        var id = categories.Single(c => c.Name == category && c.Type == type).Id;
        Assert.Null((await app.Ledger.AddAsync(new NewEntry(date, type, amount, wallet, id, note))).Reason);
        await app.Page.LoadAsync();
        app.Page.Draft.Wallet = app.Page.Draft.Wallets[0];
        app.Update();
    }
}
