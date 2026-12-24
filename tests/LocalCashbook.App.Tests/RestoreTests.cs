using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using LocalCashbook.App.ViewModels;
using LocalCashbook.Core.Contracts;
using LocalCashbook.Core.Storage;
using static LocalCashbook.App.Tests.LedgerSteps;

namespace LocalCashbook.App.Tests;

public class RestoreTests
{
    [AvaloniaFact]
    public async Task A_new_computer_starts_with_a_backup_with_only_the_keyboard()
    {
        using var old = await StartAsync();
        await old.Services.Backups.CopyToAsync(old.Files.PathOf("salinan.lcbackup"));

        using var app = new RunningApp(today: new DateOnly(2027, 3, 19));
        await TabToAsync(app, "Sudah punya backup? Pulihkan datanya");
        app.Press(Key.Enter);
        await app.WaitForAsync(() => app.FocusedName == "Pilih file backup");
        Assert.Contains("Belum ada backup otomatis di laptop ini. Pilih file backup dari flashdisk atau tempat lain.", app.VisibleTexts);

        app.Files.Choice = old.Files.PathOf("salinan.lcbackup");
        app.Press(Key.Enter);
        await app.WaitForAsync(() => app.FocusedName == "Kata sandi saat backup itu dibuat");
        Assert.Equal(["*.lcbackup"], app.Files.Asked);
        Assert.Contains("salinan.lcbackup, kemarin, pukul 08.00", app.VisibleTexts);
        app.Photograph("8-pulihkan-di-laptop-baru");

        app.Type(RunningApp.Password);
        app.Press(Key.Enter);
        await app.WaitForAsync(() => app.ViewModel.Shell is not null && app.Page.Rows.Count == old.Page.Rows.Count);
        Assert.Equal(old.Page.Rows.Select(row => row.Description), app.Page.Rows.Select(row => row.Description));
        Assert.Equal(old.Page.BalanceTotal, app.Page.BalanceTotal);
        Assert.Contains("Data sudah kembali seperti backup kemarin, pukul 08.00.", app.VisibleTexts);
        app.Photograph("8-sesudah-dipulihkan");

        await TabToAsync(app, "Tutup");
        app.Press(Key.Enter);
        Assert.Null(app.ViewModel.Shell!.Notice);
    }

    [AvaloniaFact]
    public async Task An_older_day_is_brought_back_from_the_settings()
    {
        using var app = await StartAsync();
        await LockAndUnlockAsync(app);
        app.Time.Advance(TimeSpan.FromDays(1));
        await RecordAsync(app, 19, "Makan", "Salah catat", wallet: 3, 99_000);
        await LockAndUnlockAsync(app);
        app.Time.Advance(TimeSpan.FromHours(2));

        app.Open("Pengaturan");
        await app.WaitForAsync(() => app.VisibleTexts.Contains("Terakhir hari ini, pukul 08.00. Tujuh salinan terakhir disimpan di laptop ini."));
        app.Click(app.Find<Button>("Pulihkan data"));
        await app.WaitForAsync(() => app.FocusedName == "Hari ini, pukul 08.00");
        app.Press(Key.Down);
        Assert.Equal("Kemarin, pukul 08.00", app.FocusedName);
        app.Photograph("8-pulihkan");

        var question = Assert.IsType<RestoreViewModel>(app.ViewModel.Shell!.Dialog);
        app.Press(Key.Enter);
        Assert.Equal(("Kata sandi saat backup itu dibuat", false), (app.FocusedName, question.IsProblem));
        app.Press(Key.Enter);
        Assert.Equal(("Ketik kata sandinya dulu.", true), (question.Message, question.IsProblem));
        app.Type("bukan yang ini");
        Assert.False(question.IsProblem);
        app.Press(Key.Enter);
        await app.WaitForAsync(() => question.IsProblem);
        Assert.StartsWith("Kata sandi ini tidak cocok.", question.Message, StringComparison.Ordinal);

        // What was typed is selected, so it can be typed over.
        app.Type(RunningApp.Password);
        app.Press(Key.Enter);
        await app.WaitForAsync(() => app.ViewModel.Shell!.Notice is not null && app.Page.CountText == "2 transaksi");
        Assert.Equal("Data sudah kembali seperti backup kemarin, pukul 08.00.", app.ViewModel.Shell!.Notice!.Text);
        Assert.DoesNotContain("Salah catat", app.Page.Rows.Select(row => row.Note));

        app.Open("Pengaturan");
        await app.WaitForAsync(() => app.VisibleTexts.Contains("Keamanan"));
        app.Click(app.Find<Button>("Pulihkan data"));
        await app.WaitForAsync(() => app.VisibleTexts.Contains("Hari ini, pukul 10.00 (sebelum dipulihkan)"));
        app.Press(Key.Escape);
        await app.WaitForAsync(() => app.ViewModel.Shell!.Dialog is null);
    }

    [AvaloniaFact]
    public async Task Something_else_than_a_backup_is_explained()
    {
        using var app = await StartAsync();
        app.Open("Pengaturan");
        await app.WaitForAsync(() => app.VisibleTexts.Contains("Keamanan"));
        app.Click(app.Find<Button>("Pulihkan data"));
        await app.WaitForAsync(() => app.FocusedName == "Hari ini, pukul 08.00");
        var question = Assert.IsType<RestoreViewModel>(app.ViewModel.Shell!.Dialog);

        app.Files.Choice = app.Files.PathOf("liburan.jpg");
        await File.WriteAllTextAsync(app.Files.Choice, "foto", TestContext.Current.CancellationToken);
        app.Click(app.Find<Button>("Pilih file lain"));
        await app.WaitForAsync(() => question.IsProblem);
        Assert.Equal("liburan.jpg bukan backup LocalCashbook, atau isinya rusak. Pilih file lain.", question.Message);
        Assert.Single(question.Rows);

        app.Files.Choice = null;
        app.Click(app.Find<Button>("Pilih file lain"));
        Assert.Single(question.Rows);
    }

    [AvaloniaFact]
    public async Task A_damaged_ledger_can_be_replaced_from_the_lock_screen()
    {
        var path = string.Empty;
        using var app = await StartAsync(folder => path = folder.Path);
        app.Press(Key.L, RawInputModifiers.Control);
        await File.WriteAllBytesAsync(Path.Combine(path, "ledger-1.db"), new byte[8192], TestContext.Current.CancellationToken);
        Assert.Empty(app.FindAll<Button>("Pulihkan dari backup"));

        app.Type(RunningApp.Password);
        app.Press(Key.Enter);
        await app.WaitForAsync(() => app.FindAll<Button>("Pulihkan dari backup").Count == 1);
        app.Photograph("8-file-rusak");
        app.Click(app.Find<Button>("Pulihkan dari backup"));
        await app.WaitForAsync(() => app.FocusedName == "Hari ini, pukul 08.00");

        // Changing one's mind leads back to where it started.
        app.Press(Key.Escape);
        await app.WaitForAsync(() => app.ViewModel.Screen is LockViewModel);
        app.Type(RunningApp.Password);
        app.Press(Key.Enter);
        await app.WaitForAsync(() => app.FindAll<Button>("Pulihkan dari backup").Count == 1);
        app.Click(app.Find<Button>("Pulihkan dari backup"));
        await app.WaitForAsync(() => app.FocusedName == "Hari ini, pukul 08.00");

        app.Press(Key.Tab);
        app.Press(Key.Tab);
        app.Type(RunningApp.Password);
        app.Press(Key.Enter);
        await app.WaitForAsync(() => app.ViewModel.Shell is not null && app.Page.CountText == "2 transaksi");
    }

    [AvaloniaFact]
    public async Task Missing_files_can_be_replaced_by_a_backup()
    {
        using var old = await StartAsync();
        await old.Services.Backups.CopyToAsync(old.Files.PathOf("salinan.lcbackup"));
        using var app = new RunningApp(folder => File.WriteAllText(Path.Combine(folder.Path, "ledger-1.db"), "a ledger without its keys"));
        app.Click(app.Find<Button>("Pulihkan dari backup"));
        await app.WaitForAsync(() => app.FocusedName == "Pilih file backup");
        app.Files.Choice = old.Files.PathOf("salinan.lcbackup");
        app.Press(Key.Enter);
        await app.WaitForAsync(() => app.FocusedName == "Kata sandi saat backup itu dibuat");
        app.Type(RunningApp.Password);
        app.Press(Key.Enter);
        await app.WaitForAsync(() => app.ViewModel.Shell is not null);
        Assert.Equal(VaultState.Unlocked, app.Vault.State);
    }

    private static async Task<RunningApp> StartAsync(Action<DataFolder>? prepare = null)
    {
        var app = await RunningApp.StartUnlockedAsync(today: new DateOnly(2027, 3, 18), prepare: prepare);
        await RecordAsync(app, 5, "Tempat tinggal", "Sewa kamar", wallet: 1, 1_200_000);
        await RecordAsync(app, 6, "Makan", "Bakso", wallet: 3, 20_000);
        return app;
    }

    private static async Task LockAndUnlockAsync(RunningApp app)
    {
        app.Press(Key.L, RawInputModifiers.Control);
        app.Type(RunningApp.Password);
        app.Press(Key.Enter);
        await app.WaitForAsync(() => app.ViewModel.Shell is not null && app.FocusedName == "Kategori");
    }

    private static async Task TabToAsync(RunningApp app, string name)
    {
        for (var i = 0; i < 20 && app.FocusedName != name; i++)
        {
            app.Press(Key.Tab);
        }

        Assert.Equal(name, app.FocusedName);
        await Task.CompletedTask;
    }
}
