namespace LocalCashbook.Core.Contracts;

/// <param name="WalletId">Only transactions that touch this wallet, or all of them when empty.</param>
/// <param name="Search">Words that must all be found in the note, the category, the wallet, or the date.</param>
public sealed record LedgerFilter(Period Period, long? WalletId = null, EntryType? Type = null, string? Search = null);

/// <param name="Balance">The money left after this transaction, in the filtered wallet or in all wallets together.</param>
public sealed record LedgerRow(Entry Entry, long Balance);

/// <param name="Rows">Newest first.</param>
/// <param name="Income">The income among the rows. Transfers are neither income nor an expense.</param>
/// <param name="Balance">The money at the end of the period, in the filtered wallet or in all wallets together.</param>
public sealed record LedgerPage(IReadOnlyList<LedgerRow> Rows, long Income, long Expense, long Balance);
