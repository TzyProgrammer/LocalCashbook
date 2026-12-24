namespace LocalCashbook.Core.Contracts;

/// <summary>A transaction in the trash. A transfer is there together with its fee.</summary>
/// <param name="GoneOn">The day on which it is deleted for good.</param>
public sealed record DeletedEntry(Entry Entry, DateOnly GoneOn)
{
    public const int DaysKept = 30;
}
