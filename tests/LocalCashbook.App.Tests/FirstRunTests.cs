using Avalonia.Headless.XUnit;
using Avalonia.Input;
using LocalCashbook.App.ViewModels;
using LocalCashbook.Core.Contracts;

namespace LocalCashbook.App.Tests;

public class FirstRunTests
{
    private static SetupViewModel Setup(RunningApp app) => Assert.IsType<SetupViewModel>(app.ViewModel.Screen);

    [AvaloniaFact]
    public async Task A_password_can_be_created_the_app_locked_and_opened_again_with_only_the_keyboard()
    {
        using var app = new RunningApp();

        app.Photograph("1-buat-kata-sandi");
        app.Type(RunningApp.Password);
        app.Press(Key.Enter);
        app.Type(RunningApp.Password);
        app.Press(Key.Enter);

        var recoveryKey = Assert.IsType<RecoveryKeyStepViewModel>(Setup(app).Current);
        app.Photograph("2-kunci-pemulihan");
        app.Type(recoveryKey.Groups[^1].ToLowerInvariant());
        app.Press(Key.Enter);

        // Enter goes from one balance to the next, and an empty one counts as zero.
        Assert.IsType<WalletsStepViewModel>(Setup(app).Current);
        Assert.Equal("Saldo awal Bank", app.FocusedName);
        app.Type("2jt");
        app.Press(Key.Enter);
        Assert.Contains("2.000.000", app.VisibleTexts);
        app.Press(Key.Enter);
        Assert.Equal("Saldo awal Tunai", app.FocusedName);
        app.Type("200rb");
        app.Photograph("3-saldo-awal");
        app.Press(Key.Enter);

        await app.WaitForAsync(() => app.ViewModel.Screen is ShellViewModel && app.VisibleTexts.Contains("2.200.000"));
        Assert.Equal(VaultState.Unlocked, app.Vault.State);
        app.Photograph("4-buku-kas");

        app.Press(Key.L, RawInputModifiers.Control);
        Assert.Equal(VaultState.Locked, app.Vault.State);
        Assert.IsType<LockViewModel>(app.ViewModel.Screen);
        Assert.DoesNotContain("2.200.000", app.VisibleTexts);
        app.Photograph("5-terkunci");

        app.Type(RunningApp.Password);
        app.Press(Key.Enter);
        await app.WaitForAsync(() => app.ViewModel.Screen is ShellViewModel && app.VisibleTexts.Contains("2.200.000"));
        Assert.Contains("2.000.000", app.VisibleTexts);
    }

    [AvaloniaFact]
    public void Mistakes_are_explained_and_nothing_is_lost()
    {
        using var app = new RunningApp();

        app.Type("pendek");
        app.Press(Key.Enter);
        Assert.Equal("Kata sandi minimal 10 karakter.", Setup(app).Problem);

        app.Type(" sekali kalau begini");
        app.Press(Key.Enter);
        app.Type("lain lagi isinya");
        app.Press(Key.Enter);
        Assert.Equal("Kedua kata sandi belum sama.", Setup(app).Problem);
        app.Photograph("1-kata-sandi-belum-sama");

        var password = Assert.IsType<PasswordStepViewModel>(Setup(app).Current);
        password.Repeat = password.Password;
        Setup(app).NextCommand.Execute(null);
        app.Update();
        var firstKey = Assert.IsType<RecoveryKeyStepViewModel>(Setup(app).Current).RecoveryKey;

        app.Type("ZZZZ");
        app.Press(Key.Enter);
        Assert.StartsWith("Belum cocok.", Setup(app).Problem, StringComparison.Ordinal);

        // Going back and forth keeps the key that may already be on paper.
        Setup(app).BackCommand.Execute(null);
        Setup(app).NextCommand.Execute(null);
        Assert.Equal(firstKey, Assert.IsType<RecoveryKeyStepViewModel>(Setup(app).Current).RecoveryKey);
        Assert.Equal(VaultState.New, app.Vault.State);
    }

    [AvaloniaFact]
    public void Wallets_can_be_added_renamed_and_removed()
    {
        using var app = new RunningApp();
        var step = GoToWallets(app);

        step.AddWalletCommand.Execute(null);
        app.Update();
        Assert.Equal("Nama dompet", app.FocusedName);
        Setup(app).NextCommand.Execute(null);
        Assert.Equal("Ada dompet yang belum punya nama.", Setup(app).Problem);

        app.Type("bank");
        Setup(app).NextCommand.Execute(null);
        Assert.StartsWith("Ada dua dompet bernama", Setup(app).Problem, StringComparison.Ordinal);

        // Enter in the name goes to the amount of the same wallet, and does not finish the first run by accident.
        var added = step.Rows[^1];
        added.Name = "GoPay";
        app.Press(Key.Enter);
        Assert.Equal("Saldo awal GoPay", app.FocusedName);
        Assert.Equal(VaultState.New, app.Vault.State);

        added.Kind = WalletKind.Ewallet;
        added.BalanceText = "seratus";
        Setup(app).NextCommand.Execute(null);
        Assert.Equal("Saldo awal GoPay belum terbaca. Tulis misalnya 200rb, 2jt, atau 250.000.", Setup(app).Problem);

        added.BalanceText = "1,25jt";
        added.TidyBalance();
        Assert.Equal("1.250.000", added.BalanceText);
        Assert.Equal("1.250.000", step.Total);
        app.Photograph("3-saldo-awal-empat-dompet");

        step.RemoveWalletCommand.Execute(added);
        Assert.Equal("0", step.Total);
        while (step.RemoveWalletCommand.CanExecute(step.Rows[0]))
        {
            step.RemoveWalletCommand.Execute(step.Rows[0]);
        }

        Assert.Single(step.Rows);
    }

    private static WalletsStepViewModel GoToWallets(RunningApp app)
    {
        var password = Assert.IsType<PasswordStepViewModel>(Setup(app).Current);
        password.Password = password.Repeat = RunningApp.Password;
        Setup(app).NextCommand.Execute(null);
        var recoveryKey = Assert.IsType<RecoveryKeyStepViewModel>(Setup(app).Current);
        recoveryKey.LastGroup = recoveryKey.Groups[^1];
        Setup(app).NextCommand.Execute(null);
        app.Update();
        return Assert.IsType<WalletsStepViewModel>(Setup(app).Current);
    }
}
