using CommunityToolkit.Mvvm.ComponentModel;
using LocalCashbook.Core.Contracts;
using LocalCashbook.Core.Rules;

namespace LocalCashbook.App.ViewModels;

/// <summary>One line in the table of opening balances.</summary>
public sealed partial class WalletRowViewModel(string name, WalletKind kind, bool isAdded) : ObservableObject
{
    public static IReadOnlyList<WalletKind> Kinds { get; } = [WalletKind.Bank, WalletKind.Ewallet, WalletKind.Cash];

    /// <summary>Whether the owner added this line. The three lines that are always offered have a fixed kind.</summary>
    public bool IsAdded { get; } = isAdded;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(BalanceLabel), nameof(RemoveLabel))]
    public partial string Name { get; set; } = name;

    [ObservableProperty]
    public partial WalletKind Kind { get; set; } = kind;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Balance))]
    public partial string BalanceText { get; set; } = string.Empty;

    /// <summary>Whole rupiah, or <see langword="null"/> when the text cannot be read.</summary>
    public long? Balance => AmountText.Parse(BalanceText);

    public string BalanceLabel => SetupStrings.BalanceOf(Name);

    public string RemoveLabel => SetupStrings.RemoveWallet(Name);

    /// <summary>Turns 2jt into 2.000.000 after typing, so it is clear how the amount was read.</summary>
    public void TidyBalance()
    {
        if (BalanceText.Length > 0 && Balance is { } balance)
        {
            BalanceText = AmountText.Format(balance);
        }
    }
}
