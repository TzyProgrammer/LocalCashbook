using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using LocalCashbook.Core.Contracts;

namespace LocalCashbook.App.Tests;

/// <summary>Draws the pictures in the README. Nothing in them is real, because they are taken in the demo.</summary>
public class ReadmeTests
{
    [AvaloniaFact]
    public async Task Every_picture_in_the_readme_can_be_drawn_again()
    {
        using var app = new RunningApp(today: new DateOnly(2027, 3, 18));
        app.Click(app.Find<Button>("Coba dulu dengan data contoh"));
        await app.WaitForAsync(() => app.ViewModel.Shell is { IsDemo: true } && app.FocusedName == "Kategori" && app.Page.Rows.Count > 20);
        app.Click(app.Find<Button>("Tutup"));

        app.Type("mak");
        app.Press(Key.Enter);
        app.Type("Nasi padang");
        app.Press(Key.Enter);
        app.Type("25rb");
        app.Photograph("ledger");
        app.Press(Key.Escape);

        app.Open("Dashboard");
        await app.WaitForAsync(() => app.VisibleTexts.Contains("Pengeluaran per kategori"));
        app.Photograph("dashboard");
        app.Services.Appearance.Choose(Theme.Dark);
        app.Photograph("dashboard-dark");
        app.Services.Appearance.Choose(Theme.Light);

        app.Open("Laporan");
        await app.WaitForAsync(() => app.VisibleTexts.Contains("Laporan keuangan Maret 2027"));
        app.Photograph("reports");
    }

    [AvaloniaFact]
    public async Task The_lock_screen_in_the_readme_can_be_drawn_again()
    {
        using var app = await RunningApp.StartUnlockedAsync(today: new DateOnly(2027, 3, 18));
        app.Press(Key.L, RawInputModifiers.Control);
        Assert.Equal(VaultState.Locked, app.Vault.State);
        app.Photograph("locked");
    }
}
