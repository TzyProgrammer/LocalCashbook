using LocalCashbook.Core.Contracts;
using LocalCashbook.Core.Rules;
using Microsoft.Data.Sqlite;

namespace LocalCashbook.Core.Storage;

/// <summary>A name that the application makes up. It is data that the owner reads and can change, so it has both languages.</summary>
internal sealed record BuiltInName(string Indonesian, string English)
{
    public string Current => In(Languages.Current);

    public string In(Language language) => language == Language.English ? English : Indonesian;
}

/// <summary>What a new ledger contains: the owner's wallets and the built-in categories.</summary>
internal static class StartingData
{
    // Filled in by the application itself: transfer fees, and the difference found when matching a balance.
    public static readonly BuiltInName FeeCategory = new("Biaya admin", "Bank fees");
    public static readonly BuiltInName UnrecordedCategory = new("Tidak tercatat", "Unrecorded");

    public static readonly BuiltInName Food = new("Makan", "Food");
    public static readonly BuiltInName Transport = new("Transportasi", "Transport");
    public static readonly BuiltInName Housing = new("Tempat tinggal", "Housing");
    public static readonly BuiltInName Bills = new("Tagihan dan internet", "Bills and internet");
    public static readonly BuiltInName Shopping = new("Belanja", "Shopping");
    public static readonly BuiltInName Health = new("Kesehatan", "Health");
    public static readonly BuiltInName Education = new("Pendidikan", "Education");
    public static readonly BuiltInName Fun = new("Hiburan", "Entertainment");
    public static readonly BuiltInName Social = new("Sosial", "Social");
    public static readonly BuiltInName Salary = new("Gaji", "Salary");
    public static readonly BuiltInName Freelance = new("Proyek lepas", "Freelance work");
    public static readonly BuiltInName Gifts = new("Hadiah", "Gifts");
    public static readonly BuiltInName Other = new("Lainnya", "Other");

    /// <summary>The name that the first screen suggests for the money in a purse. The other two are the same in both languages.</summary>
    public static readonly BuiltInName Cash = new("Tunai", "Cash");

    private static readonly (BuiltInName Name, EntryType Type, bool IsSystem)[] Categories =
    [
        .. ((BuiltInName[])[Food, Transport, Housing, Bills, Shopping, Health, Education, Fun, Social, Other]).Select(name => (name, EntryType.Expense, false)),
        .. ((BuiltInName[])[Salary, Freelance, Gifts, Other]).Select(name => (name, EntryType.Income, false)),
        (FeeCategory, EntryType.Expense, true),
        (UnrecordedCategory, EntryType.Expense, true),
        (UnrecordedCategory, EntryType.Income, true),
    ];

    public static string FeeNote => Languages.Say("Biaya transfer", "Transfer fee");

    public static string UnrecordedNote => Languages.Say("Penyesuaian saldo", "Balance adjustment");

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

        foreach (var (name, type, isSystem) in Categories)
        {
            connection.Execute(
                "INSERT INTO categories (name, type, is_system) VALUES ($name, $type, $system)",
                ("$name", name.Current),
                ("$type", EntryTypeText.ToDatabase(type)),
                ("$system", isSystem ? 1 : 0));
        }

        SettingsTable.Write(connection, SettingsTable.Language, Languages.Current.ToString());
        transaction.Commit();
    }

    /// <summary>
    /// Turns the names that came with the application into the current language. A name that the owner has chosen stays
    /// as it is, and so does a built-in one whose translation is already the name of something else.
    /// </summary>
    public static void Translate(SqliteConnection connection)
    {
        // A ledger from before there were two languages says nothing about it.
        var from = SettingsTable.Read(connection, SettingsTable.Language) == nameof(Language.English) ? Language.English : Language.Indonesian;
        var to = Languages.Current;
        if (from == to)
        {
            return;
        }

        using var transaction = connection.BeginTransaction();
        foreach (var (name, type, _) in Categories)
        {
            connection.Execute(
                """
                UPDATE categories SET name = $new
                WHERE name = $old COLLATE BINARY AND type = $type AND NOT EXISTS (SELECT 1 FROM categories WHERE name = $new AND type = $type)
                """,
                ("$old", name.In(from)),
                ("$new", name.In(to)),
                ("$type", EntryTypeText.ToDatabase(type)));
        }

        connection.Execute(
            "UPDATE wallets SET name = $new WHERE name = $old COLLATE BINARY AND NOT EXISTS (SELECT 1 FROM wallets WHERE name = $new)",
            ("$old", Cash.In(from)),
            ("$new", Cash.In(to)));
        SettingsTable.Write(connection, SettingsTable.Language, to.ToString());
        SettingsTable.RenewRevision(connection);
        transaction.Commit();
    }
}
