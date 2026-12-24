namespace LocalCashbook.Core.Contracts;

/// <summary>Everything that a report says about one period.</summary>
/// <param name="Lines">Every transaction of the period, oldest first.</param>
public sealed record Report(Dashboard Dashboard, IReadOnlyList<ReportLine> Lines);

/// <summary>A transaction, with the names of its wallets and its category instead of their numbers.</summary>
/// <param name="ToWallet">Where a transfer went. Empty for the other types.</param>
/// <param name="Category">Empty for a transfer.</param>
public sealed record ReportLine(DateOnly Date, EntryType Type, long Amount, string Wallet, string? ToWallet, string? Category, string Note);

/// <summary>A chart that has already been drawn, because only the user interface knows how to draw one.</summary>
/// <param name="Summary">One sentence below the title.</param>
/// <param name="Description">The chart in words, for people who cannot see it.</param>
/// <param name="Width">How wide it is on paper, in units of 1/96 inch. The picture itself has more pixels.</param>
public sealed record ChartImage(string Title, string Summary, string Description, ReadOnlyMemory<byte> Png, int Width, int Height);
