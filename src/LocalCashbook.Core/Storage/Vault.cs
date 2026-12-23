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
        if (!RecoveryKey.TryNormalize(recoveryKey, out var normalizedKey))
        {
            throw new ArgumentException("The recovery key is incomplete.", nameof(recoveryKey));
        }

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

    public async Task<string?> RenewRecoveryKeyAsync(string password)
    {
        string? recoveryKey = null;
        await RunAsync(() =>
        {
            var result = Unwrap(keys => keys.Password, password, out var keys, out var dataKey);
            if (result == UnlockResult.Success)
            {
                recoveryKey = RecoveryKey.Generate();
                ReplaceDataKey(keys, dataKey, password, recoveryKey);
            }

            return result;
        });
        return recoveryKey;
    }

    public void Lock()
    {
        lock (_sync)
        {
            if (_connection is null)
            {
                return;
            }

            CloseConnection();
            State = VaultState.Locked;
        }

        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    public void Dispose()
    {
        lock (_sync)
        {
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
            transaction.Commit();
            return result;
        }
        catch (SqliteException e) when (e.SqliteErrorCode is raw.SQLITE_FULL or raw.SQLITE_IOERR or raw.SQLITE_READONLY)
        {
            throw new IOException("The change could not be written.", e);
        }
    });

    private async Task<UnlockResult> RunAsync(Func<UnlockResult> work)
    {
        var stateBefore = State;
        var result = await Task.Run(() =>
        {
            lock (_sync)
            {
                return work();
            }
        });

        if (State != stateBefore)
        {
            StateChanged?.Invoke(this, EventArgs.Empty);
        }

        return result;
    }

    private VaultState FindState()
    {
        var keys = KeyFile.Read(_folder.KeyFilePath);

        // The computer went down between writing keys.json and naming the first ledger.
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
        }
        catch (SqliteException e)
        {
            throw new IOException("The new ledger could not be written.", e);
        }

        var keys = WrapDataKey(DataFolder.LedgerName(1), dataKey, password, recoveryKey);
        keys.Save(_folder.KeyFilePath);
        AtomicFile.Move(_folder.DraftPath, _folder.PathOf(keys.Ledger));

        if (Open(keys, dataKey) != UnlockResult.Success)
        {
            throw new IOException("The new ledger could not be opened.");
        }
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
            var version = Migrations.VersionOf(connection);
            if (version != Migrations.LatestVersion)
            {
                connection.Dispose();
                return version > Migrations.LatestVersion ? UnlockResult.NewerVersion : UnlockResult.Unreadable;
            }
        }
        catch (SqliteException)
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
        DeleteOtherLedgers(keys.Ledger);
        return UnlockResult.Success;
    }

    private void SavePassword(KeyFile keys, byte[] dataKey, string newPassword) =>
        (keys with { Password = WrappedKey.Wrap(dataKey, newPassword, keys.Kdf) }).Save(_folder.KeyFilePath);

    /// <summary>
    /// Writes a complete new file first, and only then points keys.json at it. A crash at any moment leaves
    /// one of the two files in charge, and both hold the same transactions.
    /// </summary>
    private void ReplaceDataKey(KeyFile keys, byte[] dataKey, string password, string recoveryKey)
    {
        var current = _connection ?? throw new VaultLockedException();
        var newLedger = DataFolder.NextLedgerName(keys.Ledger);
        var newDataKey = RandomNumberGenerator.GetBytes(WrappedKey.DataKeyLength);

        DataFolder.DeleteDatabase(_folder.PathOf(newLedger));
        LedgerFile.CopyWithNewKey(current, _folder.PathOf(newLedger), dataKey, newDataKey);

        var replacement = LedgerFile.Open(_folder.PathOf(newLedger), newDataKey);
        try
        {
            LedgerFile.RequireIntact(replacement);
            WrapDataKey(newLedger, newDataKey, password, recoveryKey).Save(_folder.KeyFilePath);
        }
        catch
        {
            replacement.Dispose();
            throw;
        }

        CloseConnection();
        _connection = replacement;
        DeleteOtherLedgers(newLedger);
        CryptographicOperations.ZeroMemory(dataKey);
        CryptographicOperations.ZeroMemory(newDataKey);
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

    /// <summary>Clears what an interrupted key change left behind. A file that is still in use waits until next time.</summary>
    private void DeleteOtherLedgers(string current)
    {
        foreach (var ledger in _folder.FindLedgers().Where(name => name != current))
        {
            try
            {
                DataFolder.DeleteDatabase(_folder.PathOf(ledger));
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                // Harmless: no key opens this file any more.
            }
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

    private void CloseConnection()
    {
        _connection?.Dispose();
        _connection = null;
    }

    private static void RequireLongEnough(string password)
    {
        if (!PasswordRules.IsLongEnough(password))
        {
            throw new ArgumentException($"A password needs at least {PasswordRules.MinimumLength} characters.", nameof(password));
        }
    }
}
