using LocalCashbook.Core.Contracts;
using LocalCashbook.Core.Storage;

namespace LocalCashbook.App;

/// <summary>Everything that the screens need from Core. The ledger and what is done with it belong to one folder.</summary>
public sealed record Services(
    IVault Vault,
    ILedger Ledger,
    ICatalog Catalog,
    IInsights Insights,
    IReports Reports,
    IBackups Backups,
    ISettings Settings,
    TimeProvider Time)
{
    public static Services Create(Vault vault, DataFolder folder, TimeProvider time) => new(
        vault,
        new Ledger(vault, time),
        new Catalog(vault, time),
        new Insights(vault, time),
        new Reports(vault, time),
        new Backups(vault, folder, time),
        new Settings(vault),
        time);
}
