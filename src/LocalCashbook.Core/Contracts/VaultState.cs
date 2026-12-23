namespace LocalCashbook.Core.Contracts;

public enum VaultState
{
    /// <summary>There is no data yet, so the first-run screens are shown.</summary>
    New,

    Locked,

    Unlocked,

    /// <summary>
    /// Some files exist, but the key file or the ledger is missing or damaged. This is never treated as
    /// <see cref="New"/>, because creating a new ledger could overwrite data that can still be rescued.
    /// </summary>
    Unreadable,
}
