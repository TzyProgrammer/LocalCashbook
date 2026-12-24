using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using LocalCashbook.App.ViewModels;
using LocalCashbook.Core.Contracts;
using static LocalCashbook.App.Tests.LedgerSteps;

namespace LocalCashbook.App.Tests;

public class TrashTests
{
    [AvaloniaFact]
    public async Task What_was_deleted_comes_back_with_only_the_keyboard()
    {
        using var app = await RunningApp.StartUnlockedAsync(today: new DateOnly(2027, 3, 18));
        await RecordAsync(app, 5, "Tempat tinggal", "Sewa kamar", wallet: 1, 1_200_000);
        await RecordAsync(app, 6, "Makan", string.Empty, wallet: 3, 20_000);
        Assert.Null((await app.Ledger.AddTransferAsync(new NewTransfer(new DateOnly(2027, 3, 7), 300_000, 1, 2, 1_000, string.Empty))).Reason);
        await app.Page.LoadAsync();
        var before = (app.Page.BalanceTotal, app.Page.CountText);
        await DeleteAllAsync(app);
        Assert.Equal("2.200.000", app.Page.BalanceTotal);

        app.Open("Pengaturan");
        await app.WaitForAsync(() => app.VisibleTexts.Contains("3 transaksi. Dihapus permanen 30 hari setelah masuk ke sini."));
        app.Photograph("8-pengaturan-tempat-sampah");
        app.Find<Button>("Lihat isi").Focus();
        app.Press(Key.Enter);

        // The last one that was deleted is on top. A transfer brings its fee along.
        await app.WaitForAsync(() => app.FocusedName == "Sewa kamar, Tempat tinggal, Rp1.200.000, 5 Maret 2027");
        app.Photograph("8-tempat-sampah");
        Assert.Contains("17 April", app.VisibleTexts);
        app.Press(Key.Down);
        Assert.Equal("Makan, Makan, Rp20.000, 6 Maret 2027", app.FocusedName);
        app.Press(Key.Down);
        Assert.Equal("Bank ke E-wallet, Transfer, Rp300.000, 7 Maret 2027", app.FocusedName);
        app.Press(Key.Enter);
        await app.WaitForAsync(() => app.VisibleTexts.Contains("Bank ke E-wallet, Rp300.000, sudah kembali ke buku kas."));
        Assert.Equal("Makan, Makan, Rp20.000, 6 Maret 2027", app.FocusedName);
        app.Press(Key.Up);
        app.Press(Key.Enter);
        await app.WaitForAsync(() => app.FocusedName == "Makan, Makan, Rp20.000, 6 Maret 2027");
        app.Press(Key.Enter);
        await app.WaitForAsync(() => app.FocusedName == "Tutup");
        Assert.Contains("Tempat sampah kosong.", app.VisibleTexts);
        app.Photograph("8-tempat-sampah-kosong");

        app.Press(Key.Enter);
        await app.WaitForAsync(() => app.ViewModel.Shell!.Dialog is null && app.VisibleTexts.Contains("Kosong. Transaksi yang dihapus disimpan di sini selama 30 hari."));
        Assert.Equal("Lihat isi", app.FocusedName);
        app.Open("Buku kas");
        await app.WaitForAsync(() => app.Page.Rows.Count == 4);
        Assert.Equal(before, (app.Page.BalanceTotal, app.Page.CountText));
        Assert.Equal((false, "Baris kuning siap diisi. Nominal boleh ditulis 25rb atau 1,2jt."), (app.Page.CanUndo, app.Page.Message));
    }

    [AvaloniaFact]
    public async Task After_thirty_days_nothing_is_left_of_it()
    {
        using var app = await RunningApp.StartUnlockedAsync(today: new DateOnly(2027, 3, 18));
        await RecordAsync(app, 6, "Makan", "Bakso", wallet: 3, 20_000);
        await DeleteAllAsync(app);

        app.Time.Advance(TimeSpan.FromDays(29));
        await LockAndUnlockAsync(app);
        Assert.Single(await app.Ledger.GetTrashAsync());

        app.Time.Advance(TimeSpan.FromDays(1));
        await LockAndUnlockAsync(app);
        await app.WaitForAsync(() => app.ViewModel.Shell!.Pages[^1].Content is SettingsViewModel);
        for (var i = 0; i < 100 && (await app.Ledger.GetTrashAsync()).Count > 0; i++)
        {
            await Task.Delay(20, TestContext.Current.CancellationToken);
        }

        Assert.Empty(await app.Ledger.GetTrashAsync());
    }

    private static async Task DeleteAllAsync(RunningApp app)
    {
        app.Open("Buku kas");
        while (app.Page.Rows.Count > 0)
        {
            var count = app.Page.Rows.Count;
            app.Page.SelectedRow = app.Page.Rows[0];
            await app.Page.DeleteCommand.ExecuteAsync(null);
            await app.WaitForAsync(() => app.Page.Rows.Count < count);
            Assert.EndsWith("ke tempat sampah.", app.Page.Message, StringComparison.Ordinal);
            app.Time.Advance(TimeSpan.FromMinutes(1));
        }
    }

    private static async Task LockAndUnlockAsync(RunningApp app)
    {
        app.Press(Key.L, RawInputModifiers.Control);
        app.Type(RunningApp.Password);
        app.Press(Key.Enter);
        await app.WaitForAsync(() => app.ViewModel.Shell is not null && app.FocusedName == "Kategori");
    }
}
