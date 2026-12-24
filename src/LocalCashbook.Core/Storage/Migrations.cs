using System.Globalization;
using LocalCashbook.Core.Contracts;
using Microsoft.Data.Sqlite;

namespace LocalCashbook.Core.Storage;

/// <summary>
/// Creates the tables from the numbered SQL files next to this one. The number of the last one applied
/// is kept in PRAGMA user_version.
/// </summary>
internal static class Migrations
{
    public static int LatestVersion { get; } = typeof(Migrations).Assembly.GetManifestResourceNames()
        .Count(name => name.StartsWith("Migrations.", StringComparison.Ordinal));

    public static long VersionOf(SqliteConnection connection) => connection.Number("PRAGMA user_version");

    /// <summary>Whether this version of the application knows the tables in a ledger.</summary>
    public static UnlockResult Compare(SqliteConnection connection) => VersionOf(connection).CompareTo(LatestVersion) switch
    {
        0 => UnlockResult.Success,
        > 0 => UnlockResult.NewerVersion,
        _ => UnlockResult.Unreadable,
    };

    public static void Apply(SqliteConnection connection)
    {
        using var transaction = connection.BeginTransaction();
        for (var version = VersionOf(connection) + 1; version <= LatestVersion; version++)
        {
            connection.Execute(ReadScript(version));
            connection.Execute(string.Create(CultureInfo.InvariantCulture, $"PRAGMA user_version = {version}"));
        }

        transaction.Commit();
    }

    private static string ReadScript(long version)
    {
        var name = string.Create(CultureInfo.InvariantCulture, $"Migrations.{version:0000}.sql");
        using var stream = typeof(Migrations).Assembly.GetManifestResourceStream(name)
            ?? throw new InvalidOperationException($"{name} is missing.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
