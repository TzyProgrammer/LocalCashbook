using LocalCashbook.Core.Contracts;
using LocalCashbook.Core.Storage;

namespace LocalCashbook.App;

/// <summary>Everything that the screens need.</summary>
/// <param name="DataPath">The folder with the files of the ledger.</param>
public sealed record Services(
    IVault Vault,
    ILedger Ledger,
    ICatalog Catalog,
    IInsights Insights,
    IReports Reports,
    IBackups Backups,
    ISettings Settings,
    TimeProvider Time,
    AutoLock AutoLock,
    Appearance Appearance,
    IFiles Files,
    string DataPath)
{
    public static Services Create(Vault vault, DataFolder folder, TimeProvider time, AutoLock autoLock, IFiles files)
    {
        ArgumentNullException.ThrowIfNull(folder);
        return new Services(
            vault,
            new Ledger(vault, time),
            new Catalog(vault, time),
            new Insights(vault, time),
            new Reports(vault, time),
            new Backups(vault, folder, time),
            new Settings(vault),
            time,
            autoLock,
            new Appearance(folder),
            files,
            folder.Path);
    }

    /// <summary>
    /// The same screens on made-up transactions. What is about the own ledger stays as it is, and that one is locked, so
    /// a mistake here could never change it.
    /// </summary>
    public Services For(DemoStore demo) => this with
    {
        Ledger = new Ledger(demo, Time),
        Catalog = new Catalog(demo, Time),
        Insights = new Insights(demo, Time),
        Reports = new Reports(demo, Time),
        Settings = new Settings(demo),
    };
}
