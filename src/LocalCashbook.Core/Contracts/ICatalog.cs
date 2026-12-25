namespace LocalCashbook.Core.Contracts;

/// <summary>The wallets and categories that transactions are filed under.</summary>
/// <remarks>
/// Changes throw an <see cref="IOException"/> when they cannot be written, for example because the disk is full.
/// Everything throws a <see cref="VaultLockedException"/> while the ledger is locked.
/// </remarks>
public interface ICatalog
{
    Task<IReadOnlyList<Wallet>> GetWalletsAsync();

    Task<Outcome<Wallet>> AddWalletAsync(NewWallet wallet);

    /// <summary>Corrects a wallet. A different opening balance also changes every balance that came after it.</summary>
    Task<Outcome<Wallet>> UpdateWalletAsync(long id, NewWallet wallet);

    /// <summary>
    /// Makes the balances match the money that is really there. Money that is missing becomes an expense, and money
    /// that is left over becomes income, both dated today and filed under the category for unrecorded transactions.
    /// </summary>
    /// <param name="actualBalances">What was counted, for each wallet that was looked at.</param>
    Task ReconcileAsync(IReadOnlyDictionary<long, long> actualBalances);

    Task<IReadOnlyList<Category>> GetCategoriesAsync(bool includeArchived);

    Task<Outcome<Category>> AddCategoryAsync(string name, EntryType type);

    /// <summary>Also changes the name on every transaction that has this category.</summary>
    Task<Outcome<Category>> RenameCategoryAsync(long id, string name);

    /// <summary>Hides a category from new transactions, or offers it again. Old transactions keep it either way.</summary>
    Task SetArchivedAsync(long categoryId, bool isArchived);

    /// <summary>
    /// Makes the names that came with the application follow its language. Names that the owner has chosen stay as they
    /// are. Opening the ledger already does this, so it is only needed after choosing another language.
    /// </summary>
    Task TranslateAsync();
}
