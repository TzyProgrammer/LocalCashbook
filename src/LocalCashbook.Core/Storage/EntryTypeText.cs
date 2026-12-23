using LocalCashbook.Core.Contracts;

namespace LocalCashbook.Core.Storage;

/// <summary>The words used for <see cref="EntryType"/> in the database.</summary>
internal static class EntryTypeText
{
    public static string ToDatabase(EntryType type) => type switch
    {
        EntryType.Income => "income",
        EntryType.Expense => "expense",
        EntryType.Transfer => "transfer",
        _ => throw new ArgumentOutOfRangeException(nameof(type)),
    };

    public static EntryType FromDatabase(string text) => text switch
    {
        "income" => EntryType.Income,
        "expense" => EntryType.Expense,
        "transfer" => EntryType.Transfer,
        _ => throw new ArgumentOutOfRangeException(nameof(text)),
    };
}
