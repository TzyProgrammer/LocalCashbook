using LocalCashbook.Core.Contracts;

namespace LocalCashbook.Core.Storage;

public sealed class Catalog(Vault vault) : ICatalog
{
    public Task<IReadOnlyList<Wallet>> GetWalletsAsync() => vault.QueryAsync<IReadOnlyList<Wallet>>(connection => connection.Query(
        """
        SELECT w.id, w.name, w.kind, w.opening_balance, b.balance
        FROM wallets w
        JOIN wallet_balances b ON b.id = w.id
        ORDER BY w.id
        """,
        row => new Wallet(row.GetInt64(0), row.GetString(1), WalletKindText.FromDatabase(row.GetString(2)), row.GetInt64(3), row.GetInt64(4))));

    public Task<IReadOnlyList<Category>> GetCategoriesAsync(bool includeArchived) => vault.QueryAsync<IReadOnlyList<Category>>(connection => connection.Query(
        """
        SELECT c.id, c.name, c.type, c.is_system, c.archived,
               (SELECT count(*) FROM transactions t WHERE t.category_id = c.id AND t.deleted_at IS NULL)
        FROM categories c
        WHERE $archived OR NOT c.archived
        ORDER BY c.id
        """,
        row => new Category(row.GetInt64(0), row.GetString(1), EntryTypeText.FromDatabase(row.GetString(2)), row.GetBoolean(3), row.GetBoolean(4), row.GetInt32(5)),
        ("$archived", includeArchived)));
}
