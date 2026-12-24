namespace LocalCashbook.Core.Contracts;

/// <summary>
/// Copies of the whole ledger, each in one encrypted file. One is made automatically every day, right before the
/// ledger is locked or the application closes, and the last seven days are kept.
/// </summary>
/// <remarks>Everything that writes throws an <see cref="IOException"/> when that fails, and then nothing has changed.</remarks>
public interface IBackups
{
    /// <summary>Raised after a backup has taken the place of the ledger, in the synchronization context of the caller.</summary>
    event EventHandler<BackupInfo>? Restored;

    /// <summary>What a copy is called, without the extension, when the owner does not choose another name.</summary>
    string SuggestedName { get; }

    /// <summary>The copies on this computer, newest first.</summary>
    Task<IReadOnlyList<BackupInfo>> ListAsync();

    /// <summary>Looks into a backup file, which does not need a password.</summary>
    /// <returns><see langword="null"/> when it is not a backup, or when it is damaged.</returns>
    Task<BackupInfo?> FindAsync(string path);

    /// <exception cref="VaultLockedException">The ledger is locked.</exception>
    Task<BackupStatus> GetStatusAsync();

    /// <summary>
    /// Makes the copy of today, unless nothing has changed since the last one. This is only needed after a crash or
    /// a full disk, because locking and closing already do it.
    /// </summary>
    /// <exception cref="VaultLockedException">The ledger is locked.</exception>
    Task CreateDailyAsync();

    /// <summary>Saves a copy somewhere else, such as on a USB stick, and checks it afterwards.</summary>
    /// <exception cref="VaultLockedException">The ledger is locked.</exception>
    Task CopyToAsync(string path);

    /// <summary>
    /// Replaces the ledger, if there is one, and leaves the restored one unlocked. The password and the recovery key
    /// of the backup come back as well. Whatever is replaced is kept, as a backup or in a folder of its own.
    /// </summary>
    /// <param name="secret">The password or the recovery key that was valid when the backup was made.</param>
    Task<UnlockResult> RestoreAsync(string path, string secret);

    /// <summary>Stops reminding the owner until tomorrow.</summary>
    /// <exception cref="VaultLockedException">The ledger is locked.</exception>
    Task PostponeReminderAsync();
}
