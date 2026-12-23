using LocalCashbook.Core.Contracts;

namespace LocalCashbook.App.ViewModels;

/// <summary>A choice in the filter on wallets. Without an id, it means all of them.</summary>
public sealed record WalletOption(string Text, long? Id)
{
    public static WalletOption All { get; } = new(LedgerStrings.AllWallets, null);
}

/// <summary>A choice in the filter on the kind of transaction. Without a type, it means all of them.</summary>
public sealed record TypeOption(string Text, EntryType? Type)
{
    public static IReadOnlyList<TypeOption> Choices { get; } =
    [
        new(LedgerStrings.AllTypes, null),
        new(LedgerStrings.Income, EntryType.Income),
        new(LedgerStrings.Expense, EntryType.Expense),
        new(LedgerStrings.Transfer, EntryType.Transfer),
    ];
}
