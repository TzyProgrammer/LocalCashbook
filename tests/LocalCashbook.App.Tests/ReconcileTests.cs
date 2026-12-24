using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using LocalCashbook.App.ViewModels;
using LocalCashbook.Core.Contracts;
using LocalCashbook.Core.Storage;
using static LocalCashbook.App.Tests.LedgerSteps;

namespace LocalCashbook.App.Tests;

public class ReconcileTests
{
    [AvaloniaFact]
    public async Task Missing_money_is_recorded_with_only_the_keyboard()
    {
        using var app = await StartAsync();
        await RecordAsync(app, 18, "Makan", "Bakso", wallet: 3, 20_000);
        var question = await AskAsync(app);
        Assert.Equal("Uang sebenarnya di Bank", app.FocusedName);
        Assert.Equal("Semua dompet sudah cocok. Tidak ada yang perlu dicatat.", question.Message);

        app.Press(Key.Enter);
        app.Type("5rb");
        Assert.Equal(("5.000 lebih", true), (question.Lines[1].DifferenceText, question.Lines[1].IsLeftOver));
        app.Press(Key.Enter);
        app.Type("163rb");
        Assert.Equal(("17.000 kurang", true, "5.000"), (question.Lines[2].DifferenceText, question.Lines[2].IsMissing, question.Lines[1].Input));
        Assert.Contains("Aplikasi akan mencatat Rp17.000 sebagai pengeluaran dan Rp5.000 sebagai pemasukan, dengan kategori Tidak tercatat.", app.VisibleTexts);
        app.Photograph("6-samakan-saldo");
        app.Press(Key.Enter);
        await app.WaitForAsync(() => app.ViewModel.Shell!.Dialog is null && app.Page.Rows.Count == 3);

        Assert.Equal(("Saldo di aplikasi sekarang sama dengan uang yang sebenarnya.", "Samakan saldo"), (app.Page.Message, app.FocusedName));
        Assert.Equal(("2.168.000", "5.000", "37.000"), (app.Page.BalanceTotal, app.Page.IncomeTotal, app.Page.ExpenseTotal));
        var recorded = app.Page.Rows.Where(row => row.Category == "Tidak tercatat").ToList();
        Assert.Equal(["Penyesuaian saldo", "Penyesuaian saldo"], recorded.Select(row => row.Note));
        Assert.Equal([2_000_000, 5_000, 163_000], (await new Catalog(app.Vault).GetWalletsAsync()).Select(wallet => wallet.Balance));
    }

    [AvaloniaFact]
    public async Task Nothing_else_can_be_used_until_the_question_is_answered()
    {
        using var app = await StartAsync();
        var question = await AskAsync(app);
        string[] fields = ["Uang sebenarnya di E-wallet", "Uang sebenarnya di Tunai", "Batal", "Samakan", "Uang sebenarnya di Bank"];
        foreach (var field in fields)
        {
            app.Press(Key.Tab);
            Assert.Equal(field, app.FocusedName);
        }

        app.Press(Key.Tab, RawInputModifiers.Shift);
        Assert.Equal("Samakan", app.FocusedName);

        // Neither the shortcuts nor the mouse reach the page behind it.
        foreach (var key in (Key[])[Key.N, Key.T, Key.F])
        {
            app.Press(key, RawInputModifiers.Control);
            Assert.Equal((question, "Samakan"), (app.ViewModel.Shell!.Dialog, app.FocusedName));
        }

        app.Click(app.Find<ListBox>("Menu utama").ContainerFromIndex(1)!);
        Assert.Equal("Buku kas", app.ViewModel.Shell!.Current.Title);
        app.Press(Key.Tab);
        Assert.Contains(app.FocusedName, fields);

        app.Press(Key.Escape);
        await app.WaitForAsync(() => app.ViewModel.Shell.Dialog is null);
        Assert.Equal("Samakan saldo", app.FocusedName);
        Assert.Empty(app.Page.Rows);
        app.Press(Key.Tab);
        Assert.Equal("Tanggal", app.FocusedName);
    }

    [AvaloniaFact]
    public async Task An_amount_that_cannot_be_read_is_not_taken_for_zero()
    {
        using var app = await StartAsync();
        var question = await AskAsync(app);
        foreach (var text in (string[])["banyak", " "])
        {
            app.Find<TextBox>("Uang sebenarnya di Bank").Focus(NavigationMethod.Tab);
            app.Type(text);
            Assert.Equal(("Belum terbaca", true), (question.Lines[0].DifferenceText, question.IsProblem));
            Assert.Contains("Ada nominal yang belum terbaca. Contoh: 94000 atau 94rb.", app.VisibleTexts);

            app.Click(app.Find<Button>("Samakan"));
            Assert.Equal((question, "Uang sebenarnya di Bank"), (app.ViewModel.Shell!.Dialog, app.FocusedName));
        }
    }

    [AvaloniaFact]
    public async Task The_page_with_wallets_shows_when_they_were_counted()
    {
        using var app = await StartAsync();
        app.Open("Dompet dan kategori");
        var page = Assert.IsType<CatalogViewModel>(app.ViewModel.Shell!.Current.Content);
        await app.WaitForAsync(() => page.Wallets.Count == 3);
        Assert.All(page.Wallets, wallet => Assert.Equal("Belum pernah", wallet.CheckedOn));

        await AskAsync(app);
        app.Click(app.Find<Button>("Samakan"));
        await app.WaitForAsync(() => page.Message == "Saldo di aplikasi sekarang sama dengan uang yang sebenarnya.");
        Assert.All(page.Wallets, wallet => Assert.Equal("Kamis, 18 Maret", wallet.CheckedOn));
        Assert.Contains(page.Expenses, line => line is { Name: "Tidak tercatat", Usage: "Belum dipakai" });
    }

    [AvaloniaFact]
    public async Task A_full_disk_keeps_the_question_open()
    {
        using var app = await StartAsync();
        var question = await AskAsync(app);
        await app.Vault.QueryAsync(connection => connection.Execute("PRAGMA query_only = 1"));
        app.Type("1jt");
        app.Find<Button>("Samakan").Focus(NavigationMethod.Tab);
        app.Press(Key.Enter);
        await app.WaitForAsync(() => question.IsProblem);
        Assert.StartsWith("Belum tersimpan karena datanya gagal ditulis.", question.Message, StringComparison.Ordinal);
        Assert.Equal((question, "1.000.000"), (app.ViewModel.Shell!.Dialog, question.Lines[0].Input));
        Assert.Equal("Uang sebenarnya di Bank", app.FocusedName);
    }

    [AvaloniaFact]
    public async Task Locking_also_removes_the_question()
    {
        using var app = await StartAsync();
        await AskAsync(app);
        app.Press(Key.L, RawInputModifiers.Control);
        app.Type(RunningApp.Password);
        app.Press(Key.Enter);
        await app.WaitForAsync(() => app.FocusedName == "Kategori");
        Assert.Null(app.ViewModel.Shell!.Dialog);
    }

    /// <summary>Presses the button on the page that is open.</summary>
    private static async Task<ReconcileViewModel> AskAsync(RunningApp app)
    {
        app.Find<Button>("Samakan saldo").Focus(NavigationMethod.Tab);
        app.Press(Key.Enter);
        await app.WaitForAsync(() => app.ViewModel.Shell!.Dialog is not null);
        return Assert.IsType<ReconcileViewModel>(app.ViewModel.Shell!.Dialog);
    }

    private static Task<RunningApp> StartAsync() => RunningApp.StartUnlockedAsync(today: new DateOnly(2027, 3, 18));
}
