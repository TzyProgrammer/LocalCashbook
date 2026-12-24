using System.Globalization;
using LocalCashbook.Core.Contracts;
using Microsoft.Data.Sqlite;

namespace LocalCashbook.Core.Storage;

public sealed class Settings(LedgerStore store) : ISettings
{
    private const string On = "on";
    private const string Off = "off";

    public Task<Preferences> GetAsync() => store.QueryAsync(connection => new Preferences(
        int.TryParse(SettingsTable.Read(connection, SettingsTable.AutoLockMinutes), NumberStyles.None, CultureInfo.InvariantCulture, out var minutes)
            && Preferences.AutoLockChoices.Contains(minutes)
            ? minutes
            : Preferences.DefaultAutoLockMinutes,
        HasWeeklyReminder(connection)));

    internal static bool HasWeeklyReminder(SqliteConnection connection) => SettingsTable.Read(connection, SettingsTable.WeeklyReminder) != Off;

    public Task SaveAsync(Preferences preferences)
    {
        ArgumentNullException.ThrowIfNull(preferences);
        if (!Preferences.AutoLockChoices.Contains(preferences.AutoLockMinutes))
        {
            throw new ArgumentOutOfRangeException(nameof(preferences), preferences.AutoLockMinutes, "This is not one of the choices.");
        }

        return store.ChangeAsync(connection =>
        {
            SettingsTable.Write(connection, SettingsTable.AutoLockMinutes, preferences.AutoLockMinutes.ToString(CultureInfo.InvariantCulture));
            SettingsTable.Write(connection, SettingsTable.WeeklyReminder, preferences.HasWeeklyReminder ? On : Off);
            return true;
        });
    }
}
