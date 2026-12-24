using LocalCashbook.Core.Contracts;
using LocalCashbook.Core.Rules;
using LocalCashbook.Core.Storage;

namespace LocalCashbook.Core.Tests;

/// <summary>An unlocked ledger with three wallets, and short ways to write in it. Dates are days in January 2027.</summary>
internal sealed class OpenLedger : IDisposable
{
    public const string Password = "kopi susu tiga gelas";
    public const long Bank = 1;
    public const long Ewallet = 2;
    public const long Cash = 3;

    public static readonly Period January = Period.MonthOf(new DateOnly(2027, 1, 1));

    private readonly TemporaryFolder _folder = new();
    private IReadOnlyList<Category> _categories = [];

    private OpenLedger(DateOnly today)
    {
        Vault = new Vault(_folder.Data, Time);
        Ledger = new Ledger(Vault, Time);
        Catalog = new Catalog(Vault, Time);
        Insights = new Insights(Vault, Time);
        Reports = new Reports(Vault, Time);
        Backups = new Backups(Vault, _folder.Data, Time);
        Settings = new Settings(Vault);
        Time.Advance(TimeSpan.FromDays(today.DayNumber - Time.Today().DayNumber));
    }

    public ManualTime Time { get; } = new();

    public Vault Vault { get; }

    public Ledger Ledger { get; }

    public Catalog Catalog { get; }

    public Insights Insights { get; }

    public Reports Reports { get; }

    public Backups Backups { get; }

    public Settings Settings { get; }

    public DataFolder Folder => _folder.Data;

    /// <param name="today">The date on the clock. When empty, it is the last day of January, so every day of the examples has passed.</param>
    public static async Task<OpenLedger> CreateAsync(DateOnly? today = null)
    {
        var ledger = new OpenLedger(today ?? Day(31));
        await ledger.Vault.CreateAsync(
            Password,
            RecoveryKey.Generate(),
            [new("Bank", WalletKind.Bank, 2_000_000), new("E-wallet", WalletKind.Ewallet, 0), new("Tunai", WalletKind.Cash, 200_000)]);
        ledger._categories = await ledger.Catalog.GetCategoriesAsync(includeArchived: true);
        return ledger;
    }

    public static DateOnly Day(int day) => new(2027, 1, day);

    public long Category(string name, EntryType type = EntryType.Expense) => _categories.Single(c => c.Name == name && c.Type == type).Id;

    public NewEntry Expense(int day, string category, string note, long wallet, long amount) =>
        new(Day(day), EntryType.Expense, amount, wallet, Category(category), note);

    public NewEntry Income(int day, string category, string note, long wallet, long amount) =>
        new(Day(day), EntryType.Income, amount, wallet, Category(category, EntryType.Income), note);

    public async Task<Entry> AddAsync(NewEntry entry) => Saved(await Ledger.AddAsync(entry));

    public async Task<Entry> TransferAsync(int day, long amount, long from, long to, long fee = 0, string note = "Pindah dana") =>
        Saved(await Ledger.AddTransferAsync(new NewTransfer(Day(day), amount, from, to, fee, note)));

    /// <summary>Records the worked example from the requirements document.</summary>
    public async Task AddExampleAsync()
    {
        await AddAsync(Income(1, "Gaji", "Gaji Januari", Bank, 5_000_000));
        await TransferAsync(2, 300_000, Bank, Ewallet, fee: 1_000, note: "Isi e-wallet");
        await AddAsync(Expense(3, "Makan", "Nasi padang", Ewallet, 45_000));
        await AddAsync(Expense(5, "Tempat tinggal", "Sewa kamar", Bank, 1_200_000));
        await AddAsync(Expense(6, "Transportasi", "Bensin", Cash, 50_000));
    }

    public Task<LedgerPage> PageAsync(long? wallet = null, EntryType? type = null, string? search = null) =>
        Ledger.GetAsync(new LedgerFilter(January, wallet, type, search));

    public async Task<IEnumerable<long>> BalancesAsync() => (await Catalog.GetWalletsAsync()).Select(wallet => wallet.Balance);

    public void Dispose()
    {
        Vault.Dispose();
        _folder.Dispose();
    }

    public static Entry Saved(Outcome<Entry> outcome)
    {
        Assert.Null(outcome.Reason);
        return Assert.IsType<Entry>(outcome.Value);
    }
}
