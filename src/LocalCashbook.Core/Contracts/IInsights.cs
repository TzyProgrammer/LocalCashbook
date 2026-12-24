namespace LocalCashbook.Core.Contracts;

/// <summary>Turns the transactions into figures and charts.</summary>
public interface IInsights
{
    /// <param name="period">Must have started already.</param>
    /// <exception cref="VaultLockedException">The ledger is locked.</exception>
    Task<Dashboard> GetDashboardAsync(Period period);
}
