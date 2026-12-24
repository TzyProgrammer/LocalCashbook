namespace LocalCashbook.Core.Contracts;

public enum BackupKind
{
    /// <summary>Made automatically.</summary>
    Daily,

    /// <summary>What was in the ledger right before another backup took its place.</summary>
    Replaced,

    /// <summary>A copy that the owner has made.</summary>
    Copy,
}

/// <param name="CreatedAt">In the time zone of the computer that made it.</param>
/// <param name="Transactions">How many transactions are in it, apart from the ones in the trash.</param>
public sealed record BackupInfo(string Path, BackupKind Kind, DateTimeOffset CreatedAt, int Transactions);

/// <param name="Newest">When the newest automatic copy was made.</param>
/// <param name="CopiedAt">When the owner last saved a copy somewhere else.</param>
/// <param name="IsCopyDue">Whether it is time to remind the owner of that, which happens every week unless it is switched off.</param>
public sealed record BackupStatus(DateTimeOffset? Newest, DateTimeOffset? CopiedAt, bool IsCopyDue);
