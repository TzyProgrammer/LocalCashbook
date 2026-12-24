using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using LocalCashbook.App.ViewModels;
using LocalCashbook.Core.Contracts;
using LocalCashbook.Core.Storage;
using static LocalCashbook.App.Tests.LedgerSteps;

namespace LocalCashbook.App.Tests;

public class CatalogPageTests
{
    private static readonly DateOnly Thursday = new(2027, 3, 18);

    [AvaloniaFact]
    public async Task A_wallet_can_be_added_and_corrected_with_only_the_keyboard()
    {
        using var app = await StartAsync();
        var page = await OpenCatalogAsync(app);
        app.Photograph("7-dompet-dan-kategori");

        app.Press(Key.Tab);
        Assert.Equal("Tambah dompet", app.FocusedName);
        app.Press(Key.Enter);
        Assert.Equal(("Nama dompet", "Isi saldo awal 0 kalau uangnya akan dipindahkan dari dompet lain."), (app.FocusedName, page.Message));
        app.Type("Tabungan");
        app.Press(Key.Tab);
        Assert.Equal("Jenis", app.FocusedName);
        app.Press(Key.Tab);
        Assert.Equal("Saldo awal", app.FocusedName);
        app.Type("1,5jt");
        app.Photograph("7-dompet-baru");
        app.Press(Key.Enter);
        await app.WaitForAsync(() => page.Message == "Dompet Tabungan tersimpan.");
        Assert.Equal(("Ubah Tabungan", "3.700.000", "3.700.000"), (app.FocusedName, page.OpeningTotal, page.BalanceTotal));

        // The keyboard is on the button of the new line, so a mistake can be corrected right away.
        app.Press(Key.Enter);
        Assert.Equal(("Nama dompet", "Mengubah saldo awal ikut mengubah semua saldo setelahnya."), (app.FocusedName, page.Message));
        app.Press(Key.Enter);
        Assert.Equal("Saldo awal", app.FocusedName);
        app.Type("1jt");
        Assert.Equal("1.000.000", page.Wallets[3].BalancePreview);
        app.Press(Key.Enter);
        await app.WaitForAsync(() => page.BalanceTotal == "3.200.000");
        Assert.Equal(("Ubah Tabungan", "Dompet Tabungan tersimpan."), (app.FocusedName, page.Message));

        // The ledger can use it as well.
        app.Press(Key.N, RawInputModifiers.Control);
        await app.WaitForAsync(() => app.FocusedName == "Kategori");
        Assert.Equal(["Bank", "E-wallet", "Tunai", "Tabungan"], app.Page.Draft.Wallets.Select(wallet => wallet.Name));
        Assert.Equal("3.200.000", app.Page.BalanceTotal);
    }

    [AvaloniaFact]
    public async Task A_category_can_be_added_renamed_archived_and_used_again_with_only_the_keyboard()
    {
        using var app = await StartAsync();
        await RecordAsync(app, 18, "Hiburan", "Bioskop", wallet: 3, 45_000);
        var page = await OpenCatalogAsync(app);
        var add = app.FindAll<Button>("Tambah kategori")[0];
        add.Focus(NavigationMethod.Tab);

        app.Press(Key.Enter);
        Assert.Equal("Nama kategori", app.FocusedName);
        app.Type("Hewan");
        app.Press(Key.Enter);
        await app.WaitForAsync(() => page.Message == "Kategori Hewan ditambahkan.");
        Assert.Equal("Ubah Hewan", app.FocusedName);

        app.Press(Key.Enter);
        app.Type("Kucing");
        app.Press(Key.Enter);
        await app.WaitForAsync(() => page.Message == "Nama kategorinya sekarang Kucing.");

        // A category with transactions disappears from the ledger, but not from its transactions.
        app.Find<Button>("Ubah Hiburan").Focus(NavigationMethod.Tab);
        app.Press(Key.Enter);
        app.Press(Key.Tab);
        Assert.Equal("Arsipkan", app.FocusedName);
        app.Press(Key.Enter);
        await app.WaitForAsync(() => page.Message == "Hiburan diarsipkan. Transaksi lamanya tetap ada.");
        Assert.Equal(("Hiburan", "Diarsipkan"), (page.Expenses[^1].Name, page.Expenses[^1].Usage));
        Assert.Equal("Pakai lagi", app.FocusedName);
        app.Photograph("7-kategori-diarsipkan");

        var old = Assert.Single(app.Page.Rows);
        app.Open("Buku kas");
        await app.WaitForAsync(() => app.Page.Rows is [var row] && row != old);
        Assert.Equal("Hiburan", app.Page.Rows[0].Category);
        app.Find<TextBox>("Kategori").Focus(NavigationMethod.Tab);
        app.Type("hib");
        Assert.Empty(app.Page.Draft.Suggestions);

        await OpenCatalogAsync(app);
        app.Find<Button>("Pakai lagi").Focus(NavigationMethod.Tab);
        app.Press(Key.Enter);
        await app.WaitForAsync(() => page.Message == "Hiburan bisa dipilih lagi.");
        Assert.Equal(("Ubah Hiburan", "1 transaksi"), (app.FocusedName, page.Expenses.Single(line => line.Name == "Hiburan").Usage));
    }

    [AvaloniaFact]
    public async Task What_cannot_be_saved_is_explained_and_stays_as_it_was_typed()
    {
        using var app = await StartAsync();
        var page = await OpenCatalogAsync(app);

        page.AddWalletCommand.Execute(null);
        app.Update();
        app.Press(Key.Enter);
        app.Press(Key.Enter);
        await ExpectAsync("Beri nama dulu.", "Nama dompet");
        app.Type("bank");
        app.Press(Key.Enter);
        app.Type("sejuta");
        app.Press(Key.Enter);
        await ExpectAsync("Saldo awal bank belum terbaca. Tulis misalnya 200rb, 2jt, atau 250.000.", "Saldo awal");
        app.Press(Key.A, RawInputModifiers.Control);
        app.Type("0");
        app.Press(Key.Enter);
        await ExpectAsync("Sudah ada dompet bernama bank.", "Nama dompet");
        Assert.Equal(("bank", "0"), (page.Wallets[3].NameInput, page.Wallets[3].OpeningInput));

        // Escape forgets the new line. The three wallets are still the same.
        app.Press(Key.Escape);
        Assert.Equal((3, string.Empty, "Tambah dompet"), (page.Wallets.Count, page.Message, app.FocusedName));

        page.EditCommand.Execute(page.Expenses[0]);
        app.Update();
        app.Type("belanja");
        app.Press(Key.Enter);
        await ExpectAsync("Kategori belanja sudah ada. Kalau sedang diarsipkan, tekan Pakai lagi di barisnya.", "Nama kategori");
        app.Press(Key.Escape);
        Assert.Equal(("Makan", "Makan", "Ubah Makan"), (page.Expenses[0].Name, page.Expenses[0].NameInput, app.FocusedName));

        async Task ExpectAsync(string message, string field)
        {
            await app.WaitForAsync(() => page.Message == message);
            Assert.Equal((true, field), (page.IsProblem, app.FocusedName));
        }
    }

    [AvaloniaFact]
    public async Task Only_one_line_is_changed_at_a_time()
    {
        using var app = await StartAsync();
        var page = await OpenCatalogAsync(app);

        app.Click(app.Find<Button>("Ubah Tunai"));
        app.Type("Laci");
        app.Click(app.Find<Button>("Ubah Makan"));
        Assert.Equal((false, "Tunai"), (page.Wallets[2].IsEditing, page.Wallets[2].NameInput));

        app.Click(app.FindAll<Button>("Tambah kategori")[1]);
        Assert.Equal((false, true), (page.Expenses[0].IsEditing, page.Incomes[0].IsNew));
        app.Click(app.Find<Button>("Tambah dompet"));
        Assert.Equal((5, true), (page.Incomes.Count, page.Wallets[3].IsNew));
        app.Click(app.Find<Button>("Batal"));
        Assert.Equal(3, page.Wallets.Count);

        // Leaving the page also leaves the line, together with what was said about it.
        app.Click(app.Find<Button>("Ubah Bank"));
        Assert.NotEmpty(page.Message);
        app.Open("Buku kas");
        await OpenCatalogAsync(app);
        Assert.Equal((false, string.Empty), (page.Wallets[0].IsEditing, page.Message));
    }

    [AvaloniaFact]
    public async Task A_full_disk_does_not_lose_the_line_that_was_typed()
    {
        using var app = await StartAsync();
        var page = await OpenCatalogAsync(app);
        await app.Vault.QueryAsync(connection => connection.Execute("PRAGMA query_only = 1"));

        page.AddWalletCommand.Execute(null);
        app.Update();
        app.Type("Tabungan");
        app.Press(Key.Enter);
        app.Press(Key.Enter);
        await app.WaitForAsync(() => page.IsProblem);
        Assert.StartsWith("Belum tersimpan karena datanya gagal ditulis.", page.Message, StringComparison.Ordinal);
        Assert.Equal("Tabungan", page.Wallets[3].NameInput);
    }

    private static async Task<CatalogViewModel> OpenCatalogAsync(RunningApp app)
    {
        var page = app.ViewModel.Shell!.Pages.Select(link => link.Content).OfType<CatalogViewModel>().Single();
        var old = page.Wallets.FirstOrDefault();
        app.Open("Dompet dan kategori");
        await app.WaitForAsync(() => page.Wallets.FirstOrDefault() is { } wallet && wallet != old);
        return page;
    }

    private static Task<RunningApp> StartAsync() => RunningApp.StartUnlockedAsync(today: Thursday);
}
