namespace LocalCashbook.Core.Contracts;

public enum WalletKind
{
    Cash,
    Bank,
    Ewallet,
}

/// <param name="OpeningBalance">Whole rupiah.</param>
public sealed record NewWallet(string Name, WalletKind Kind, long OpeningBalance);

/// <param name="Balance">Opening balance plus every transaction since. Always calculated, never stored.</param>
public sealed record Wallet(long Id, string Name, WalletKind Kind, long OpeningBalance, long Balance);
