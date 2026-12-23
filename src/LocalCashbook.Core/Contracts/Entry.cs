namespace LocalCashbook.Core.Contracts;

public enum EntryType
{
    Income,
    Expense,
    Transfer,
}

/// <summary>One transaction in the ledger.</summary>
/// <param name="Amount">Whole rupiah, always more than zero. The type says which way the money went.</param>
/// <param name="ToWalletId">Where a transfer went. Empty for the other types.</param>
/// <param name="CategoryId">Empty for a transfer.</param>
/// <param name="FeeOf">For an admin fee, the transfer it belongs to. The two are changed and deleted together.</param>
/// <param name="Fee">For a transfer, the admin fee that belongs to it, or zero.</param>
public sealed record Entry(
    long Id,
    DateOnly Date,
    EntryType Type,
    long Amount,
    long WalletId,
    long? ToWalletId,
    long? CategoryId,
    string Note,
    long? FeeOf,
    long Fee);

/// <summary>Income or an expense, as the owner wrote it.</summary>
public sealed record NewEntry(DateOnly Date, EntryType Type, long Amount, long WalletId, long CategoryId, string Note);

/// <summary>Money that moves between two wallets. Only the fee counts as an expense.</summary>
public sealed record NewTransfer(DateOnly Date, long Amount, long FromWalletId, long ToWalletId, long Fee, string Note);
