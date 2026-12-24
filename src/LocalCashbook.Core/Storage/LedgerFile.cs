using System.Security.Cryptography;
using System.Text;
using LocalCashbook.Core.Contracts;
using Microsoft.Data.Sqlite;
using SQLitePCL;

namespace LocalCashbook.Core.Storage;

/// <summary>
/// Opens the encrypted database. The format is SQLCipher 4 (AES-256), so other tools can read it too
/// when they have the data key.
/// </summary>
internal static class LedgerFile
{
    static LedgerFile() => Batteries_V2.Init();

    public static SqliteConnection Create(string path, ReadOnlySpan<byte> dataKey) =>
        Connect(path, dataKey, SqliteOpenMode.ReadWriteCreate);

    /// <summary>Creates a database that is gone after closing it. Nobody else can see it, so it has no key.</summary>
    public static SqliteConnection CreateInMemory()
    {
        var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = ":memory:", Pooling = false }.ToString());
        connection.Open();
        connection.Execute("PRAGMA foreign_keys = ON");
        return connection;
    }

    /// <exception cref="SqliteException">The key is wrong, or the file is damaged.</exception>
    public static SqliteConnection Open(string path, ReadOnlySpan<byte> dataKey) =>
        Connect(path, dataKey, SqliteOpenMode.ReadWrite);

    /// <summary>Writes a complete copy of an open ledger, encrypted with another data key.</summary>
    public static void CopyWithNewKey(
        SqliteConnection source, string path, ReadOnlySpan<byte> oldKey, ReadOnlySpan<byte> newKey)
    {
        source.Execute("VACUUM INTO $path", ("$path", path));

        using var copy = Open(path, oldKey);

        // The key can only be changed outside WAL mode. Opening the copy later switches it back.
        copy.Execute("PRAGMA journal_mode = DELETE");
        UseKey(newKey, key => raw.sqlite3_rekey(copy.Handle, key), copy);
    }

    /// <summary>Reads a whole ledger that nothing else is using, to see whether this version of the application can work with it.</summary>
    public static UnlockResult Check(string path, ReadOnlySpan<byte> dataKey)
    {
        try
        {
            using var connection = Open(path, dataKey);
            RequireIntact(connection);
            return Migrations.Compare(connection);
        }
        catch (Exception e) when (e is SqliteException or InvalidDataException)
        {
            return UnlockResult.Unreadable;
        }
    }

    /// <exception cref="InvalidDataException">SQLite found a problem in the file.</exception>
    public static void RequireIntact(SqliteConnection connection)
    {
        var problems = connection.Query("PRAGMA integrity_check", row => row.GetString(0));
        if (problems is not ["ok"])
        {
            throw new InvalidDataException(string.Join(Environment.NewLine, problems));
        }
    }

    private static SqliteConnection Connect(string path, ReadOnlySpan<byte> dataKey, SqliteOpenMode mode)
    {
        // Without pooling, closing the connection really closes the file.
        var options = new SqliteConnectionStringBuilder { DataSource = path, Mode = mode, Pooling = false };
        var connection = new SqliteConnection(options.ToString());
        try
        {
            connection.Open();
            connection.Execute("PRAGMA cipher = 'sqlcipher'; PRAGMA legacy = 4;");
            UseKey(dataKey, key => raw.sqlite3_key(connection.Handle, key), connection);

            // FULL makes a saved transaction survive a power cut.
            connection.Execute("PRAGMA journal_mode = WAL; PRAGMA synchronous = FULL; PRAGMA foreign_keys = ON;");
            return connection;
        }
        catch
        {
            connection.Dispose();
            throw;
        }
    }

    /// <summary>
    /// Passes the key as bytes that are erased afterwards. A PRAGMA would leave it behind in a string.
    /// </summary>
    private static void UseKey(ReadOnlySpan<byte> dataKey, Func<byte[], int> apply, SqliteConnection connection)
    {
        var text = new byte[(dataKey.Length * 2) + 3];
        text[0] = (byte)'x';
        text[1] = text[^1] = (byte)'\'';
        try
        {
            Convert.TryToHexString(dataKey, text.AsSpan(2), out _);
            SqliteException.ThrowExceptionForRC(apply(text), connection.Handle);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(text);
        }
    }
}
