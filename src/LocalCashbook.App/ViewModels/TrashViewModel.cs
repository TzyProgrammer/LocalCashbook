using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LocalCashbook.Core.Contracts;
using LocalCashbook.Core.Rules;

namespace LocalCashbook.App.ViewModels;

/// <summary>One deleted transaction, with every column as text.</summary>
public sealed record TrashRow(Entry Entry, string Title, string Category, string GoneOn)
{
    public string Date { get; } = DateText.Compact(Entry.Date);

    public string Amount { get; } = AmountText.Format(Entry.Amount);

    public bool IsIncome => Entry.Type == EntryType.Income;

    public bool IsExpense => Entry.Type == EntryType.Expense;

    /// <summary>The whole line, for a screen reader.</summary>
    public string Description => $"{Title}, {Category}, {CommonStrings.Rupiah(Entry.Amount)}, {DateText.Full(Entry.Date)}";
}

/// <summary>Shows what has been deleted, and takes it back one by one.</summary>
public sealed partial class TrashViewModel(ILedger ledger, ICatalog catalog) : DialogViewModel
{
    /// <summary>Raised when the keyboard has to go to the selected line, or to the button when there is none left.</summary>
    public event EventHandler? FocusRequested;

    public ObservableCollection<TrashRow> Rows { get; } = [];

    [ObservableProperty]
    public partial TrashRow? Selected { get; set; }

    [ObservableProperty]
    public partial bool IsEmpty { get; private set; }

    [ObservableProperty]
    public partial string Message { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial bool IsProblem { get; private set; }

    /// <summary>Reads what is in the trash. Called when the list appears.</summary>
    public async Task LoadAsync()
    {
        try
        {
            var wallets = (await catalog.GetWalletsAsync()).ToDictionary(wallet => wallet.Id, wallet => wallet.Name);
            var categories = (await catalog.GetCategoriesAsync(includeArchived: true)).ToDictionary(category => category.Id, category => category.Name);
            foreach (var (entry, goneOn) in await ledger.GetTrashAsync())
            {
                Rows.Add(CreateRow(entry, goneOn, wallets, categories));
            }
        }
        catch (VaultLockedException)
        {
            // Locked while loading: this list is already gone.
            return;
        }

        SelectAt(0);
    }

    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task RestoreAsync() => RunOnceAsync(async () =>
    {
        if (Selected is not { } row)
        {
            return;
        }

        try
        {
            await ledger.RestoreAsync(row.Entry.Id);
            (Message, IsProblem) = (TrashStrings.Restored(row.Title, row.Entry.Amount), false);
            var place = Rows.IndexOf(row);
            Rows.RemoveAt(place);
            SelectAt(Math.Min(place, Rows.Count - 1));
        }
        catch (IOException)
        {
            (Message, IsProblem) = (CommonStrings.NotWritten, true);
        }
        catch (VaultLockedException)
        {
            // Locked in between: this list is already gone.
        }
    });

    private void SelectAt(int place)
    {
        IsEmpty = Rows.Count == 0;
        Selected = IsEmpty ? null : Rows[place];
        FocusRequested?.Invoke(this, EventArgs.Empty);
    }

    private static TrashRow CreateRow(Entry entry, DateOnly goneOn, Dictionary<long, string> wallets, Dictionary<long, string> categories)
    {
        var category = entry.CategoryId is { } id ? categories[id] : LedgerStrings.Transfer;
        var title = entry switch
        {
            { Note.Length: > 0 } => entry.Note,
            { ToWalletId: { } to } => LedgerStrings.Route(wallets[entry.WalletId], wallets[to]),
            _ => category,
        };
        return new TrashRow(entry, title, category, DateText.DateAndMonth(goneOn));
    }
}
