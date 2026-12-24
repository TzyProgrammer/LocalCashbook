namespace LocalCashbook.Core.Contracts;

/// <summary>Records, changes, deletes, and finds transactions.</summary>
/// <remarks>
/// Changes throw an <see cref="IOException"/> when they cannot be written, for example because the disk is full.
/// Everything throws a <see cref="VaultLockedException"/> while the ledger is locked.
/// </remarks>
public interface ILedger
{
    Task<LedgerPage> GetAsync(LedgerFilter filter);

    Task<Entry> GetEntryAsync(long id);

    /// <returns>The wallet of the newest income or expense, or <see langword="null"/> when nothing has been recorded yet.</returns>
    Task<long?> GetLastWalletAsync();

    Task<Outcome<Entry>> AddAsync(NewEntry entry);

    Task<Outcome<Entry>> AddTransferAsync(NewTransfer transfer);

    Task<Outcome<Entry>> UpdateAsync(long id, NewEntry entry);

    Task<Outcome<Entry>> UpdateTransferAsync(long id, NewTransfer transfer);

    /// <summary>Moves a transaction to the trash. A transfer and its fee always go together.</summary>
    Task DeleteAsync(long id);

    /// <returns>What is in the trash, starting with what was deleted last.</returns>
    Task<IReadOnlyList<DeletedEntry>> GetTrashAsync();

    /// <summary>Takes a transaction out of the trash, so it counts again. <see cref="UndoAsync"/> never puts it back.</summary>
    Task RestoreAsync(long id);

    /// <summary>Deletes for good what has been in the trash for <see cref="DeletedEntry.DaysKept"/> days.</summary>
    Task ClearTrashAsync();

    /// <summary>Takes back the last change. Does nothing when there is none, or when the ledger was locked in between.</summary>
    Task UndoAsync();
}
