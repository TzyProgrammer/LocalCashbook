using Microsoft.Data.Sqlite;

namespace LocalCashbook.Core.Storage;

/// <summary>The table with everything that is not a transaction, a wallet, or a category.</summary>
internal static class SettingsTable
{
    public const string AutoLockMinutes = "auto_lock_minutes";
    public const string WeeklyReminder = "weekly_reminder";
    public const string CopiedAt = "copied_at";
    public const string RemindOn = "remind_on";

    /// <summary>The one that the built-in names are in at the moment.</summary>
    public const string Language = "language";

    private const string Revision = "revision";

    public static string? Read(SqliteConnection connection, string key) =>
        connection.Query("SELECT value FROM settings WHERE key = $key", row => row.GetString(0), ("$key", key)) is [var value] ? value : null;

    public static void Write(SqliteConnection connection, string key, string value) => connection.Execute(
        "INSERT INTO settings (key, value) VALUES ($key, $value) ON CONFLICT (key) DO UPDATE SET value = excluded.value",
        ("$key", key),
        ("$value", value));

    /// <summary>A mark that is different after every change. Comparing it tells whether a backup is still up to date.</summary>
    public static string ReadRevision(SqliteConnection connection) => Read(connection, Revision) ?? string.Empty;

    public static void RenewRevision(SqliteConnection connection) => Write(connection, Revision, Guid.NewGuid().ToString("N"));
}
