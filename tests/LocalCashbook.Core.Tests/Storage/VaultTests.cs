using System.Text;
using LocalCashbook.Core.Contracts;
using LocalCashbook.Core.Storage;

namespace LocalCashbook.Core.Tests.Storage;

public sealed class VaultTests : IDisposable
{
    private const string Password = "kopi susu tiga gelas";
    private const string OtherPassword = "teh manis dua teko";
    private const string RecoveryKey = "K7QD-2MXF-9RTA-4HWN-8CPE-3VJB";

    private static readonly NewWallet[] Wallets =
    [
        new("Bank", WalletKind.Bank, 2_000_000),
        new("E-wallet", WalletKind.Ewallet, 0),
        new("Tunai", WalletKind.Cash, 200_000),
    ];

    private readonly TemporaryFolder _folder = new();
    private readonly ManualTime _time = new();

    public void Dispose() => _folder.Dispose();

    [Fact]
    public async Task A_ledger_can_be_created_locked_and_opened_again()
    {
        using var vault = OpenVault();
        Assert.Equal(VaultState.New, vault.State);

        await vault.CreateAsync(Password, RecoveryKey, Wallets);
        Assert.Equal(VaultState.Unlocked, vault.State);

        vault.Lock();
        Assert.Equal(VaultState.Locked, vault.State);
        await Assert.ThrowsAsync<VaultLockedException>(() => new Catalog(vault).GetWalletsAsync());

        Assert.Equal(UnlockResult.Success, await vault.UnlockAsync(Password));
        Assert.Equal(VaultState.Unlocked, vault.State);
        await AssertWalletsAreIntact(vault);
    }

    [Fact]
    public async Task The_ledger_opens_after_the_application_restarts()
    {
        await CreateLedger();

        using var vault = OpenVault();
        Assert.Equal(VaultState.Locked, vault.State);
        Assert.Equal(UnlockResult.Success, await vault.UnlockAsync(Password));
        await AssertWalletsAreIntact(vault);
    }

    [Fact]
    public async Task Every_change_of_state_is_announced_once()
    {
        using var vault = OpenVault();
        var states = new List<VaultState>();
        vault.StateChanged += (_, _) => states.Add(vault.State);

        await vault.CreateAsync(Password, RecoveryKey, Wallets);
        vault.Lock();
        vault.Lock();
        await vault.UnlockAsync(OtherPassword);
        await vault.UnlockAsync(Password);

        Assert.Equal([VaultState.Unlocked, VaultState.Locked, VaultState.Unlocked], states);
    }

    [Fact]
    public async Task A_wrong_password_is_refused()
    {
        await CreateLedger();
        using var vault = OpenVault();

        Assert.Equal(UnlockResult.WrongSecret, await vault.UnlockAsync(OtherPassword));
        Assert.Equal(UnlockResult.WrongSecret, await vault.UnlockAsync(string.Empty));
        Assert.Equal(VaultState.Locked, vault.State);
    }

    [Fact]
    public async Task Five_wrong_passwords_cause_a_pause_of_one_minute()
    {
        await CreateLedger();
        using var vault = OpenVault();
        for (var i = 0; i < Vault.AttemptsBeforePause; i++)
        {
            Assert.Equal(TimeSpan.Zero, vault.RetryAfter);
            Assert.Equal(UnlockResult.WrongSecret, await vault.UnlockAsync(OtherPassword));
        }

        Assert.Equal(Vault.PauseLength, vault.RetryAfter);
        Assert.Equal(UnlockResult.TooManyAttempts, await vault.UnlockAsync(Password));

        _time.Advance(TimeSpan.FromSeconds(59));
        Assert.Equal(UnlockResult.TooManyAttempts, await vault.UnlockAsync(Password));

        _time.Advance(TimeSpan.FromSeconds(1));
        Assert.Equal(TimeSpan.Zero, vault.RetryAfter);
        Assert.Equal(UnlockResult.Success, await vault.UnlockAsync(Password));
    }

    [Fact]
    public async Task The_recovery_key_replaces_a_forgotten_password()
    {
        await CreateLedger();
        using var vault = OpenVault();

        Assert.Equal(UnlockResult.Success, await vault.CheckRecoveryKeyAsync("k7qd2mxf9rta4hwn8cpe3vjb"));
        Assert.Equal(VaultState.Locked, vault.State);
        Assert.Equal(UnlockResult.Success, await vault.ResetPasswordAsync(RecoveryKey, OtherPassword));
        await AssertWalletsAreIntact(vault);

        vault.Lock();
        Assert.Equal(UnlockResult.WrongSecret, await vault.UnlockAsync(Password));
        Assert.Equal(UnlockResult.Success, await vault.UnlockAsync(OtherPassword));
    }

    [Theory]
    [InlineData("K7QD-2MXF-9RTA-4HWN-8CPE-3VJC")]
    [InlineData("K7QD-2MXF")]
    public async Task A_wrong_recovery_key_changes_nothing(string wrongKey)
    {
        await CreateLedger();
        using var vault = OpenVault();

        Assert.Equal(UnlockResult.WrongSecret, await vault.CheckRecoveryKeyAsync(wrongKey));
        Assert.Equal(UnlockResult.WrongSecret, await vault.ResetPasswordAsync(wrongKey, OtherPassword));
        Assert.Equal(UnlockResult.Success, await vault.UnlockAsync(Password));
    }

    [Fact]
    public async Task Changing_the_password_does_not_rewrite_the_ledger()
    {
        using var vault = OpenVault();
        await vault.CreateAsync(Password, RecoveryKey, Wallets);

        Assert.False(await vault.ChangePasswordAsync(OtherPassword, "tidak akan dipakai"));
        Assert.True(await vault.ChangePasswordAsync(Password, OtherPassword));
        Assert.Contains("ledger-1.db", _folder.FileNames);

        vault.Lock();
        Assert.Equal(UnlockResult.WrongSecret, await vault.UnlockAsync(Password));
        Assert.Equal(UnlockResult.Success, await vault.UnlockAsync(OtherPassword));
        vault.Lock();
        Assert.Equal(UnlockResult.Success, await vault.CheckRecoveryKeyAsync(RecoveryKey));
    }

    [Fact]
    public async Task A_new_recovery_key_makes_the_old_one_and_old_copies_useless()
    {
        using var vault = OpenVault();
        await vault.CreateAsync(Password, RecoveryKey, Wallets);
        var oldKeys = await File.ReadAllBytesAsync(_folder.Data.KeyFilePath, TestContext.Current.CancellationToken);

        Assert.Null(await vault.RenewRecoveryKeyAsync(OtherPassword));
        var newKey = await vault.RenewRecoveryKeyAsync(Password);

        Assert.NotNull(newKey);
        await AssertWalletsAreIntact(vault);
        vault.Lock();
        Assert.Equal(["keys.json", "ledger-2.db"], _folder.FileNames);
        Assert.Equal(UnlockResult.WrongSecret, await vault.CheckRecoveryKeyAsync(RecoveryKey));
        Assert.Equal(UnlockResult.Success, await vault.CheckRecoveryKeyAsync(newKey));
        Assert.Equal(UnlockResult.Success, await vault.UnlockAsync(Password));
        vault.Lock();

        // Someone who has an old copy of keys.json and knows the password still cannot open today's file.
        var stolen = Encoding.UTF8.GetString(oldKeys).Replace("ledger-1.db", "ledger-2.db", StringComparison.Ordinal);
        await File.WriteAllTextAsync(_folder.Data.KeyFilePath, stolen, TestContext.Current.CancellationToken);
        Assert.Equal(UnlockResult.Unreadable, await vault.UnlockAsync(Password));
    }

    [Fact]
    public async Task No_secret_or_name_can_be_read_from_the_files()
    {
        const string name = "Tabungan Bank Nusantara";
        using var vault = OpenVault();
        await vault.CreateAsync(Password, RecoveryKey, [new NewWallet(name, WalletKind.Bank, 1_000)]);
        AssertNothingReadable();

        vault.Lock();
        AssertNothingReadable();

        void AssertNothingReadable()
        {
            foreach (var file in Directory.EnumerateFiles(_folder.Data.Path))
            {
                var content = ReadSharedFile(file);
                foreach (var secret in (string[])[name, Password, RecoveryKey, "SQLite format 3", "CREATE TABLE", "wallets"])
                {
                    Assert.False(content.Contains(secret, StringComparison.Ordinal), $"{Path.GetFileName(file)} contains \"{secret}\".");
                }
            }
        }
    }

    [Fact]
    public async Task An_interrupted_first_run_is_finished_on_the_next_start()
    {
        await CreateLedger();
        File.Move(_folder.Data.PathOf("ledger-1.db"), _folder.Data.DraftPath);

        using var vault = OpenVault();
        Assert.Equal(VaultState.Locked, vault.State);
        Assert.Equal(UnlockResult.Success, await vault.UnlockAsync(Password));
        await AssertWalletsAreIntact(vault);
    }

    [Fact]
    public async Task A_first_run_that_never_saved_its_keys_starts_over()
    {
        await File.WriteAllTextAsync(_folder.Data.DraftPath, "half a file", TestContext.Current.CancellationToken);

        using var vault = OpenVault();
        Assert.Equal(VaultState.New, vault.State);
        await vault.CreateAsync(Password, RecoveryKey, Wallets);
        await AssertWalletsAreIntact(vault);
    }

    [Fact]
    public async Task Files_from_an_interrupted_key_change_are_cleared()
    {
        await CreateLedger();
        File.Copy(_folder.Data.PathOf("ledger-1.db"), _folder.Data.PathOf("ledger-2.db"));

        using var vault = OpenVault();
        await vault.UnlockAsync(Password);
        await AssertWalletsAreIntact(vault);
        vault.Lock();
        Assert.Equal(["keys.json", "ledger-1.db"], _folder.FileNames);
    }

    [Theory]
    [InlineData("keys.json")]
    [InlineData("ledger-1.db")]
    public async Task Missing_files_are_never_mistaken_for_a_first_run(string missing)
    {
        await CreateLedger();
        File.Delete(_folder.Data.PathOf(missing));

        using var vault = OpenVault();
        Assert.Equal(VaultState.Unreadable, vault.State);
        await Assert.ThrowsAsync<InvalidOperationException>(() => vault.CreateAsync(Password, RecoveryKey, Wallets));
    }

    [Theory]
    [InlineData("")]
    [InlineData("{}")]
    [InlineData("not json")]
    [InlineData("""{"version":1,"ledger":"../ledger-1.db"}""")]
    public async Task A_damaged_key_file_is_reported(string content)
    {
        await CreateLedger();
        await File.WriteAllTextAsync(_folder.Data.KeyFilePath, content, TestContext.Current.CancellationToken);

        using var vault = OpenVault();
        Assert.Equal(VaultState.Unreadable, vault.State);
        Assert.Equal(UnlockResult.Unreadable, await vault.UnlockAsync(Password));
    }

    [Fact]
    public async Task A_damaged_ledger_is_reported()
    {
        await CreateLedger();
        await File.WriteAllBytesAsync(_folder.Data.PathOf("ledger-1.db"), new byte[8192], TestContext.Current.CancellationToken);

        using var vault = OpenVault();
        Assert.Equal(UnlockResult.Unreadable, await vault.UnlockAsync(Password));
        Assert.Equal(VaultState.Locked, vault.State);
    }

    [Fact]
    public async Task Data_from_a_newer_version_is_left_alone()
    {
        using (var newer = OpenVault())
        {
            await newer.CreateAsync(Password, RecoveryKey, Wallets);
            await newer.QueryAsync(connection => connection.Execute("PRAGMA user_version = 99"));
        }

        using var vault = OpenVault();
        Assert.Equal(UnlockResult.NewerVersion, await vault.UnlockAsync(Password));
        Assert.Equal(VaultState.Locked, vault.State);
    }

    [Fact]
    public async Task A_short_password_is_refused_before_anything_is_written()
    {
        using var vault = OpenVault();
        await Assert.ThrowsAsync<ArgumentException>(() => vault.CreateAsync("sembilan9", RecoveryKey, Wallets));
        Assert.Empty(_folder.FileNames);
    }

    [Theory]
    [InlineData]
    [InlineData("")]
    [InlineData("Bank", "bank ")]
    public async Task Wallets_without_a_name_of_their_own_are_refused_before_anything_is_written(params string[] names)
    {
        using var vault = OpenVault();
        var wallets = names.Select(name => new NewWallet(name, WalletKind.Bank, 1)).ToList();

        await Assert.ThrowsAsync<ArgumentException>(() => vault.CreateAsync(Password, RecoveryKey, wallets));
        Assert.Equal(VaultState.New, vault.State);
        Assert.Empty(_folder.FileNames);
    }

    [Fact]
    public async Task A_first_run_that_cannot_write_its_files_can_be_tried_again()
    {
        using var vault = OpenVault();

        // A folder with the name of a file makes writing impossible, like a full disk does.
        Directory.CreateDirectory(_folder.Data.PathOf("keys.json.tmp"));
        await Assert.ThrowsAnyAsync<Exception>(() => vault.CreateAsync(Password, RecoveryKey, Wallets));
        Assert.Equal(VaultState.New, vault.State);

        Directory.Delete(_folder.Data.PathOf("keys.json.tmp"));
        await vault.CreateAsync(Password, RecoveryKey, Wallets);
        await AssertWalletsAreIntact(vault);
    }

    private static string ReadSharedFile(string path)
    {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        using var reader = new StreamReader(stream, Encoding.Latin1);
        return reader.ReadToEnd();
    }

    private static async Task AssertWalletsAreIntact(Vault vault)
    {
        var wallets = await new Catalog(vault).GetWalletsAsync();
        Assert.Equal(Wallets, wallets.Select(w => new NewWallet(w.Name, w.Kind, w.OpeningBalance)));
        Assert.Equal(Wallets.Select(w => w.OpeningBalance), wallets.Select(w => w.Balance));
    }

    private Vault OpenVault() => new(_folder.Data, _time);

    private async Task CreateLedger()
    {
        using var vault = OpenVault();
        await vault.CreateAsync(Password, RecoveryKey, Wallets);
    }
}
