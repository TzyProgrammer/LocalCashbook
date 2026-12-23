namespace LocalCashbook.Core.Contracts;

/// <summary>Thrown when a service is used while the ledger is locked.</summary>
public sealed class VaultLockedException : InvalidOperationException
{
    public VaultLockedException()
        : base("The ledger is locked.")
    {
    }

    public VaultLockedException(string message)
        : base(message)
    {
    }

    public VaultLockedException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
