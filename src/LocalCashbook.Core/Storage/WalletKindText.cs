using LocalCashbook.Core.Contracts;

namespace LocalCashbook.Core.Storage;

/// <summary>The words used for <see cref="WalletKind"/> in the database.</summary>
internal static class WalletKindText
{
    public static string ToDatabase(WalletKind kind) => kind switch
    {
        WalletKind.Cash => "cash",
        WalletKind.Bank => "bank",
        WalletKind.Ewallet => "ewallet",
        _ => throw new ArgumentOutOfRangeException(nameof(kind)),
    };

    public static WalletKind FromDatabase(string text) => text switch
    {
        "cash" => WalletKind.Cash,
        "bank" => WalletKind.Bank,
        "ewallet" => WalletKind.Ewallet,
        _ => throw new ArgumentOutOfRangeException(nameof(text)),
    };
}
