namespace LocalCashbook.Core.Contracts;

/// <param name="Type">Income or expense. The same name can exist once for each.</param>
/// <param name="IsSystem">Whether the application itself uses this category, for example for transfer fees.</param>
/// <param name="Archived">Archived categories stay on old transactions, but cannot be chosen for new ones.</param>
/// <param name="UseCount">How many transactions have this category.</param>
public sealed record Category(long Id, string Name, EntryType Type, bool IsSystem, bool Archived, int UseCount);
