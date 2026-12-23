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
}
