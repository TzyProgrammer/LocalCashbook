using LocalCashbook.Core.Contracts;
using Microsoft.Data.Sqlite;
using SQLitePCL;

namespace LocalCashbook.Core.Storage;

/// <summary>
/// Owns the only connection to a ledger: the encrypted one in a <see cref="Vault"/>, or the made-up one in a
/// <see cref="DemoStore"/>. The work runs on a background thread and always holds one lock, so closing the ledger
/// waits for a running query, which takes milliseconds.
/// </summary>
public abstract class LedgerStore
{
    private protected LedgerStore()
    {
    }

    public event EventHandler? StateChanged;

    public VaultState State { get; private protected set; }

    private protected Lock Sync { get; } = new();

    /// <summary>Everything that uses it holds <see cref="Sync"/>. Empty while there is nothing open.</summary>
    private protected SqliteConnection? Connection { get; set; }

    /// <exception cref="VaultLockedException">The ledger is locked.</exception>
    internal Task<T> QueryAsync<T>(Func<SqliteConnection, T> query) => Task.Run(() =>
    {
        lock (Sync)
        {
            return query(Connection ?? throw new VaultLockedException());
        }
    });

    /// <summary>Makes a change completely or not at all.</summary>
    /// <exception cref="VaultLockedException">The ledger is locked.</exception>
    /// <exception cref="IOException">The change could not be written, for example because the disk is full.</exception>
    internal Task<T> ChangeAsync<T>(Func<SqliteConnection, T> change) => QueryAsync(connection =>
    {
        try
        {
            using var transaction = connection.BeginTransaction();
            var result = change(connection);
            SettingsTable.RenewRevision(connection);
            transaction.Commit();
            return result;
        }
        catch (SqliteException e) when (e.SqliteErrorCode is raw.SQLITE_FULL or raw.SQLITE_IOERR or raw.SQLITE_READONLY)
        {
            throw new IOException("The change could not be written.", e);
        }
    });

    private protected void CloseConnection()
    {
        Connection?.Dispose();
        Connection = null;
    }

    private protected void AnnounceState() => StateChanged?.Invoke(this, EventArgs.Empty);
}
