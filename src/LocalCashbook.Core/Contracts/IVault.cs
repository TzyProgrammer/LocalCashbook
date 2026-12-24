namespace LocalCashbook.Core.Contracts;

/// <summary>
/// Keeps the ledger locked. Nothing else in the application can open it.
/// </summary>
public interface IVault
{
    VaultState State { get; }

    /// <summary>How long password attempts stay blocked after too many wrong ones. Zero when they are allowed.</summary>
    TimeSpan RetryAfter { get; }

    /// <summary>Raised after <see cref="State"/> changes, in the synchronization context of the caller that changed it.</summary>
    event EventHandler? StateChanged;

    /// <summary>Makes a new recovery key, to be written down by the owner before <see cref="CreateAsync"/> uses it.</summary>
    string GenerateRecoveryKey();

    /// <summary>Creates the encrypted ledger and leaves it unlocked.</summary>
    /// <exception cref="IOException">The files could not be written, for example because the disk is full.</exception>
    Task CreateAsync(string password, string recoveryKey, IReadOnlyList<NewWallet> wallets);

    Task<UnlockResult> UnlockAsync(string password);

    /// <summary>Says whether the recovery key would work, without unlocking anything.</summary>
    Task<UnlockResult> CheckRecoveryKeyAsync(string recoveryKey);

    /// <summary>Replaces a forgotten password and leaves the ledger unlocked.</summary>
    Task<UnlockResult> ResetPasswordAsync(string recoveryKey, string newPassword);

    /// <returns><see langword="false"/> when the current password is wrong.</returns>
    Task<bool> ChangePasswordAsync(string currentPassword, string newPassword);

    /// <summary>
    /// Replaces the recovery key with one from <see cref="GenerateRecoveryKey"/> that the owner has written down. The
    /// old one becomes useless, because the ledger is encrypted again with a new data key.
    /// </summary>
    /// <returns><see langword="false"/> when the password is wrong.</returns>
    /// <exception cref="IOException">The files could not be written, and the old recovery key is still valid.</exception>
    Task<bool> RenewRecoveryKeyAsync(string password, string recoveryKey);

    /// <returns>When the recovery key was made, or <see langword="null"/> when that is unknown.</returns>
    Task<DateOnly?> GetRecoveryKeyDateAsync();

    void Lock();
}
