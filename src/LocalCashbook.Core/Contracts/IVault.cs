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
    /// Makes the old recovery key useless by encrypting the ledger again with a new data key.
    /// </summary>
    /// <returns>The new recovery key, or <see langword="null"/> when the password is wrong.</returns>
    Task<string?> RenewRecoveryKeyAsync(string password);

    void Lock();
}
