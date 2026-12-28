using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using LocalCashbook.App.ViewModels;
using LocalCashbook.App.Views;
using LocalCashbook.Core.Contracts;
using LocalCashbook.Core.Storage;

namespace LocalCashbook.App.Tests;

public class LockTests
{
    private const string RecoveryKey = "K7QD-2MXF-9RTA-4HWN-8CPE-3VJB";

    private static LockViewModel Lock(RunningApp app) => Assert.IsType<LockViewModel>(app.ViewModel.Screen);

    [AvaloniaFact]
    public async Task A_wrong_password_is_explained_and_can_be_typed_over()
    {
        using var app = await StartLockedAsync();
        Assert.Equal("Kata sandi", app.FocusedName);
        Assert.Equal("Aplikasi terkunci sendiri kalau sedang tidak dipakai.", Lock(app).Message);

        app.Type("salah semua ini");
        app.Press(Key.Enter);
        await app.WaitForAsync(() => Lock(app).IsProblem);
        Assert.StartsWith("Kata sandi salah.", Lock(app).Message, StringComparison.Ordinal);
        app.Photograph("5-kata-sandi-salah");

        // The wrong text is selected, so typing replaces it.
        app.Type(RunningApp.Password);
        Assert.Equal(RunningApp.Password, Lock(app).Password);
        app.Press(Key.Enter);
        await app.WaitForAsync(() => app.ViewModel.Screen is ShellViewModel);
    }

    [AvaloniaFact]
    public async Task Five_wrong_passwords_show_a_countdown_but_the_recovery_key_still_works()
    {
        using var app = await StartLockedAsync();
        for (var i = 0; i < Vault.AttemptsBeforePause; i++)
        {
            app.Type("salah semua ini");
            await Lock(app).SubmitCommand.ExecuteAsync(null);
            app.Update();
        }

        Assert.True(Lock(app).IsPaused);
        Assert.False(Lock(app).SubmitCommand.CanExecute(null));
        Assert.Equal("Kata sandi sudah 5 kali salah. Coba lagi dalam 60 detik.", Lock(app).Message);
        app.Photograph("5-jeda-satu-menit");

        Lock(app).SwitchModeCommand.Execute(null);
        Assert.False(Lock(app).IsPaused);
        Lock(app).SwitchModeCommand.Execute(null);
        Assert.True(Lock(app).IsPaused);

        app.Time.Advance(Vault.PauseLength);
        await app.WaitForAsync(() => !Lock(app).IsPaused);
        Assert.False(Lock(app).IsProblem);
    }

    [AvaloniaFact]
    public async Task A_forgotten_password_is_replaced_with_the_recovery_key()
    {
        using var app = await StartLockedAsync();
        Lock(app).SwitchModeCommand.Execute(null);
        app.Update();
        Assert.Equal("Kunci pemulihan", app.FocusedName);
        app.Photograph("6-kunci-pemulihan");

        app.Type("K7QD 2MXF");
        app.Press(Key.Enter);
        Assert.StartsWith("Kunci pemulihan belum lengkap.", Lock(app).Message, StringComparison.Ordinal);

        app.Type("k7qd 2mxf 9rta 4hwn 8cpe 3vjb");
        app.Press(Key.Enter);
        await app.WaitForAsync(() => Lock(app).IsNewPasswordMode);
        Assert.Equal("Kata sandi baru, minimal 10 karakter", app.FocusedName);
        app.Photograph("7-kata-sandi-baru");

        app.Type("teh manis dua teko");
        app.Press(Key.Enter);
        app.Type("teh manis dua teko");
        app.Press(Key.Enter);
        await app.WaitForAsync(() => app.ViewModel.Screen is ShellViewModel);

        app.Vault.Lock();
        Assert.Equal(UnlockResult.WrongSecret, await app.Vault.UnlockAsync(RunningApp.Password));
        Assert.Equal(UnlockResult.Success, await app.Vault.UnlockAsync("teh manis dua teko"));
    }

    [AvaloniaFact]
    public async Task The_app_locks_itself_after_five_minutes_without_input()
    {
        using var app = await RunningApp.StartUnlockedAsync();

        app.Time.Advance(TimeSpan.FromMinutes(4));
        app.Window.MouseMove(new Avalonia.Point(300, 300));
        app.Time.Advance(TimeSpan.FromMinutes(4));
        app.AutoLock.Check();
        Assert.Equal(VaultState.Unlocked, app.Vault.State);

        app.Press(Key.Tab);
        app.Time.Advance(TimeSpan.FromMinutes(5));
        app.AutoLock.Check();
        app.Update();
        Assert.Equal(VaultState.Locked, app.Vault.State);
        Assert.IsType<LockViewModel>(app.ViewModel.Screen);
    }

    [AvaloniaFact]
    public async Task The_app_looks_at_the_clock_by_itself()
    {
        using var app = await RunningApp.StartUnlockedAsync();
        using var autoLock = new AutoLock(app.Vault, app.Time);
        app.Time.Advance(TimeSpan.FromMinutes(5));
        await app.WaitForAsync(() => app.ViewModel.Screen is LockViewModel);
    }

    [AvaloniaFact]
    public async Task A_clock_that_is_set_back_does_not_keep_the_app_open_for_longer()
    {
        using var app = await RunningApp.StartUnlockedAsync();

        app.Time.Advance(TimeSpan.FromHours(-3));
        app.AutoLock.Check();
        app.Time.Advance(TimeSpan.FromMinutes(5));
        app.AutoLock.Check();
        Assert.Equal(VaultState.Locked, app.Vault.State);
    }

    [AvaloniaFact]
    public async Task Every_page_in_the_menu_can_be_reached_with_the_arrow_keys()
    {
        using var app = await RunningApp.StartUnlockedAsync();
        var shell = Assert.IsType<ShellViewModel>(app.ViewModel.Screen);
        app.Find<ListBox>("Menu utama").ContainerFromIndex(0)!.Focus();

        foreach (var page in shell.Pages.Skip(1))
        {
            app.Press(Key.Down);
            Assert.Equal(page, shell.Current);
        }

        app.Photograph("8-pengaturan");
    }

    [AvaloniaFact]
    public void Missing_files_are_reported_together_with_the_place_to_look()
    {
        var path = string.Empty;
        using var app = new RunningApp(folder =>
        {
            path = folder.Path;
            File.WriteAllText(Path.Combine(path, "ledger-1.db"), "a ledger without its keys");
        });

        Assert.IsType<UnreadableViewModel>(app.ViewModel.Screen);
        Assert.Contains("File data tidak lengkap", app.VisibleTexts);
        Assert.Contains(path, app.VisibleTexts);
        app.Photograph("9-file-tidak-lengkap");

        app.Click(app.Find<Button>("Buka folder data"));
        Assert.Equal([path], app.Files.Shown);
    }

    [AvaloniaFact]
    public void The_notice_that_the_app_is_already_open_closes_with_Enter()
    {
        var notice = new AlreadyOpenWindow();
        var isClosed = false;
        notice.Closed += (_, _) => isClosed = true;
        notice.Show();
        Dispatcher.UIThread.RunJobs();

        notice.KeyPress(Key.Enter, RawInputModifiers.None, PhysicalKey.None, null);
        Assert.True(isClosed);
    }

    private static async Task<RunningApp> StartLockedAsync()
    {
        var app = await RunningApp.StartUnlockedAsync(RecoveryKey);
        app.Press(Key.L, RawInputModifiers.Control);
        Assert.Equal(VaultState.Locked, app.Vault.State);
        return app;
    }
}
