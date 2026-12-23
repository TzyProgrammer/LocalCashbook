using CommunityToolkit.Mvvm.ComponentModel;
using LocalCashbook.Core.Contracts;
using LocalCashbook.Core.Rules;

namespace LocalCashbook.App.ViewModels;

/// <summary>The ledger page. For now it only shows the wallets, to prove that the data comes back after unlocking.</summary>
public sealed partial class LedgerViewModel(ICatalog catalog) : ObservableObject
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Total))]
    public partial IReadOnlyList<WalletLine> Wallets { get; private set; } = [];

    public string Total => AmountText.Format(Wallets.Sum(wallet => wallet.Balance));

    public async Task LoadAsync()
    {
        try
        {
            var wallets = await catalog.GetWalletsAsync();
            Wallets = [.. wallets.Select(w => new WalletLine(w.Name, CommonStrings.WalletKind(w.Kind), w.Balance))];
        }
        catch (VaultLockedException)
        {
            // Locked while loading: this page is already gone.
        }
    }

    public sealed record WalletLine(string Name, string Kind, long Balance)
    {
        public string BalanceText => AmountText.Format(Balance);
    }
}
