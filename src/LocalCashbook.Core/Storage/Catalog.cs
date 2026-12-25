using LocalCashbook.Core.Contracts;
using LocalCashbook.Core.Rules;
using Microsoft.Data.Sqlite;

namespace LocalCashbook.Core.Storage;

public sealed class Catalog(LedgerStore store, TimeProvider? time = null) : ICatalog
{
    private readonly TimeProvider _time = time ?? TimeProvider.System;

    public Task<IReadOnlyList<Wallet>> GetWalletsAsync() => store.QueryAsync<IReadOnlyList<Wallet>>(ReadWallets);

    public Task<Outcome<Wallet>> AddWalletAsync(NewWallet wallet) => SaveWalletAsync(id: null, wallet);

    public Task<Outcome<Wallet>> UpdateWalletAsync(long id, NewWallet wallet) => SaveWalletAsync(id, wallet);

    public Task ReconcileAsync(IReadOnlyDictionary<long, long> actualBalances) => store.ChangeAsync(connection =>
    {
        var today = _time.Today();
        foreach (var wallet in ReadWallets(connection))
        {
            if (actualBalances.TryGetValue(wallet.Id, out var actual))
            {
                connection.Execute(
                    "INSERT INTO balance_checks (wallet_id, checked_on, actual_balance, transaction_id) VALUES ($wallet, $date, $actual, $transaction)",
                    ("$wallet", wallet.Id),
                    ("$date", today),
                    ("$actual", actual),
                    ("$transaction", Adjust(connection, wallet, actual - wallet.Balance, today)));
            }
        }

        return true;
    });

    public Task<IReadOnlyList<Category>> GetCategoriesAsync(bool includeArchived) =>
        store.QueryAsync<IReadOnlyList<Category>>(connection => ReadCategories(connection, includeArchived));

    public Task<Outcome<Category>> AddCategoryAsync(string name, EntryType type) => store.ChangeAsync(connection =>
        FindCategoryNameProblem(connection, name.Trim(), type, id: null) is { } reason
            ? new Outcome<Category>(null, reason)
            : new Outcome<Category>(
                FindCategory(connection, connection.Number(
                    "INSERT INTO categories (name, type) VALUES ($name, $type) RETURNING id",
                    ("$name", name.Trim()),
                    ("$type", EntryTypeText.ToDatabase(type)))),
                null));

    public Task<Outcome<Category>> RenameCategoryAsync(long id, string name) => store.ChangeAsync(connection =>
    {
        if (FindCategoryNameProblem(connection, name.Trim(), FindCategory(connection, id).Type, id) is { } reason)
        {
            return new Outcome<Category>(null, reason);
        }

        ChangeCategory(connection, id, "name = $value", name.Trim());
        return new Outcome<Category>(FindCategory(connection, id), null);
    });

    public Task SetArchivedAsync(long categoryId, bool isArchived) => store.ChangeAsync(connection =>
    {
        ChangeCategory(connection, categoryId, "archived = $value", isArchived);
        return true;
    });

    public Task TranslateAsync() => store.QueryAsync(connection =>
    {
        try
        {
            StartingData.Translate(connection);
            return true;
        }
        catch (SqliteException e)
        {
            throw new IOException("The names could not be written.", e);
        }
    });

    private static List<Wallet> ReadWallets(SqliteConnection connection) => connection.Query(
        """
        SELECT w.id, w.name, w.kind, w.opening_balance, b.balance,
               (SELECT MAX(c.checked_on) FROM balance_checks c WHERE c.wallet_id = w.id)
        FROM wallets w
        JOIN wallet_balances b ON b.id = w.id
        ORDER BY w.id
        """,
        row => new Wallet(
            row.GetInt64(0),
            row.GetString(1),
            WalletKindText.FromDatabase(row.GetString(2)),
            row.GetInt64(3),
            row.GetInt64(4),
            row.IsDBNull(5) ? null : row.GetFieldValue<DateOnly>(5)));

    private static List<Category> ReadCategories(SqliteConnection connection, bool includeArchived) => connection.Query(
        """
        SELECT c.id, c.name, c.type, c.is_system, c.archived,
               (SELECT count(*) FROM transactions t WHERE t.category_id = c.id AND t.deleted_at IS NULL)
        FROM categories c
        WHERE $archived OR NOT c.archived
        ORDER BY c.id
        """,
        row => new Category(row.GetInt64(0), row.GetString(1), EntryTypeText.FromDatabase(row.GetString(2)), row.GetBoolean(3), row.GetBoolean(4), row.GetInt32(5)),
        ("$archived", includeArchived));

    private static Category FindCategory(SqliteConnection connection, long id) =>
        ReadCategories(connection, includeArchived: true).Single(category => category.Id == id);

    private static Rejection? FindCategoryNameProblem(SqliteConnection connection, string name, EntryType type, long? id) =>
        FindNameProblem(name, ReadCategories(connection, includeArchived: true).Any(category =>
            category.Id != id && category.Type == type && category.Name.Equals(name, StringComparison.OrdinalIgnoreCase)));

    private static Rejection? FindNameProblem(string name, bool isTaken) =>
        name.Length == 0 ? Rejection.NameMissing : isTaken ? Rejection.NameTaken : null;

    /// <summary>The categories that the application fills in by itself are found by their name, so those never change.</summary>
    private static void ChangeCategory(SqliteConnection connection, long id, string change, object value)
    {
        if (connection.Execute($"UPDATE categories SET {change} WHERE id = $id AND NOT is_system", ("$id", id), ("$value", value)) == 0)
        {
            throw new InvalidOperationException("The application itself uses this category.");
        }
    }

    /// <summary>Records money that turned out to be missing or left over.</summary>
    /// <returns>The transaction, or <see langword="null"/> when the balance was right.</returns>
    private static long? Adjust(SqliteConnection connection, Wallet wallet, long difference, DateOnly today) => difference == 0
        ? null
        : connection.Number(
            """
            INSERT INTO transactions (date, type, amount, wallet_id, category_id, note)
            SELECT $date, type, $amount, $wallet, id, $note
            FROM categories WHERE is_system AND name IN ($category, $translated) AND type = $type
            RETURNING id
            """,
            ("$date", today),
            ("$amount", Math.Abs(difference)),
            ("$wallet", wallet.Id),
            ("$note", StartingData.UnrecordedNote),
            ("$category", StartingData.UnrecordedCategory.Indonesian),
            ("$translated", StartingData.UnrecordedCategory.English),
            ("$type", EntryTypeText.ToDatabase(difference > 0 ? EntryType.Income : EntryType.Expense)));

    private Task<Outcome<Wallet>> SaveWalletAsync(long? id, NewWallet wallet) => store.ChangeAsync(connection =>
    {
        var name = wallet.Name.Trim();
        var isTaken = ReadWallets(connection).Any(other => other.Id != id && other.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
        if (FindNameProblem(name, isTaken) is { } reason)
        {
            return new Outcome<Wallet>(null, reason);
        }

        var saved = connection.Number(
            """
            INSERT INTO wallets (id, name, kind, opening_balance) VALUES ($id, $name, $kind, $balance)
            ON CONFLICT (id) DO UPDATE SET name = excluded.name, kind = excluded.kind, opening_balance = excluded.opening_balance
            RETURNING id
            """,
            ("$id", id),
            ("$name", name),
            ("$kind", WalletKindText.ToDatabase(wallet.Kind)),
            ("$balance", wallet.OpeningBalance));
        return new Outcome<Wallet>(ReadWallets(connection).Single(other => other.Id == saved), null);
    });
}
