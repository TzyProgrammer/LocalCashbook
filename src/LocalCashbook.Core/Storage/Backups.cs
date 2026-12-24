using System.Globalization;
using System.Security.Cryptography;
using LocalCashbook.Core.Contracts;
using LocalCashbook.Core.Rules;
using Microsoft.Data.Sqlite;

namespace LocalCashbook.Core.Storage;

public sealed class Backups : IBackups
{
    public const int DaysKept = 7;

    private const int ReplacedKept = 3;
    private const int DaysBetweenReminders = 7;

    // The owner can come across these files, so their names are in Indonesian. A file with any other name was put there
    // by the owner, and is never deleted.
    private const string DailySuffix = " otomatis";
    private const string ReplacedSuffix = " sebelum dipulihkan";

    private readonly Vault _vault;
    private readonly DataFolder _folder;
    private readonly TimeProvider _time;

    public Backups(Vault vault, DataFolder folder, TimeProvider? time = null)
    {
        ArgumentNullException.ThrowIfNull(vault);
        ArgumentNullException.ThrowIfNull(folder);
        _vault = vault;
        _folder = folder;
        _time = time ?? TimeProvider.System;
        vault.Closing += CreateDailyIfPossible;
    }

    public event EventHandler<BackupInfo>? Restored;

    public string SuggestedName => NameFor(_time.Today());

    public Task<IReadOnlyList<BackupInfo>> ListAsync() => Task.Run<IReadOnlyList<BackupInfo>>(() =>
        [.. FindFiles().Select(Describe).OfType<BackupInfo>().OrderByDescending(backup => backup.CreatedAt)]);

    public Task<BackupInfo?> FindAsync(string path) => Task.Run(() => Describe(path));

    public Task<BackupStatus> GetStatusAsync() => _vault.QueryAsync(connection =>
    {
        var remindOn = SettingsTable.Read(connection, SettingsTable.RemindOn);
        return new BackupStatus(
            FindNewestDaily()?.CreatedAt,
            SettingsTable.Read(connection, SettingsTable.CopiedAt) is { } copiedAt
                ? DateTimeOffset.ParseExact(copiedAt, "O", CultureInfo.InvariantCulture)
                : null,
            Settings.HasWeeklyReminder(connection)
                && (remindOn is null || DateOnly.ParseExact(remindOn, "O", CultureInfo.InvariantCulture) <= _time.Today()));
    });

    public Task CreateDailyAsync() => _vault.QueryAsync(connection =>
    {
        CreateDaily(connection);
        return true;
    });

    public async Task CopyToAsync(string path)
    {
        await _vault.QueryAsync(connection =>
        {
            Write(connection, path);
            return BackupFile.IsIntact(path) ? true : throw new IOException("The copy is not the same as the original.");
        });
        await _vault.ChangeAsync(connection =>
        {
            SettingsTable.Write(connection, SettingsTable.CopiedAt, _time.GetLocalNow().ToString("O", CultureInfo.InvariantCulture));
            RemindAfterAWeek(connection, _time.Today());
            return true;
        });
    }

    public Task PostponeReminderAsync() => _vault.ChangeAsync(connection =>
    {
        RemindOn(connection, _time.Today().AddDays(1));
        return true;
    });

    public async Task<UnlockResult> RestoreAsync(string path, string secret)
    {
        ArgumentNullException.ThrowIfNull(secret);
        var backup = await FindAsync(path);
        var result = await _vault.ReplaceAsync(
            () => Unpack(path, secret),
            current =>
            {
                if (current is null)
                {
                    _folder.SetAside(_time.GetLocalNow());
                }
                else
                {
                    var now = _time.GetLocalNow().ToString("HH.mm.ss", CultureInfo.InvariantCulture);
                    Write(current, PathOf($"{NameFor(_time.Today())} {now}{ReplacedSuffix}"));
                    DeleteOldest(FindFiles().Where(file => KindOf(file) == BackupKind.Replaced), ReplacedKept);
                }
            });
        if (result == UnlockResult.Success)
        {
            Restored?.Invoke(this, backup!);
        }

        return result;
    }

    /// <summary>Also for a ledger that has just been created, because then there is nothing worth copying yet.</summary>
    internal static void RemindAfterAWeek(SqliteConnection connection, DateOnly today) => RemindOn(connection, today.AddDays(DaysBetweenReminders));

    /// <summary>Puts the ledger from a backup at the place where a new ledger is written, and checks that it can be used.</summary>
    private (UnlockResult Result, KeyFile? Keys, byte[] DataKey) Unpack(string path, string secret)
    {
        if (BackupFile.ReadManifest(path) is not { } manifest || BackupFile.ReadKeys(path) is not { } keys)
        {
            return (UnlockResult.Unreadable, null, []);
        }

        if (manifest.Version > BackupManifest.CurrentVersion || keys.Version > KeyFile.CurrentVersion)
        {
            return (UnlockResult.NewerVersion, null, []);
        }

        var dataKey = (RecoveryKey.TryNormalize(secret, out var recoveryKey) ? keys.Recovery.Unwrap(recoveryKey, keys.Kdf) : null)
            ?? keys.Password.Unwrap(secret, keys.Kdf);
        if (dataKey is null)
        {
            return (UnlockResult.WrongSecret, null, []);
        }

        _folder.Create();
        DataFolder.DeleteDatabase(_folder.DraftPath);
        var result = BackupFile.Extract(path, _folder.DraftPath) ? LedgerFile.Check(_folder.DraftPath, dataKey) : UnlockResult.Unreadable;
        if (result != UnlockResult.Success)
        {
            CryptographicOperations.ZeroMemory(dataKey);
            DataFolder.TryDeleteDatabase(_folder.DraftPath);
        }

        return (result, keys, dataKey);
    }

    private void CreateDaily(SqliteConnection connection)
    {
        var newest = FindNewestDaily();
        if (newest is not null
            && newest.Revision == SettingsTable.ReadRevision(connection)
            && newest.KeysSha256 == BackupFile.HashOf(AtomicFile.Read(_folder.KeyFilePath)))
        {
            return;
        }

        Write(connection, PathOf(NameFor(_time.Today()) + DailySuffix));
        DeleteOldest(FindFiles().Where(file => KindOf(file) == BackupKind.Daily), DaysKept);
    }

    /// <summary>Locking must always work, also when the disk is full or the ledger is damaged. The next time that it is open, the copy is made after all.</summary>
    private void CreateDailyIfPossible(SqliteConnection connection)
    {
        try
        {
            CreateDaily(connection);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or SqliteException)
        {
            // CreateDailyAsync tries again, and tells the owner when it still fails.
        }
    }

    private void Write(SqliteConnection connection, string path)
    {
        try
        {
            Directory.CreateDirectory(_folder.BackupsPath);

            // What is left of a backup that was being written when the computer went down.
            DeleteOldest(Directory.GetFiles(_folder.BackupsPath, "*" + AtomicFile.TemporaryExtension), kept: 0);
            DataFolder.DeleteDatabase(_folder.CopyPath);
            connection.Execute("VACUUM INTO $path", ("$path", _folder.CopyPath));
            BackupFile.Write(path, _folder.CopyPath, AtomicFile.Read(_folder.KeyFilePath), new BackupManifest(
                BackupManifest.CurrentVersion,
                typeof(Backups).Assembly.GetName().Version!.ToString(3),
                _time.GetLocalNow(),
                (int)connection.Number("SELECT count(*) FROM transactions WHERE deleted_at IS NULL"),
                SettingsTable.ReadRevision(connection),
                LedgerSha256: string.Empty,
                KeysSha256: string.Empty));
        }
        catch (Exception e) when (e is SqliteException or UnauthorizedAccessException)
        {
            throw new IOException("The backup could not be written.", e);
        }
        finally
        {
            DataFolder.TryDeleteDatabase(_folder.CopyPath);
        }
    }

    private static void RemindOn(SqliteConnection connection, DateOnly day) =>
        SettingsTable.Write(connection, SettingsTable.RemindOn, day.ToString("O", CultureInfo.InvariantCulture));

    private string PathOf(string name) => Path.Combine(_folder.BackupsPath, name + BackupFile.Extension);

    private string[] FindFiles() => Directory.Exists(_folder.BackupsPath) ? Directory.GetFiles(_folder.BackupsPath, "*" + BackupFile.Extension) : [];

    /// <summary>The names start with the date, so the last name in the alphabet is the newest.</summary>
    private BackupManifest? FindNewestDaily() => FindFiles()
        .Where(file => KindOf(file) == BackupKind.Daily)
        .OrderDescending(StringComparer.Ordinal)
        .Select(TryReadManifest)
        .FirstOrDefault(manifest => manifest is not null);

    private BackupInfo? Describe(string path) =>
        TryReadManifest(path) is { } manifest ? new BackupInfo(path, KindOf(path), manifest.CreatedAt, manifest.Transactions) : null;

    private BackupKind KindOf(string path)
    {
        var isOurs = Path.GetFullPath(Path.GetDirectoryName(path) ?? string.Empty) == _folder.BackupsPath;
        return Path.GetFileNameWithoutExtension(path) switch
        {
            var name when isOurs && name.EndsWith(DailySuffix, StringComparison.Ordinal) => BackupKind.Daily,
            var name when isOurs && name.EndsWith(ReplacedSuffix, StringComparison.Ordinal) => BackupKind.Replaced,
            _ => BackupKind.Copy,
        };
    }

    private static BackupManifest? TryReadManifest(string path)
    {
        try
        {
            return BackupFile.ReadManifest(path);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private static string NameFor(DateOnly day) => string.Create(CultureInfo.InvariantCulture, $"LocalCashbook {day:yyyy-MM-dd}");

    private static void DeleteOldest(IEnumerable<string> files, int kept)
    {
        foreach (var file in files.OrderDescending(StringComparer.Ordinal).Skip(kept))
        {
            try
            {
                File.Delete(file);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                // Another program is reading it. There is a next time.
            }
        }
    }
}
