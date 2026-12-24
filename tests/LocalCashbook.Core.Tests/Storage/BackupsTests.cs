using System.Diagnostics;
using System.IO.Compression;
using System.Text;
using LocalCashbook.Core.Contracts;
using LocalCashbook.Core.Storage;
using static LocalCashbook.Core.Tests.OpenLedger;

namespace LocalCashbook.Core.Tests.Storage;

public sealed class BackupsTests : IDisposable
{
    private const string OtherPassword = "teh manis dua teko";

    private readonly TemporaryFolder _stick = new();

    private string StickPath => _stick.Data.PathOf("salinan.lcbackup");

    public void Dispose() => _stick.Dispose();

    /// <summary>What the requirements ask for: a new installation, the same transactions, and the same balances.</summary>
    [Fact]
    public async Task A_backup_restored_on_a_new_computer_has_the_same_transactions_and_balances()
    {
        using var ledger = await CreateAsync(today: Day(6));
        await ledger.AddExampleAsync();
        await ledger.Catalog.SetArchivedAsync(ledger.Category("Hiburan"), isArchived: true);
        await ledger.Settings.SaveAsync(new Preferences(AutoLockMinutes: 15, HasWeeklyReminder: false));
        await ledger.Backups.CopyToAsync(StickPath);

        using var folder = new TemporaryFolder();
        using var vault = new Vault(folder.Data, ledger.Time);
        var backups = new Backups(vault, folder.Data, ledger.Time);
        Assert.Equal(VaultState.New, vault.State);
        Assert.Equal(new BackupInfo(StickPath, BackupKind.Copy, ledger.Time.GetLocalNow(), 6), await backups.FindAsync(StickPath));
        Assert.Equal(UnlockResult.Success, await backups.RestoreAsync(StickPath, Password));

        Assert.Equal(VaultState.Unlocked, vault.State);
        Assert.Equal((await ledger.PageAsync()).Rows, (await new Ledger(vault, ledger.Time).GetAsync(new LedgerFilter(January))).Rows);
        Assert.Equal(await ledger.Catalog.GetWalletsAsync(), await new Catalog(vault, ledger.Time).GetWalletsAsync());
        Assert.Equal(await ledger.Catalog.GetCategoriesAsync(includeArchived: true), await new Catalog(vault, ledger.Time).GetCategoriesAsync(includeArchived: true));
        Assert.Equal(new Preferences(15, false), await new Settings(vault).GetAsync());

        // It keeps working after a restart, and nothing is left over from restoring.
        vault.Lock();
        Assert.Equal(["keys.json", "ledger-1.db"], folder.FileNames);
        using var restarted = new Vault(folder.Data, ledger.Time);
        Assert.Equal((VaultState.Locked, UnlockResult.Success), (restarted.State, await restarted.UnlockAsync(Password)));
    }

    [Fact]
    public async Task A_backup_is_made_when_the_ledger_is_locked_but_only_after_a_change()
    {
        using var ledger = await CreateAsync(today: Day(6));
        Assert.Null((await ledger.Backups.GetStatusAsync()).Newest);
        await ledger.AddExampleAsync();
        await LockAndUnlockAsync(ledger);
        var first = Assert.Single(await ledger.Backups.ListAsync());
        Assert.Equal((BackupKind.Daily, ledger.Time.GetLocalNow(), 6), (first.Kind, first.CreatedAt, first.Transactions));
        Assert.Equal("LocalCashbook 2027-01-06 otomatis.lcbackup", Path.GetFileName(first.Path));

        ledger.Time.Advance(TimeSpan.FromHours(1));
        await LockAndUnlockAsync(ledger);
        await ledger.Backups.CreateDailyAsync();
        Assert.Equal([first], await ledger.Backups.ListAsync());

        // One file for each day, with the last state of that day in it.
        await ledger.AddAsync(ledger.Expense(6, "Makan", "Bakso", Cash, 20_000));
        await LockAndUnlockAsync(ledger);
        Assert.Equal([first with { CreatedAt = ledger.Time.GetLocalNow(), Transactions = 7 }], await ledger.Backups.ListAsync());
        Assert.Equal(ledger.Time.GetLocalNow(), (await ledger.Backups.GetStatusAsync()).Newest);

        // An old password must not be the only one that opens the newest backup.
        await ledger.Vault.ChangePasswordAsync(Password, OtherPassword);
        ledger.Vault.Lock();
        Assert.Equal(UnlockResult.WrongSecret, await ledger.Backups.RestoreAsync(first.Path, Password));
        Assert.Equal(UnlockResult.Success, await ledger.Backups.RestoreAsync(first.Path, OtherPassword));
    }

    [Fact]
    public async Task The_backups_of_the_last_seven_days_are_kept()
    {
        using var ledger = await CreateAsync(today: Day(1));
        ledger.Vault.Lock();
        var own = Path.Combine(ledger.Folder.BackupsPath, "LocalCashbook 2026-12-01.lcbackup");
        File.Copy((await ledger.Backups.ListAsync())[0].Path, own);
        var unfinished = Path.Combine(ledger.Folder.BackupsPath, "LocalCashbook 2026-12-31 otomatis.lcbackup.tmp");
        await File.WriteAllTextAsync(unfinished, "The computer went down.", TestContext.Current.CancellationToken);
        await ledger.Vault.UnlockAsync(Password);
        for (var day = 1; day <= 9; day++)
        {
            await ledger.AddAsync(ledger.Expense(day, "Makan", "Bakso", Cash, 1_000));
            await LockAndUnlockAsync(ledger);
            ledger.Time.Advance(TimeSpan.FromDays(1));
        }

        var backups = await ledger.Backups.ListAsync();
        Assert.Equal([9, 8, 7, 6, 5, 4, 3], backups.Where(backup => backup.Kind == BackupKind.Daily).Select(backup => backup.CreatedAt.Day));

        // A file that the owner has put there is not cleaned up.
        Assert.Contains(backups, backup => backup.Path == own);
        Assert.False(File.Exists(unfinished));
    }

    [Fact]
    public async Task Restoring_keeps_what_is_replaced_so_it_can_be_taken_back()
    {
        using var ledger = await CreateAsync(today: Day(6));
        await ledger.AddExampleAsync();
        await ledger.Backups.CopyToAsync(StickPath);
        await ledger.AddAsync(ledger.Expense(6, "Makan", "Bakso", Cash, 20_000));
        var announcements = 0;
        ledger.Vault.StateChanged += (_, _) => announcements++;

        Assert.Equal(UnlockResult.Success, await ledger.Backups.RestoreAsync(StickPath, Password));
        Assert.Equal((VaultState.Unlocked, 1), (ledger.Vault.State, announcements));
        Assert.Equal([5_499_000, 255_000, 150_000], await ledger.BalancesAsync());

        // Undo is about the ledger that is gone now.
        await ledger.Ledger.UndoAsync();
        Assert.Equal(6, (await ledger.PageAsync()).Rows.Count);

        var replaced = Assert.Single(await ledger.Backups.ListAsync(), backup => backup.Kind == BackupKind.Replaced);
        Assert.Equal((7, "LocalCashbook 2027-01-06 08.00.00 sebelum dipulihkan.lcbackup"), (replaced.Transactions, Path.GetFileName(replaced.Path)));
        Assert.Equal(UnlockResult.Success, await ledger.Backups.RestoreAsync(replaced.Path, Password));
        Assert.Equal([5_499_000, 255_000, 130_000], await ledger.BalancesAsync());
    }

    [Fact]
    public async Task The_password_and_the_recovery_key_of_the_backup_come_back()
    {
        using var ledger = await CreateAsync(today: Day(6));
        var newKey = ledger.Vault.GenerateRecoveryKey();
        Assert.True(await ledger.Vault.RenewRecoveryKeyAsync(Password, newKey));
        await ledger.Backups.CopyToAsync(StickPath);
        await ledger.Vault.ChangePasswordAsync(Password, OtherPassword);
        Assert.True(await ledger.Vault.RenewRecoveryKeyAsync(OtherPassword, ledger.Vault.GenerateRecoveryKey()));

        Assert.Equal(UnlockResult.WrongSecret, await ledger.Backups.RestoreAsync(StickPath, OtherPassword));
        Assert.Equal(UnlockResult.WrongSecret, await ledger.Backups.RestoreAsync(StickPath, string.Empty));
        Assert.Equal(UnlockResult.Success, await ledger.Backups.RestoreAsync(StickPath, newKey.ToLowerInvariant().Replace('-', ' ')));

        ledger.Vault.Lock();
        Assert.Equal(UnlockResult.WrongSecret, await ledger.Vault.UnlockAsync(OtherPassword));
        Assert.Equal(UnlockResult.Success, await ledger.Vault.CheckRecoveryKeyAsync(newKey));
        Assert.Equal(UnlockResult.Success, await ledger.Vault.UnlockAsync(Password));
    }

    [Theory]
    [InlineData("not a zip")]
    [InlineData("half of it")]
    [InlineData("one byte of the ledger")]
    [InlineData("no ledger")]
    [InlineData("no keys")]
    [InlineData("other keys")]
    [InlineData("no manifest")]
    [InlineData("missing")]
    public async Task A_damaged_backup_is_refused_and_changes_nothing(string damage)
    {
        using var ledger = await CreateAsync(today: Day(6));
        await ledger.AddExampleAsync();
        await ledger.Backups.CopyToAsync(StickPath);
        await ledger.AddAsync(ledger.Expense(6, "Makan", "Bakso", Cash, 20_000));
        await DamageAsync(damage);

        Assert.Equal(UnlockResult.Unreadable, await ledger.Backups.RestoreAsync(StickPath, Password));
        Assert.Equal(7, (await ledger.PageAsync()).Rows.Count);
        Assert.Empty(await ledger.Backups.ListAsync());
        Assert.Equal(damage is "one byte of the ledger" or "no ledger" or "no keys" or "other keys", await ledger.Backups.FindAsync(StickPath) is not null);

        ledger.Vault.Lock();
        Assert.Equal(["keys.json", "ledger-1.db"], Directory.GetFiles(ledger.Folder.Path).Select(Path.GetFileName).Order());
    }

    [Fact]
    public async Task A_backup_from_a_newer_version_is_refused()
    {
        using var ledger = await CreateAsync(today: Day(6));
        await ledger.Vault.QueryAsync(connection => connection.Execute("PRAGMA user_version = 99"));
        await ledger.Backups.CopyToAsync(StickPath);
        await ledger.Vault.QueryAsync(connection => connection.Execute("PRAGMA user_version = 1"));

        Assert.Equal(UnlockResult.NewerVersion, await ledger.Backups.RestoreAsync(StickPath, Password));
        Edit("manifest.json", text => text.Replace("\"version\": 1", "\"version\": 2", StringComparison.Ordinal));
        Assert.Equal(UnlockResult.NewerVersion, await ledger.Backups.RestoreAsync(StickPath, "whatever"));
        Assert.Equal(VaultState.Unlocked, ledger.Vault.State);
    }

    [Theory]
    [InlineData("ledger-1.db", VaultState.Unreadable)]
    [InlineData("keys.json", VaultState.Unreadable)]
    [InlineData(null, VaultState.Locked)]
    public async Task A_backup_can_replace_a_ledger_that_cannot_be_opened(string? missing, VaultState state)
    {
        using var ledger = await CreateAsync(today: Day(6));
        await ledger.AddExampleAsync();
        ledger.Vault.Lock();
        var backup = Assert.Single(await ledger.Backups.ListAsync());
        if (missing is not null)
        {
            File.Delete(ledger.Folder.PathOf(missing));
        }
        else
        {
            await File.WriteAllBytesAsync(ledger.Folder.PathOf("ledger-1.db"), new byte[8192], TestContext.Current.CancellationToken);
        }

        using var vault = new Vault(ledger.Folder, ledger.Time);
        Assert.Equal(state, vault.State);
        Assert.Equal(UnlockResult.Success, await new Backups(vault, ledger.Folder, ledger.Time).RestoreAsync(backup.Path, Password));
        Assert.Equal([5_499_000, 255_000, 150_000], (await new Catalog(vault, ledger.Time).GetWalletsAsync()).Select(wallet => wallet.Balance));

        // Whatever was left of the old ledger can still be rescued by someone who knows how.
        var aside = Path.Combine(ledger.Folder.Path, "tidak terbaca 2027-01-06 08.00.00");
        Assert.Equal(((string[])["keys.json", "ledger-1.db"]).Where(name => name != missing), Directory.GetFiles(aside).Select(Path.GetFileName).Order());
        vault.Lock();
        Assert.Equal(UnlockResult.Success, await vault.UnlockAsync(Password));
    }

    [Fact]
    public async Task Locking_works_when_the_backup_cannot_be_written()
    {
        using var ledger = await CreateAsync(today: Day(6));

        // A file with the name of the folder makes writing impossible, like a full disk does.
        await File.WriteAllTextAsync(ledger.Folder.BackupsPath, string.Empty, TestContext.Current.CancellationToken);
        await LockAndUnlockAsync(ledger);
        await Assert.ThrowsAnyAsync<IOException>(() => ledger.Backups.CreateDailyAsync());

        File.Delete(ledger.Folder.BackupsPath);
        await ledger.Backups.CreateDailyAsync();
        Assert.Single(await ledger.Backups.ListAsync());
    }

    [Fact]
    public async Task A_ledger_that_gets_damaged_while_it_is_open_can_still_be_locked()
    {
        using var ledger = await CreateAsync(today: Day(6));
        await ledger.AddExampleAsync();
        await LockAndUnlockAsync(ledger);
        var path = ledger.Folder.PathOf("ledger-1.db");
        await using (var file = new FileStream(path, FileMode.Open, FileAccess.Write, FileShare.ReadWrite | FileShare.Delete))
        {
            await file.WriteAsync(new byte[file.Length], TestContext.Current.CancellationToken);
        }

        ledger.Vault.Lock();
        Assert.Equal(VaultState.Locked, ledger.Vault.State);
        Assert.Equal(UnlockResult.Unreadable, await ledger.Vault.UnlockAsync(Password));
        var backup = Assert.Single(await ledger.Backups.ListAsync());
        Assert.Equal(UnlockResult.Success, await ledger.Backups.RestoreAsync(backup.Path, Password));
        Assert.Equal([5_499_000, 255_000, 150_000], await ledger.BalancesAsync());
    }

    [Fact]
    public async Task A_copy_that_fails_does_not_count()
    {
        using var ledger = await CreateAsync(today: Day(6));
        await Assert.ThrowsAnyAsync<IOException>(() => ledger.Backups.CopyToAsync(_stick.Data.PathOf(Path.Combine("dicabut", "salinan.lcbackup"))));
        Assert.Null((await ledger.Backups.GetStatusAsync()).CopiedAt);

        await ledger.Backups.CopyToAsync(StickPath);
        Assert.Equal(ledger.Time.GetLocalNow(), (await ledger.Backups.GetStatusAsync()).CopiedAt);
        Assert.Equal(["salinan.lcbackup"], _stick.FileNames);
    }

    [Fact]
    public async Task The_owner_is_reminded_of_a_copy_every_week()
    {
        using var ledger = await CreateAsync(today: Day(1));
        await ExpectDueAsync(days: 0, false);
        await ExpectDueAsync(days: 6, false);
        await ExpectDueAsync(days: 1, true);

        await ledger.Backups.PostponeReminderAsync();
        await ExpectDueAsync(days: 0, false);
        await ExpectDueAsync(days: 1, true);

        await ledger.Backups.CopyToAsync(StickPath);
        await ExpectDueAsync(days: 6, false);
        await ExpectDueAsync(days: 1, true);
        await ledger.Settings.SaveAsync(new Preferences(HasWeeklyReminder: false));
        await ExpectDueAsync(days: 30, false);

        async Task ExpectDueAsync(int days, bool isDue)
        {
            ledger.Time.Advance(TimeSpan.FromDays(days));
            Assert.Equal(isDue, (await ledger.Backups.GetStatusAsync()).IsCopyDue);
        }
    }

    [Fact]
    public async Task Nothing_but_the_date_and_the_number_of_transactions_can_be_read_from_a_backup()
    {
        using var ledger = await CreateAsync(today: Day(6));
        await ledger.AddExampleAsync();
        await ledger.Backups.CopyToAsync(StickPath);

        using var zip = await ZipFile.OpenReadAsync(StickPath, TestContext.Current.CancellationToken);
        Assert.Equal(["ledger.db", "keys.json", "manifest.json"], zip.Entries.Select(entry => entry.FullName));
        foreach (var entry in zip.Entries)
        {
            using var reader = new StreamReader(await entry.OpenAsync(TestContext.Current.CancellationToken), Encoding.Latin1);
            var content = await reader.ReadToEndAsync(TestContext.Current.CancellationToken);
            Assert.All((string[])["Bank", "Gaji", "Sewa kamar", "5000000", Password, "SQLite format 3"], secret => Assert.DoesNotContain(secret, content, StringComparison.Ordinal));
        }
    }

    [Fact]
    public async Task Five_years_of_transactions_are_backed_up_within_a_second()
    {
        using var ledger = await CreateAsync();
        await ledger.Vault.ChangeAsync(c => c.Execute(
            """
            WITH RECURSIVE n(i) AS (SELECT 0 UNION ALL SELECT i + 1 FROM n WHERE i < 19999)
            INSERT INTO transactions (date, type, amount, wallet_id, category_id, note)
            SELECT date('2021-09-25', '+' || (i / 10) || ' days'), 'expense', 1000 + i % 90 * 500, 1 + i % 3, 1 + i % 10, 'Belanja ke-' || i
            FROM n
            """));

        var watch = Stopwatch.StartNew();
        ledger.Vault.Lock();
        Assert.True(watch.Elapsed < TimeSpan.FromSeconds(1), $"It took {watch.Elapsed}.");
        Assert.Equal(20_000, Assert.Single(await ledger.Backups.ListAsync()).Transactions);
    }

    private static async Task LockAndUnlockAsync(OpenLedger ledger)
    {
        ledger.Vault.Lock();
        Assert.Equal(UnlockResult.Success, await ledger.Vault.UnlockAsync(Password));
    }

    private async Task DamageAsync(string damage)
    {
        var content = await File.ReadAllBytesAsync(StickPath, TestContext.Current.CancellationToken);
        switch (damage)
        {
            case "not a zip":
                await File.WriteAllTextAsync(StickPath, "Halo", TestContext.Current.CancellationToken);
                break;
            case "half of it":
                await File.WriteAllBytesAsync(StickPath, content[..(content.Length / 2)], TestContext.Current.CancellationToken);
                break;
            case "one byte of the ledger":
                content[content.Length / 3] ^= 1;
                await File.WriteAllBytesAsync(StickPath, content, TestContext.Current.CancellationToken);
                break;
            case "no ledger":
                Remove("ledger.db");
                break;
            case "no keys":
                Remove("keys.json");
                break;
            case "other keys":
                Edit("keys.json", text => text.Replace("2027", "2026", StringComparison.Ordinal));
                break;
            case "no manifest":
                Remove("manifest.json");
                break;
            case "missing":
                File.Delete(StickPath);
                break;
        }
    }

    private void Remove(string name)
    {
        using var zip = ZipFile.Open(StickPath, ZipArchiveMode.Update);
        zip.GetEntry(name)!.Delete();
    }

    private void Edit(string name, Func<string, string> edit)
    {
        using var zip = ZipFile.Open(StickPath, ZipArchiveMode.Update);
        var entry = zip.GetEntry(name)!;
        string text;
        using (var reader = new StreamReader(entry.Open()))
        {
            text = reader.ReadToEnd();
        }

        entry.Delete();
        using var writer = new StreamWriter(zip.CreateEntry(name).Open());
        writer.Write(edit(text));
    }
}
