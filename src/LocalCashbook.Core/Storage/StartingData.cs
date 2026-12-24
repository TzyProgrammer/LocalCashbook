using LocalCashbook.Core.Contracts;
using Microsoft.Data.Sqlite;

namespace LocalCashbook.Core.Storage;

/// <summary>What a new ledger contains: the owner's wallets and the built-in categories.</summary>
internal static class StartingData
{
    public const string FeeCategory = "Biaya admin";
    public const string FeeNote = "Biaya transfer";
    public const string UnrecordedCategory = "Tidak tercatat";
    public const string UnrecordedNote = "Penyesuaian saldo";

    // The names are data that the owner reads and can rename, so they are in Indonesian.
    private static readonly string[] ExpenseCategories =
    [
        "Makan", "Transportasi", "Tempat tinggal", "Tagihan dan internet", "Belanja",
        "Kesehatan", "Pendidikan", "Hiburan", "Sosial", "Lainnya",
    ];

    private static readonly string[] IncomeCategories = ["Gaji", "Proyek lepas", "Hadiah", "Lainnya"];

    // Filled in by the application itself: transfer fees, and the difference found when matching a balance.
    private static readonly (string Name, string Type)[] SystemCategories =
    [
        (FeeCategory, "expense"), (UnrecordedCategory, "expense"), (UnrecordedCategory, "income"),
    ];

    public static void Insert(SqliteConnection connection, IReadOnlyList<NewWallet> wallets)
    {
        using var transaction = connection.BeginTransaction();

        foreach (var wallet in wallets)
        {
            connection.Execute(
                "INSERT INTO wallets (name, kind, opening_balance) VALUES ($name, $kind, $balance)",
                ("$name", wallet.Name.Trim()),
                ("$kind", WalletKindText.ToDatabase(wallet.Kind)),
                ("$balance", wallet.OpeningBalance));
        }

        foreach (var name in ExpenseCategories)
        {
            InsertCategory(connection, name, "expense", isSystem: false);
        }

        foreach (var name in IncomeCategories)
        {
            InsertCategory(connection, name, "income", isSystem: false);
        }

        foreach (var (name, type) in SystemCategories)
        {
            InsertCategory(connection, name, type, isSystem: true);
        }

        transaction.Commit();
    }

    private static void InsertCategory(SqliteConnection connection, string name, string type, bool isSystem) =>
        connection.Execute(
            "INSERT INTO categories (name, type, is_system) VALUES ($name, $type, $system)",
            ("$name", name),
            ("$type", type),
            ("$system", isSystem ? 1 : 0));
}
