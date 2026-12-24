namespace LocalCashbook.Core.Contracts;

/// <summary>Remembers what the owner has chosen. The choices are part of the ledger, so they are encrypted and move along with a backup.</summary>
public interface ISettings
{
    /// <exception cref="VaultLockedException">The ledger is locked.</exception>
    Task<Preferences> GetAsync();

    /// <exception cref="VaultLockedException">The ledger is locked.</exception>
    /// <exception cref="IOException">The choices could not be written.</exception>
    Task SaveAsync(Preferences preferences);
}

/// <param name="AutoLockMinutes">After how many minutes without input the application locks itself.</param>
/// <param name="HasWeeklyReminder">Whether to remind the owner every week to save a backup somewhere else.</param>
public sealed record Preferences(int AutoLockMinutes = Preferences.DefaultAutoLockMinutes, bool HasWeeklyReminder = true)
{
    public const int DefaultAutoLockMinutes = 5;

    /// <summary>There is no "never", because then a forgotten laptop would stay open.</summary>
    public static IReadOnlyList<int> AutoLockChoices { get; } = [1, 5, 15];
}
