using LocalCashbook.Core.Contracts;
using LocalCashbook.Core.Storage;
using static LocalCashbook.Core.Tests.OpenLedger;

namespace LocalCashbook.Core.Tests.Storage;

public class SettingsTests
{
    [Fact]
    public async Task Choices_are_remembered_after_locking()
    {
        using var ledger = await CreateAsync();
        Assert.Equal(new Preferences(AutoLockMinutes: 5, HasWeeklyReminder: true), await ledger.Settings.GetAsync());

        await ledger.Settings.SaveAsync(new Preferences(AutoLockMinutes: 1, HasWeeklyReminder: false));
        ledger.Vault.Lock();
        await Assert.ThrowsAsync<VaultLockedException>(() => ledger.Settings.GetAsync());
        await ledger.Vault.UnlockAsync(Password);
        Assert.Equal(new Preferences(AutoLockMinutes: 1, HasWeeklyReminder: false), await ledger.Settings.GetAsync());
    }

    [Theory]
    [InlineData("0")]
    [InlineData("99999")]
    [InlineData("never")]
    public async Task The_automatic_lock_cannot_be_switched_off(string stored)
    {
        using var ledger = await CreateAsync();
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => ledger.Settings.SaveAsync(new Preferences(AutoLockMinutes: 0)));

        await ledger.Vault.ChangeAsync(connection =>
        {
            SettingsTable.Write(connection, SettingsTable.AutoLockMinutes, stored);
            return true;
        });
        Assert.Equal(5, (await ledger.Settings.GetAsync()).AutoLockMinutes);
    }
}
