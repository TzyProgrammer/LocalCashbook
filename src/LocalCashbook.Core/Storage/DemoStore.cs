using LocalCashbook.Core.Contracts;
using LocalCashbook.Core.Rules;
using Microsoft.Data.Sqlite;

namespace LocalCashbook.Core.Storage;

/// <summary>
/// A ledger with made-up transactions, for trying out the application and for taking pictures of it. It only exists in
/// memory, so nothing that happens in it ever reaches the disk.
/// </summary>
public sealed class DemoStore : LedgerStore, IDisposable
{
    private DemoStore(SqliteConnection connection)
    {
        Connection = connection;
        State = VaultState.Unlocked;
    }

    /// <summary>Fills the ledger with the last six months, in the language of this moment.</summary>
    public static Task<DemoStore> OpenAsync(TimeProvider? time = null) => OpenAsync(Languages.Current, time ?? TimeProvider.System);

    private static Task<DemoStore> OpenAsync(Language language, TimeProvider time) => Task.Run(() =>
    {
        Languages.Keep(language);
        var connection = LedgerFile.CreateInMemory();
        try
        {
            Migrations.Apply(connection);
            StartingData.Insert(connection, SampleData.Wallets);
            SampleData.Insert(connection, time.GetLocalNow());
            return new DemoStore(connection);
        }
        catch
        {
            connection.Dispose();
            throw;
        }
    });

    public void Dispose()
    {
        lock (Sync)
        {
            CloseConnection();
            State = VaultState.Locked;
        }
    }
}
