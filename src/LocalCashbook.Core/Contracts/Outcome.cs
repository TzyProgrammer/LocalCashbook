namespace LocalCashbook.Core.Contracts;

/// <summary>Why a change was refused. The screens turn these into sentences.</summary>
public enum Rejection
{
    AmountNotPositive,
    CategoryMissing,
    CategoryWrongType,
    CategoryArchived,
    SameWallet,
    DateInFuture,
    NameMissing,
    NameTaken,
}

/// <summary>Either the value that was saved, or the reason why nothing was.</summary>
public readonly record struct Outcome<T>(T? Value, Rejection? Reason)
    where T : class;
