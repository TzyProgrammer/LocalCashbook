using System.Security.Cryptography;
using LocalCashbook.Core.Contracts;
using LocalCashbook.Core.Rules;
using Microsoft.Data.Sqlite;
using SQLitePCL;

namespace LocalCashbook.Core.Storage;

/// <summary>
/// Owns the only connection to the ledger. The work runs on a background thread and always holds one lock,
/// so <see cref="Lock"/> waits for a running query, which takes milliseconds, and then closes the file.
/// </summary>
/// <remarks>
/// The ledger is encrypted with a random data key. That key is stored twice in keys.json, once wrapped with
/// the password and once with the recovery key, and it only stays in memory while a file is being opened.
/// </remarks>
public sealed class Vault : IVault, IDisposable
{
    public const int AttemptsBeforePause = 5;

    public static readonly TimeSpan PauseLength = TimeSpan.FromMinutes(1);

    private readonly System.Threading.Lock _sync = new();
    private readonly DataFolder _folder;
    private readonly TimeProvider _time;

    private SqliteConnection? _connection;
    private int _wrongAttempts;
    private long? _pausedSince;

    public Vault(DataFolder folder, TimeProvider? time = null)
    {
        ArgumentNullException.ThrowIfNull(folder);
        _folder = folder;
        _time = time ?? TimeProvider.System;
        State = FindState();
    }

    public event EventHandler? StateChanged;

    /// <summary>Raised with the open ledger right before it is locked or closed. Handlers must not throw.</summary>
    internal event Action<SqliteConnection>? Closing;

    public VaultState State { get; private set; }

    public TimeSpan RetryAfter
    {
        get
        {
            var left = _pausedSince is { } since ? PauseLength - _time.GetElapsedTime(since) : TimeSpan.Zero;
            return left > TimeSpan.Zero ? left : TimeSpan.Zero;
        }
    }

    public string GenerateRecoveryKey() => RecoveryKey.Generate();

    public async Task CreateAsync(string password, string recoveryKey, IReadOnlyList<NewWallet> wallets)
    {
        RequireLongEnough(password);
        var normalizedKey = RequireComplete(recoveryKey);
        var names = wallets.Select(wallet => wallet.Name.Trim()).ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (names.Count == 0 || names.Count < wallets.Count || names.Contains(string.Empty))
        {
            throw new ArgumentException("There must be at least one wallet, and every wallet needs a name of its own.", nameof(wallets));
        }

        await RunAsync(() =>
        {
            Create(password, normalizedKey, wallets);
            return UnlockResult.Success;
        });
    }

    public Task<UnlockResult> UnlockAsync(string password) => RunAsync(() =>
    {
        if (RetryAfter > TimeSpan.Zero)
        {
            return UnlockResult.TooManyAttempts;
        }

        var result = Unwrap(keys => keys.Password, password, out var keys, out var dataKey);
        CountAttempt(result);
        return result == UnlockResult.Success ? Open(keys, dataKey) : result;
    });

    public Task<UnlockResult> CheckRecoveryKeyAsync(string recoveryKey) => RunAsync(() =>
    {
        var result = UnwrapWithRecoveryKey(recoveryKey, out _, out var dataKey);
        CryptographicOperations.ZeroMemory(dataKey);
        return result;
    });

    public Task<UnlockResult> ResetPasswordAsync(string recoveryKey, string newPassword)
    {
        RequireLongEnough(newPassword);
        return RunAsync(() =>
        {
            var result = UnwrapWithRecoveryKey(recoveryKey, out var keys, out var dataKey);
            if (result != UnlockResult.Success)
            {
                return result;
            }

            SavePassword(keys, dataKey, newPassword);
            _pausedSince = null;
            return Open(keys, dataKey);
        });
    }

    public async Task<bool> ChangePasswordAsync(string currentPassword, string newPassword)
    {
        RequireLongEnough(newPassword);
        return await RunAsync(() =>
        {
            var result = Unwrap(keys => keys.Password, currentPassword, out var keys, out var dataKey);
            if (result == UnlockResult.Success)
            {
                SavePassword(keys, dataKey, newPassword);
                CryptographicOperations.ZeroMemory(dataKey);
            }

            return result;
        }) == UnlockResult.Success;
    }

    public async Task<bool> RenewRecoveryKeyAsync(string password, string recoveryKey)
    {
        var normalizedKey = RequireComplete(recoveryKey);
        return await RunAsync(() =>
        {
            var result = Unwrap(keys => keys.Password, password, out _, out var dataKey);
            if (result == UnlockResult.Success)
            {
                ReplaceDataKey(dataKey, password, normalizedKey);
            }

            return result;
        }) == UnlockResult.Success;
    }

    public Task<DateOnly?> GetRecoveryKeyDateAsync() => Task.Run(() => KeyFile.Read(_folder.KeyFilePath)?.Recovery.CreatedOn);

    public void Lock()
    {
        lock (_sync)
        {
            if (_connection is null)
            {
                return;
            }

            AnnounceClosing();
            CloseConnection();
            State = VaultState.Locked;
        }

        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    public void Dispose()
    {
        lock (_sync)
        {
            AnnounceClosing();
            CloseConnection();
        }
    }

    /// <exception cref="VaultLockedException">The ledger is locked.</exception>
    internal Task<T> QueryAsync<T>(Func<SqliteConnection, T> query) => Task.Run(() =>
    {
        lock (_sync)
        {
            return query(_connection ?? throw new VaultLockedException());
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

    /// <summary>
    /// Puts another ledger in charge. It is complete and has been checked before anything changes, and a crash at any
    /// moment after that leaves one of the two in charge.
    /// </summary>
    /// <param name="prepare">Writes the new ledger to <see cref="DataFolder.DraftPath"/>, and returns the keys that open it.</param>
    /// <param name="keepCurrent">Saves what is about to be replaced. Gets no connection when nothing is open.</param>
    internal async Task<UnlockResult> ReplaceAsync(
        Func<(UnlockResult Result, KeyFile? Keys, byte[] DataKey)> prepare, Action<SqliteConnection?> keepCurrent)
    {
        var stateBefore = State;
        var result = await RunAsync(() =>
        {
            var (result, keys, dataKey) = prepare();
            if (result != UnlockResult.Success)
            {
                return result;
            }

            keepCurrent(_connection);
            return Install(keys! with { Ledger = _folder.NextLedgerName() }, dataKey);
        });

        if (result == UnlockResult.Success && stateBefore == VaultState.Unlocked)
        {
            // The state is still the same, but everything that has been read is about the old ledger.
            StateChanged?.Invoke(this, EventArgs.Empty);
        }

        return result;
    }

    private async Task<UnlockResult> RunAsync(Func<UnlockResult> work)
    {
        var stateBefore = State;
        try
        {
            return await Task.Run(() =>
            {
                lock (_sync)
                {
                    return work();
                }
            });
        }
        finally
        {
            if (State != stateBefore)
            {
                StateChanged?.Invoke(this, EventArgs.Empty);
            }
        }
    }

    private VaultState FindState()
    {
        var keys = KeyFile.Read(_folder.KeyFilePath);

        // The computer went down between writing keys.json and giving a new ledger its name.
        if (keys is not null && File.Exists(_folder.DraftPath) && !File.Exists(_folder.PathOf(keys.Ledger)))
        {
            AtomicFile.Move(_folder.DraftPath, _folder.PathOf(keys.Ledger));
        }

        var ledgers = _folder.FindLedgers();
        if (!File.Exists(_folder.KeyFilePath) && ledgers.Count == 0)
        {
            return VaultState.New;
        }

        return keys is not null && ledgers.Contains(keys.Ledger) ? VaultState.Locked : VaultState.Unreadable;
    }

    private void Create(string password, string recoveryKey, IReadOnlyList<NewWallet> wallets)
    {
        if (State != VaultState.New)
        {
            throw new InvalidOperationException("The folder already has a ledger.");
        }

        _folder.Create();
        DataFolder.DeleteDatabase(_folder.DraftPath);

        var dataKey = RandomNumberGenerator.GetBytes(WrappedKey.DataKeyLength);
        try
        {
            using var connection = LedgerFile.Create(_folder.DraftPath, dataKey);
            Migrations.Apply(connection);
            StartingData.Insert(connection, wallets);
            Backups.RemindAfterAWeek(connection, _time.Today());
        }
        catch (SqliteException e)
        {
            throw new IOException("The new ledger could not be written.", e);
        }

        if (Install(WrapDataKey(_folder.NextLedgerName(), dataKey, password, recoveryKey), dataKey) != UnlockResult.Success)
        {
            throw new IOException("The new ledger could not be opened.");
        }
    }

    /// <summary>
    /// Puts the complete ledger at <see cref="DataFolder.DraftPath"/> in charge. When there is a keys.json already,
    /// replacing it is the last step, so a crash before that changes nothing. When there is none, it has to come
    /// first, because a ledger without keys looks damaged, and <see cref="FindState"/> does the rest after a crash.
    /// </summary>
    private UnlockResult Install(KeyFile keys, byte[] dataKey)
    {
        var isReplacement = File.Exists(_folder.KeyFilePath);
        if (!isReplacement)
        {
            keys.Save(_folder.KeyFilePath);
        }

        AtomicFile.Move(_folder.DraftPath, _folder.PathOf(keys.Ledger));
        if (isReplacement)
        {
            keys.Save(_folder.KeyFilePath);
        }

        var result = Open(keys, dataKey);
        if (result != UnlockResult.Success)
        {
            // Whatever would still be written to the old ledger now would be lost.
            State = VaultState.Locked;
        }

        return result;
    }

    private UnlockResult UnwrapWithRecoveryKey(string recoveryKey, out KeyFile keys, out byte[] dataKey)
    {
        // An incomplete key becomes an empty text here, which never opens anything.
        RecoveryKey.TryNormalize(recoveryKey, out var normalizedKey);
        return Unwrap(k => k.Recovery, normalizedKey, out keys, out dataKey);
    }

    private UnlockResult Unwrap(Func<KeyFile, WrappedKey> choose, string secret, out KeyFile keys, out byte[] dataKey)
    {
        dataKey = [];
        keys = KeyFile.Read(_folder.KeyFilePath)!;
        if (keys is null)
        {
            return UnlockResult.Unreadable;
        }

        if (keys.Version > KeyFile.CurrentVersion)
        {
            return UnlockResult.NewerVersion;
        }

        dataKey = choose(keys).Unwrap(secret, keys.Kdf) ?? [];
        return dataKey.Length > 0 ? UnlockResult.Success : UnlockResult.WrongSecret;
    }

    /// <summary>Opens the ledger and erases the data key, which SQLite has copied by then.</summary>
    private UnlockResult Open(KeyFile keys, byte[] dataKey)
    {
        CloseConnection();
        SqliteConnection? connection = null;
        try
        {
            connection = LedgerFile.Open(_folder.PathOf(keys.Ledger), dataKey);
            if (Migrations.Compare(connection) is var result and not UnlockResult.Success)
            {
                connection.Dispose();
                return result;
            }

            // Now, while a backup can still be chosen, and not halfway through a page. It takes a tenth of a second
            // for twenty thousand transactions.
            LedgerFile.RequireIntact(connection);
        }
        catch (Exception e) when (e is SqliteException or InvalidDataException)
        {
            connection?.Dispose();
            return UnlockResult.Unreadable;
        }
        finally
        {
            CryptographicOperations.ZeroMemory(dataKey);
        }

        _connection = connection;
        State = VaultState.Unlocked;
        DeleteLeftovers(keys.Ledger);
        return UnlockResult.Success;
    }

    private void SavePassword(KeyFile keys, byte[] dataKey, string newPassword) =>
        (keys with { Password = WrappedKey.Wrap(dataKey, newPassword, keys.Kdf) }).Save(_folder.KeyFilePath);

    /// <summary>
    /// Writes a complete new file first, and only then points keys.json at it. A crash at any moment leaves
    /// one of the two files in charge, and both hold the same transactions.
    /// </summary>
    private void ReplaceDataKey(byte[] dataKey, string password, string recoveryKey)
    {
        var current = _connection ?? throw new VaultLockedException();
        var newDataKey = RandomNumberGenerator.GetBytes(WrappedKey.DataKeyLength);
        try
        {
            DataFolder.DeleteDatabase(_folder.DraftPath);
            LedgerFile.CopyWithNewKey(current, _folder.DraftPath, dataKey, newDataKey);
        }
        catch (SqliteException e)
        {
            throw new IOException("The ledger could not be encrypted again.", e);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(dataKey);
        }

        if (LedgerFile.Check(_folder.DraftPath, newDataKey) != UnlockResult.Success
            || Install(WrapDataKey(_folder.NextLedgerName(), newDataKey, password, recoveryKey), newDataKey) != UnlockResult.Success)
        {
            throw new IOException("The ledger could not be encrypted again.");
        }
    }

    private KeyFile WrapDataKey(string ledger, byte[] dataKey, string password, string recoveryKey)
    {
        var kdf = KdfSettings.Default;
        return new KeyFile(
            KeyFile.CurrentVersion,
            ledger,
            kdf,
            WrappedKey.Wrap(dataKey, password, kdf),
            WrappedKey.Wrap(dataKey, recoveryKey, kdf) with { CreatedOn = _time.Today() });
    }

    /// <summary>Clears what has been replaced, and what an interruption left behind.</summary>
    private void DeleteLeftovers(string current)
    {
        string[] leftovers = [.. _folder.FindLedgers().Where(name => name != current).Select(_folder.PathOf), _folder.DraftPath, _folder.CopyPath];
        foreach (var leftover in leftovers)
        {
            DataFolder.TryDeleteDatabase(leftover);
        }
    }

    private void CountAttempt(UnlockResult result)
    {
        if (result == UnlockResult.Success)
        {
            _wrongAttempts = 0;
        }
        else if (result == UnlockResult.WrongSecret && ++_wrongAttempts % AttemptsBeforePause == 0)
        {
            _pausedSince = _time.GetTimestamp();
        }
    }

    private void AnnounceClosing()
    {
        if (_connection is not null)
        {
            Closing?.Invoke(_connection);
        }
    }

    private void CloseConnection()
    {
        _connection?.Dispose();
        _connection = null;
    }

    private static string RequireComplete(string recoveryKey) => RecoveryKey.TryNormalize(recoveryKey, out var normalizedKey)
        ? normalizedKey
        : throw new ArgumentException("The recovery key is incomplete.", nameof(recoveryKey));

    private static void RequireLongEnough(string password)
    {
        if (!PasswordRules.IsLongEnough(password))
        {
            throw new ArgumentException($"A password needs at least {PasswordRules.MinimumLength} characters.", nameof(password));
        }
    }
}
