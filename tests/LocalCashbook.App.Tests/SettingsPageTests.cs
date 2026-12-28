using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using LocalCashbook.App.ViewModels;
using LocalCashbook.Core.Contracts;
using LocalCashbook.Core.Storage;

namespace LocalCashbook.App.Tests;

public class SettingsPageTests
{
    private const string OtherPassword = "teh manis dua teko";

    [AvaloniaFact]
    public async Task The_password_is_changed_with_only_the_keyboard()
    {
        using var app = await StartAsync();
        var page = await OpenSettingsAsync(app);
        app.Photograph("8-pengaturan");
        app.Press(Key.Tab);
        Assert.Equal("Ganti kata sandi", app.FocusedName);
        app.Press(Key.Enter);
        await app.WaitForAsync(() => app.FocusedName == "Kata sandi sekarang");
        var question = Assert.IsType<ChangePasswordViewModel>(app.ViewModel.Shell!.Dialog);

        app.Press(Key.Enter);
        Assert.Equal("Ketik kata sandi yang sekarang dulu.", question.Problem);
        app.Type("bukan yang ini");
        app.Press(Key.Enter);
        Assert.Equal("Kata sandi baru, minimal 10 karakter", app.FocusedName);
        app.Type("pendek");
        app.Press(Key.Enter);
        Assert.Equal("Ulangi kata sandi baru", app.FocusedName);
        app.Press(Key.Enter);
        Assert.Equal(("Kata sandi minimal 10 karakter.", "Kata sandi baru, minimal 10 karakter"), (question.Problem, app.FocusedName));

        app.Type(OtherPassword);
        app.Press(Key.Enter);
        app.Type("teh tawar");
        app.Press(Key.Enter);
        Assert.Equal(("Kedua kata sandi belum sama.", "Ulangi kata sandi baru"), (question.Problem, app.FocusedName));
        app.Type(OtherPassword);
        app.Press(Key.Enter);
        await app.WaitForAsync(() => question.Problem is not null);
        Assert.Equal(("Kata sandi yang sekarang salah. Periksa Caps Lock, lalu coba lagi.", "Kata sandi sekarang"), (question.Problem, app.FocusedName));
        app.Photograph("8-ganti-kata-sandi");

        app.Type(RunningApp.Password);
        app.Press(Key.Enter);
        await app.WaitForAsync(() => page.Message.Length > 0);
        Assert.Equal("Kata sandi sudah diganti. Backup yang lama tetap dibuka dengan kata sandi lama.", page.Message);
        Assert.Equal("Ganti kata sandi", app.FocusedName);

        app.Vault.Lock();
        Assert.Equal(UnlockResult.WrongSecret, await app.Vault.UnlockAsync(RunningApp.Password));
        Assert.Equal(UnlockResult.Success, await app.Vault.UnlockAsync(OtherPassword));
    }

    [AvaloniaFact]
    public async Task A_new_recovery_key_replaces_the_old_one_only_after_it_has_been_written_down()
    {
        const string oldKey = "K7QD-2MXF-9RTA-4HWN-8CPE-3VJB";
        using var app = await StartAsync(oldKey);
        var page = await OpenSettingsAsync(app);
        Assert.Equal("Dibuat 18 Maret 2027. Kunci lama tidak berlaku lagi setelah kamu membuat yang baru.", page.RecoveryKeyText);
        app.Time.Advance(TimeSpan.FromDays(1));

        app.Click(app.Find<Button>("Buat kunci baru"));
        await app.WaitForAsync(() => app.FocusedName == "Ketik kelompok terakhir untuk memastikan sudah tercatat");
        var question = Assert.IsType<RenewRecoveryKeyViewModel>(app.ViewModel.Shell!.Dialog);
        app.Photograph("8-kunci-pemulihan-baru");
        app.Type("ZZZZ");
        app.Press(Key.Enter);
        Assert.StartsWith("Belum cocok.", question.Problem, StringComparison.Ordinal);
        Assert.Equal(UnlockResult.Success, await app.Vault.CheckRecoveryKeyAsync(oldKey));

        app.Type(question.Key.Groups[^1].ToLowerInvariant());
        app.Press(Key.Enter);
        Assert.Equal(("Kata sandi", null), (app.FocusedName, question.Problem));
        app.Type("bukan yang ini");
        app.Press(Key.Enter);
        await app.WaitForAsync(() => question.Problem is not null);
        Assert.Equal("Kata sandi salah. Periksa Caps Lock, lalu coba lagi.", question.Problem);
        app.Type(RunningApp.Password);
        app.Press(Key.Enter);
        await app.WaitForAsync(() => page.Message.Length > 0);

        Assert.StartsWith("Dibuat 19 Maret 2027.", page.RecoveryKeyText, StringComparison.Ordinal);
        Assert.Equal(UnlockResult.WrongSecret, await app.Vault.CheckRecoveryKeyAsync(oldKey));
        Assert.Equal(UnlockResult.Success, await app.Vault.CheckRecoveryKeyAsync(question.Key.Text));
    }

    [AvaloniaFact]
    public async Task The_automatic_lock_follows_the_choice_of_the_owner()
    {
        using var app = await StartAsync();
        var page = await OpenSettingsAsync(app);
        Assert.Equal("Setelah 5 menit", page.AutoLock?.Text);
        app.Find<ComboBox>("Kunci otomatis").Focus();
        app.Press(Key.Down);
        await app.WaitForAsync(() => app.AutoLock.Delay == TimeSpan.FromMinutes(15));
        app.Time.Advance(TimeSpan.FromMinutes(14));
        app.AutoLock.Check();
        Assert.Equal(VaultState.Unlocked, app.Vault.State);
        app.Time.Advance(TimeSpan.FromMinutes(1));
        app.AutoLock.Check();
        Assert.Equal(VaultState.Locked, app.Vault.State);

        // Another start of the application only knows it after opening the ledger.
        app.AutoLock.Delay = TimeSpan.FromMinutes(5);
        app.Update();
        app.Type(RunningApp.Password);
        app.Press(Key.Enter);
        await app.WaitForAsync(() => app.AutoLock.Delay == TimeSpan.FromMinutes(15));
        Assert.Equal("Setelah 15 menit", (await OpenSettingsAsync(app)).AutoLock?.Text);
    }

    [AvaloniaFact]
    public async Task A_backup_is_copied_to_where_the_owner_wants_it()
    {
        using var app = await StartAsync();
        var page = await OpenSettingsAsync(app);
        Assert.StartsWith("Belum pernah disalin.", page.ElsewhereText, StringComparison.Ordinal);

        app.Click(app.Find<Button>("Salin sekarang"));
        Assert.Equal((string.Empty, "LocalCashbook 2027-03-18.lcbackup"), (page.Message, Assert.Single(app.Files.Asked)));

        app.Files.Choice = app.Files.PathOf(Path.Combine("tercabut", "salinan.lcbackup"));
        app.Click(app.Find<Button>("Salin sekarang"));
        await app.WaitForAsync(() => page.IsProblem);
        Assert.StartsWith("Salinan belum dibuat", page.Message, StringComparison.Ordinal);

        app.Files.Choice = app.Files.PathOf("salinan.lcbackup");
        app.Click(app.Find<Button>("Salin sekarang"));
        await app.WaitForAsync(() => page.Message.StartsWith("Salinan tersimpan di", StringComparison.Ordinal));
        Assert.StartsWith("Terakhir disalin hari ini, pukul 08.00.", page.ElsewhereText, StringComparison.Ordinal);
        Assert.NotNull(await app.Services.Backups.FindAsync(app.Files.Choice));
        Assert.False(page.IsProblem);
        app.Photograph("8-salinan-tersimpan");
    }

    [AvaloniaFact]
    public async Task A_week_after_the_last_copy_the_owner_is_reminded_until_there_is_a_new_one()
    {
        using var app = await StartAsync();
        Assert.Null(app.ViewModel.Shell!.Notice);
        app.Time.Advance(TimeSpan.FromDays(7));
        await LockAndUnlockAsync(app);
        await app.WaitForAsync(() => app.ViewModel.Shell!.Notice is not null);
        Assert.Contains("Backup-mu belum pernah disalin ke luar laptop. Kalau laptopnya rusak, catatannya ikut hilang.", app.VisibleTexts);
        app.Photograph("8-pengingat");

        app.Click(app.Find<Button>("Nanti"));
        Assert.Null(app.ViewModel.Shell!.Notice);
        await app.WaitForAsync(() => !app.ViewModel.Shell!.PostponeReminderCommand.IsRunning);
        await LockAndUnlockAsync(app);
        await Task.Delay(200, TestContext.Current.CancellationToken);
        Assert.Null(app.ViewModel.Shell!.Notice);

        app.Time.Advance(TimeSpan.FromDays(1));
        await LockAndUnlockAsync(app);
        await app.WaitForAsync(() => app.ViewModel.Shell!.Notice is not null);
        app.Files.Choice = app.Files.PathOf("salinan.lcbackup");
        app.Click(app.Find<Button>("Salin sekarang"));
        await app.WaitForAsync(() => app.ViewModel.Shell!.Notice is null);
        Assert.Equal("Pengaturan", app.ViewModel.Shell!.Current.Title);
        Assert.True(File.Exists(app.Files.Choice));

        app.Time.Advance(TimeSpan.FromDays(7));
        await LockAndUnlockAsync(app);
        await app.WaitForAsync(() => app.VisibleTexts.Contains("Sudah seminggu sejak backup terakhir disalin ke luar laptop."));
        await OpenSettingsAsync(app);
        var toggle = app.Find<ToggleButton>("Pengingat mingguan");
        Assert.Equal((true, "Aktif"), (toggle.IsChecked, toggle.Content));
        toggle.Focus();
        app.Press(Key.Space);
        await app.WaitForAsync(() => app.ViewModel.Shell!.Notice is null);
        Assert.Equal((false, "Mati"), (toggle.IsChecked, toggle.Content));
    }

    [AvaloniaFact]
    public async Task An_automatic_backup_that_fails_is_not_kept_silent()
    {
        var path = string.Empty;
        using var app = await StartAsync(prepare: folder =>
        {
            // A file with the name of the folder makes writing impossible, like a full disk does.
            path = Path.Combine(folder.Path, "backups");
            File.WriteAllText(path, string.Empty);
        });
        await app.WaitForAsync(() => app.ViewModel.Shell!.Notice is { IsProblem: true });
        Assert.StartsWith("Backup otomatis gagal dibuat.", app.ViewModel.Shell!.Notice!.Text, StringComparison.Ordinal);

        File.Delete(path);
        await LockAndUnlockAsync(app);
        await Task.Delay(200, TestContext.Current.CancellationToken);
        Assert.Null(app.ViewModel.Shell!.Notice);
        Assert.Single(await app.Services.Backups.ListAsync());
    }

    private static Task<RunningApp> StartAsync(string? recoveryKey = null, Action<DataFolder>? prepare = null) =>
        RunningApp.StartUnlockedAsync(recoveryKey, new DateOnly(2027, 3, 18), prepare);

    private static async Task<SettingsViewModel> OpenSettingsAsync(RunningApp app)
    {
        app.Open("Pengaturan");
        var page = Assert.IsType<SettingsViewModel>(app.ViewModel.Shell!.Current.Content);
        await app.WaitForAsync(() => page.IsLoaded);
        return page;
    }

    private static async Task LockAndUnlockAsync(RunningApp app)
    {
        app.Press(Key.L, RawInputModifiers.Control);
        app.Type(RunningApp.Password);
        app.Press(Key.Enter);
        await app.WaitForAsync(() => app.ViewModel.Shell is not null && app.FocusedName == "Kategori");
    }
}
