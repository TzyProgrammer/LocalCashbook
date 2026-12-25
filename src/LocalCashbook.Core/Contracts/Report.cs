namespace LocalCashbook.Core.Contracts;

/// <summary>Everything that a report says about one period.</summary>
/// <param name="Lines">Every transaction of the period, oldest first.</param>
public sealed record Report(Dashboard Dashboard, IReadOnlyList<ReportLine> Lines);

/// <summary>A transaction, with the names of its wallets and its category instead of their numbers.</summary>
/// <param name="ToWallet">Where a transfer went. Empty for the other types.</param>
/// <param name="Category">Empty for a transfer.</param>
public sealed record ReportLine(DateOnly Date, EntryType Type, long Amount, string Wallet, string? ToWallet, string? Category, string Note);
