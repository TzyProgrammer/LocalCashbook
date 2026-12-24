using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using LocalCashbook.App.ViewModels;
using LocalCashbook.Core.Contracts;
using LocalCashbook.Core.Storage;
using static LocalCashbook.App.Tests.LedgerSteps;

namespace LocalCashbook.App.Tests;

public class DemoTests
{
    [AvaloniaFact]
    public async Task The_own_ledger_is_locked_and_stays_the_same_while_the_demo_shows_every_page()
    {
        var path = string.Empty;
        using var app = await RunningApp.StartUnlockedAsync(today: new DateOnly(2027, 3, 18), prepare: folder => path = folder.Path);
        await RecordAsync(app, 6, "Makan", "Bakso rahasia", wallet: 3, 20_000);
        app.Open("Pengaturan");
        await app.WaitForAsync(() => app.VisibleTexts.Contains("Mode demo"));
        var toggle = app.Find<ToggleButton>("Mode demo");
        Assert.Equal((false, "Mati"), (toggle.IsChecked, toggle.Content));
        toggle.Focus();
        app.Press(Key.Space);
        await WaitForDemoAsync(app);
        Assert.Equal((VaultState.Locked, "LocalCashbook (mode demo)"), (app.Vault.State, app.Window.Title));
        Assert.Contains("Ini mode demo. Semua datanya karangan, dan yang kamu ubah di sini tidak disimpan.", app.VisibleTexts);
        var before = FilesIn(path);

        // Everything can be tried out. Closing the notice gives the keyboard back to the yellow line.
        app.Click(app.Find<Button>("Tutup"));
        await WriteAsync(app, "mak", "Rendang", "25rb");
        Assert.Contains("Rendang", app.VisibleTexts);
        app.Press(Key.Z, RawInputModifiers.Control);
        await app.WaitForAsync(() => !app.VisibleTexts.Contains("Rendang"));
        await TransferAsync(app, "50rb", "0");
        foreach (var page in app.ViewModel.Shell!.Pages)
        {
            app.Open(page.Title);
            await Task.Delay(200, TestContext.Current.CancellationToken);
            app.Photograph($"0-demo-{page.Title}");
            Assert.DoesNotContain("Bakso rahasia", app.VisibleTexts);
        }

        Assert.Empty(app.FindAll<Button>("Ganti kata sandi"));
        Assert.Empty(app.FindAll<Button>("Salin sekarang"));
        app.Click(app.Find<Button>("Lihat isi"));
        await app.WaitForAsync(() => app.ViewModel.Shell.Dialog is TrashViewModel { Rows.Count: 2 });
        app.Press(Key.Escape);
        await app.WaitForAsync(() => app.ViewModel.Shell.Dialog is null);

        app.Files.Choice = app.Files.PathOf("contoh.xlsx");
        app.Open("Laporan");
        await app.WaitForAsync(() => app.VisibleTexts.Contains("Laporan keuangan Maret 2027"));
        app.Click(app.Find<RadioButton>("Excel"));
        app.Click(app.Find<Button>("Simpan laporan Excel"));
        await app.WaitForAsync(() => File.Exists(app.Files.Choice));

        app.Time.Advance(TimeSpan.FromHours(1));
        app.AutoLock.Check();
        Assert.True(app.ViewModel.Shell.IsDemo);
        Assert.Equal(before, FilesIn(path));

        app.Press(Key.L, RawInputModifiers.Control);
        Assert.IsType<LockViewModel>(app.ViewModel.Screen);
        Assert.NotEqual("LocalCashbook (mode demo)", app.Window.Title);
        app.Type(RunningApp.Password);
        app.Press(Key.Enter);
        await app.WaitForAsync(() => app.VisibleTexts.Contains("Bakso rahasia"));
        Assert.Equal((1, "2.180.000"), (app.Page.Rows.Count, app.Page.BalanceTotal));
    }

    [AvaloniaFact]
    public async Task Someone_new_can_look_around_before_choosing_a_password()
    {
        var path = string.Empty;
        using var app = new RunningApp(folder => path = folder.Path, new DateOnly(2027, 3, 18));
        app.Click(app.Find<Button>("Coba dulu dengan data contoh"));
        await WaitForDemoAsync(app);
        Assert.Empty(FilesIn(path));

        app.Click(app.Find<Button>("Keluar dari demo"));
        Assert.IsType<SetupViewModel>(app.ViewModel.Screen);
        Assert.Equal((VaultState.New, "Kata sandi, minimal 10 karakter"), (app.Vault.State, app.FocusedName));
        Assert.Empty(FilesIn(path));
    }

    [AvaloniaFact]
    public async Task The_switch_in_the_settings_ends_the_demo_too()
    {
        using var app = new RunningApp(today: new DateOnly(2027, 3, 18));
        app.Click(app.Find<Button>("Coba dulu dengan data contoh"));
        await WaitForDemoAsync(app);
        app.Open("Pengaturan");
        await app.WaitForAsync(() => app.VisibleTexts.Contains("Mode demo"));
        var toggle = app.Find<ToggleButton>("Mode demo");
        Assert.Equal((true, "Aktif"), (toggle.IsChecked, toggle.Content));
        app.Click(toggle);
        Assert.IsType<SetupViewModel>(app.ViewModel.Screen);
    }

    private static async Task WaitForDemoAsync(RunningApp app)
    {
        await app.WaitForAsync(() => app.ViewModel.Shell is { IsDemo: true } && app.FocusedName == "Kategori");
        await app.WaitForAsync(() => app.Page.Rows.Count > 20);
    }

    /// <summary>The name and the content of every file.</summary>
    private static Dictionary<string, string> FilesIn(string path) =>
        Directory.EnumerateFiles(path, "*", SearchOption.AllDirectories).Order().ToDictionary(file => file, file => Convert.ToHexString(File.ReadAllBytes(file)));
}
