using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LocalCashbook.Core.Contracts;
using LocalCashbook.Core.Rules;

namespace LocalCashbook.App.ViewModels;

/// <summary>
/// The ledger page: the transactions of one month, or the results of a search in all of them, below the yellow
/// line in which the next one is written.
/// </summary>
public sealed partial class LedgerViewModel : ObservableObject
{
    private readonly ILedger _ledger;
    private readonly ICatalog _catalog;
    private readonly IDialogs _dialogs;
    private readonly TimeProvider _time;

    private Dictionary<long, string> _walletNames = [];
    private Dictionary<long, string> _categoryNames = [];
    private int _refreshes;
    private long _balance;
    private bool _isLoaded;
    private bool _isEmpty;
    private string? _notice;

    // Where the keyboard goes when the page appears. Coming back from another page leaves it in the menu.
    private LedgerField? _waitingFocus = LedgerField.Category;

    public LedgerViewModel(ILedger ledger, ICatalog catalog, IDialogs dialogs, TimeProvider time)
    {
        _ledger = ledger;
        _catalog = catalog;
        _dialogs = dialogs;
        _time = time;
        Draft = new DraftViewModel(time);
        Month = Period.MonthOf(time.Today()).From;
        Draft.PropertyChanged += OnDraftChanged;
    }

    /// <summary>Raised when the keyboard has to move to another field.</summary>
    public event EventHandler<LedgerField>? FocusRequested;

    /// <summary>Raised when a line was saved, so it can be scrolled into view.</summary>
    public event EventHandler<LedgerRowViewModel>? RowSaved;

    public DraftViewModel Draft { get; }

    /// <summary>The first day of the month on the screen.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PeriodText), nameof(IsLatest))]
    public partial DateOnly Month { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PeriodText), nameof(IsSearching))]
    [NotifyCanExecuteChangedFor(nameof(PreviousMonthCommand), nameof(NextMonthCommand))]
    public partial string Search { get; set; } = string.Empty;

    [ObservableProperty]
    public partial IReadOnlyList<WalletOption> WalletFilters { get; private set; } = [WalletOption.All];

    [ObservableProperty]
    public partial WalletOption? WalletFilter { get; set; } = WalletOption.All;

    [ObservableProperty]
    public partial TypeOption? TypeFilter { get; set; } = TypeOption.Choices[0];

    [ObservableProperty]
    public partial IReadOnlyList<LedgerRowViewModel> Rows { get; private set; } = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelection))]
    [NotifyCanExecuteChangedFor(nameof(EditCommand), nameof(DeleteCommand))]
    public partial LedgerRowViewModel? SelectedRow { get; set; }

    [ObservableProperty]
    public partial string CountText { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial string ScopeText { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial string IncomeTotal { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial string ExpenseTotal { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial string BalanceTotal { get; private set; } = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(UndoCommand))]
    public partial bool CanUndo { get; private set; }

    [ObservableProperty]
    public partial bool IsProblem { get; private set; }

    public bool IsSearching => Search.Trim().Length > 0;

    /// <summary>Whether only the future comes next.</summary>
    public bool IsLatest => Month.AddMonths(1) > _time.Today();

    public string PeriodText => IsSearching ? LedgerStrings.AllMonths : DateText.Month(Month);

    public bool HasSelection => SelectedRow is not null;

    /// <summary>Whether there is an amount to save. Before that, the button would only get in the way.</summary>
    public bool CanSave => !HasSelection && !IsProblem
        && (Draft.IsTransfer ? Draft.TransferAmount > 0 : Draft.Income > 0 || Draft.Expense > 0);

    /// <summary>The balance as it would be after saving the yellow line.</summary>
    public string BalancePreview => HidesLines ? string.Empty : AmountText.Format(_balance + Draft.ChangeOf(WalletFilter?.Id));

    /// <summary>One sentence that says what just happened, or what can be done next.</summary>
    public string Message => _notice ?? this switch
    {
        { SelectedRow.Entry.FeeOf: not null } => LedgerStrings.FeeSelected,
        { SelectedRow: { } row } => LedgerStrings.Selected(row.Title, row.Entry.Amount, row.Entry.Date),
        { CanSave: true, Draft: { IsTransfer: true, Route: { } route } draft } =>
            LedgerStrings.TransferPreview(draft.TransferAmount ?? 0, route.Text, draft.Fee ?? 0),
        { CanSave: true, Draft: { Income: > 0, Wallet: { } wallet } draft } => LedgerStrings.IncomePreview(draft.Income ?? 0, wallet.Name),
        { CanSave: true, Draft: { Expense: > 0, Wallet: { } wallet } draft } => LedgerStrings.ExpensePreview(draft.Expense ?? 0, wallet.Name),
        { Draft.IsTransfer: true } => LedgerStrings.TransferHint,
        { Rows.Count: 0, IsFiltered: true } => LedgerStrings.NothingFound,
        { _isEmpty: true, Rows.Count: 0 } => LedgerStrings.EmptyLedger,
        _ => LedgerStrings.Ready,
    };

    private bool IsFiltered => HidesLines || WalletFilter?.Id is not null;

    /// <summary>Whether the filter hides lines that do count in the balance.</summary>
    private bool HidesLines => IsSearching || TypeFilter?.Type is not null;

    /// <summary>Reads everything again. Called every time the page appears.</summary>
    public async Task LoadAsync()
    {
        try
        {
            var wallets = await _catalog.GetWalletsAsync();
            var categories = await _catalog.GetCategoriesAsync(includeArchived: true);
            var lastWallet = await _ledger.GetLastWalletAsync();

            _isEmpty = lastWallet is null;
            _walletNames = wallets.ToDictionary(wallet => wallet.Id, wallet => wallet.Name);
            _categoryNames = categories.ToDictionary(category => category.Id, category => category.Name);
            Draft.SetChoices(wallets, categories, lastWallet);
            Draft.ShowMonth(Month);
            StartTransferCommand.NotifyCanExecuteChanged();

            SetWalletFilters(wallets);

            _isLoaded = true;
            await RefreshAsync();
        }
        catch (VaultLockedException)
        {
            // Locked while loading: this page is already gone.
            return;
        }

        if (_waitingFocus is { } field)
        {
            _waitingFocus = null;
            RequestFocus(field);
        }
    }

    /// <summary>Stops talking about the last change, and offering to undo it, because something else may have changed since.</summary>
    public void ForgetLastChange() => ClearNotice();

    /// <summary>Goes to the field after this one, or saves after the last one. This is what Enter does.</summary>
    public async Task ContinueFromAsync(LedgerField field)
    {
        switch (field)
        {
            case LedgerField.Date:
                MoveOn(Draft.TidyDate(), Draft.IsTransfer ? LedgerField.TransferAmount : LedgerField.Category);
                break;
            case LedgerField.Category when Draft is { CategoryInput.Length: 0, IsChoosing: false }:
                Draft.MoveSuggestion(0);
                break;
            case LedgerField.Category:
                MoveOn(Draft.CompleteCategory(), LedgerField.Note);
                break;
            case LedgerField.Note:
                RequestFocus(Draft.AmountField);
                break;
            case LedgerField.TransferAmount:
                RequestFocus(LedgerField.Fee);
                break;
            default:
                // Holding Enter a little too long must not save the same line twice.
                if (!SaveCommand.IsRunning)
                {
                    await SaveCommand.ExecuteAsync(null);
                }

                break;
        }
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        if (Draft.FindProblem() is { } problem)
        {
            Show(problem);
            return;
        }

        Outcome<Entry> outcome;
        try
        {
            outcome = await (Draft switch
            {
                { IsTransfer: true, Original: { } old } => _ledger.UpdateTransferAsync(old.Id, Draft.ToTransfer()),
                { IsTransfer: true } => _ledger.AddTransferAsync(Draft.ToTransfer()),
                { Original: { } old } => _ledger.UpdateAsync(old.Id, Draft.ToEntry()),
                _ => _ledger.AddAsync(Draft.ToEntry()),
            });
        }
        catch (IOException)
        {
            Notify(CommonStrings.NotWritten, isProblem: true);
            return;
        }
        catch (VaultLockedException)
        {
            return;
        }

        if (outcome is not { Value: { } entry })
        {
            Show(Explain(outcome.Reason));
            return;
        }

        // The keyboard moves on before the list is read again, so fast typing never ends up in the wrong field.
        _isEmpty = false;
        Draft.StartNext();
        RequestFocus(LedgerField.Category);
        await ShowAsync(entry);
        Notify(LedgerStrings.Saved(CreateRow(entry).Title, entry.Type, entry.Amount, entry.Fee), canUndo: true);
    }

    /// <summary>Uses a day from the calendar. After changing the date of an old transaction, only Enter is left to press.</summary>
    [RelayCommand]
    private void PickDate(DateOnly date)
    {
        Draft.PickDate(date);
        RequestFocus(Draft switch
        {
            { IsTransfer: true } => LedgerField.TransferAmount,
            { IsEditing: true } => Draft.AmountField,
            _ => LedgerField.Category,
        });
    }

    [RelayCommand(CanExecute = nameof(CanUndo))]
    private async Task UndoAsync()
    {
        if (await TryChangeAsync(_ledger.UndoAsync))
        {
            Notify(LedgerStrings.Undone);
            RequestFocus(LedgerField.Category);
        }
    }

    [RelayCommand(CanExecute = nameof(HasSelection))]
    private async Task EditAsync()
    {
        if (SelectedRow is not { Entry: var entry })
        {
            return;
        }

        // An admin fee is changed together with its transfer, which may be hidden by a filter.
        if (entry.FeeOf is { } transfer)
        {
            try
            {
                entry = await _ledger.GetEntryAsync(transfer);
            }
            catch (VaultLockedException)
            {
                return;
            }
        }

        Draft.StartEditing(entry);
        MarkEditedRow();
        Notify(LedgerStrings.EditHint);
        RequestFocus(Draft.IsTransfer ? LedgerField.TransferAmount : Draft.AmountField);
    }

    [RelayCommand(CanExecute = nameof(HasSelection))]
    private async Task DeleteAsync()
    {
        if (SelectedRow is not { } row)
        {
            return;
        }

        if (Draft.Original?.Id == (row.Entry.FeeOf ?? row.Entry.Id))
        {
            Draft.StartNext();
        }

        if (await TryChangeAsync(() => _ledger.DeleteAsync(row.Entry.Id)))
        {
            var hasFee = row.Entry is { Fee: > 0 } or { FeeOf: not null };
            var title = row.Entry.FeeOf is null ? row.Title : LedgerStrings.Transfer;
            Notify(hasFee ? LedgerStrings.DeletedWithFee(title) : LedgerStrings.Deleted(title), canUndo: true);
            RequestFocus(LedgerField.Category);
        }
    }

    /// <summary>Leaves everything that is not a new income or expense: a selection, a change, or a transfer.</summary>
    [RelayCommand]
    private void StartEntry()
    {
        if (Draft.IsEditing || Draft.IsTransfer)
        {
            Draft.StartNext();
            MarkEditedRow();
        }

        SelectedRow = null;
        ClearNotice();
        RequestFocus(LedgerField.Category);
    }

    [RelayCommand(CanExecute = nameof(CanStartTransfer))]
    private void StartTransfer()
    {
        if (Draft is { IsTransfer: true, IsEditing: false })
        {
            StartEntry();
            return;
        }

        Draft.StartNext();
        Draft.StartTransfer();
        MarkEditedRow();
        SelectedRow = null;
        ClearNotice();
        RequestFocus(LedgerField.TransferAmount);
    }

    private bool CanStartTransfer() => Draft.Routes.Count > 0;

    // Without this, the button would turn grey behind the question.
    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task ReconcileAsync()
    {
        if (await ReconcileViewModel.AskAsync(_catalog, _dialogs))
        {
            await LoadAsync();
            Notify(ReconcileStrings.Done);
        }
    }

    [RelayCommand]
    private void StartSearch() => RequestFocus(LedgerField.Search);

    [RelayCommand]
    private void ClearSearch()
    {
        Search = string.Empty;
        StartEntry();
    }

    [RelayCommand(CanExecute = nameof(CanChangeMonth))]
    private void PreviousMonth() => Month = Month.AddMonths(-1);

    // Stays enabled at the end, because a button that gets disabled loses the keyboard.
    [RelayCommand(CanExecute = nameof(CanChangeMonth))]
    private void NextMonth()
    {
        if (!IsLatest)
        {
            Month = Month.AddMonths(1);
        }
    }

    private bool CanChangeMonth() => !IsSearching;

    partial void OnMonthChanged(DateOnly value)
    {
        Draft?.ShowMonth(value);
        ShowOther();
    }

    partial void OnSearchChanged(string value) => ShowOther();

    partial void OnWalletFilterChanged(WalletOption? value) => ShowOther();

    partial void OnTypeFilterChanged(TypeOption? value) => ShowOther();

    partial void OnSelectedRowChanged(LedgerRowViewModel? value)
    {
        if (value is not null)
        {
            ClearNotice();
        }

        RefreshStatus();
    }

    private void OnDraftChanged(object? sender, PropertyChangedEventArgs e)
    {
        // The list with suggestions opening or closing is not typing.
        if (e.PropertyName is not (nameof(DraftViewModel.IsChoosing) or nameof(DraftViewModel.Suggestions) or nameof(DraftViewModel.SuggestionIndex)))
        {
            SelectedRow = null;
            ClearNotice();
        }
    }

    private void MoveOn(DraftProblem? problem, LedgerField next)
    {
        if (problem is null)
        {
            RequestFocus(next);
        }
        else
        {
            Show(problem);
        }
    }

    /// <summary>Shows another set of lines. What was selected or said belonged to the old one.</summary>
    private async void ShowOther()
    {
        SelectedRow = null;
        ClearNotice();
        if (_isLoaded)
        {
            await RefreshAsync();
        }
    }

    private async Task RefreshAsync()
    {
        var refresh = ++_refreshes;
        LedgerPage page;
        try
        {
            var period = IsSearching ? Period.Everything : Period.MonthOf(Month);
            page = await _ledger.GetAsync(new LedgerFilter(period, WalletFilter?.Id, TypeFilter?.Type, Search));
        }
        catch (VaultLockedException)
        {
            return;
        }

        // While typing in the search box, only the last answer counts.
        if (refresh == _refreshes)
        {
            Show(page);
        }
    }

    private void Show(LedgerPage page)
    {
        var rows = new List<LedgerRowViewModel>(page.Rows.Count);
        DateOnly? above = null;
        foreach (var (entry, balance) in page.Rows)
        {
            var date = entry.Date == above ? string.Empty : IsSearching ? DateText.Compact(entry.Date) : DateText.Day(entry.Date);
            rows.Add(CreateRow(entry, date, balance));
            above = entry.Date;
        }

        _balance = page.Balance;
        Rows = rows;
        MarkEditedRow();

        var today = _time.Today();
        var lastDay = Period.MonthOf(Month).To;
        CountText = LedgerStrings.Count(rows.Count);
        ScopeText = IsFiltered ? LedgerStrings.Filtered : LedgerStrings.UntilDay(lastDay < today ? lastDay : today);
        IncomeTotal = AmountText.Format(page.Income);
        ExpenseTotal = AmountText.Format(page.Expense);
        BalanceTotal = HidesLines ? string.Empty : AmountText.Format(page.Balance);
        RefreshStatus();
    }

    private LedgerRowViewModel CreateRow(Entry entry, string date = "", long balance = 0) => new(
        entry,
        date,
        entry.CategoryId is { } category ? _categoryNames[category] : LedgerStrings.Transfer,
        entry.ToWalletId is { } to ? LedgerStrings.Route(_walletNames[entry.WalletId], _walletNames[to]) : _walletNames[entry.WalletId],
        balance);

    /// <summary>Makes sure that a saved line is on the screen, whatever month and filters were chosen before.</summary>
    private async Task ShowAsync(Entry entry)
    {
        await RefreshAsync();
        if (Rows.All(row => row.Entry.Id != entry.Id))
        {
            Search = string.Empty;
            WalletFilter = WalletFilters[0];
            TypeFilter = TypeOption.Choices[0];
            Month = Period.MonthOf(entry.Date).From;
            await RefreshAsync();
        }

        if (Rows.FirstOrDefault(row => row.Entry.Id == entry.Id) is { } saved)
        {
            RowSaved?.Invoke(this, saved);
        }
    }

    private void SetWalletFilters(IReadOnlyList<Wallet> wallets)
    {
        var chosen = WalletFilter?.Id;
        IReadOnlyList<WalletOption> options = [WalletOption.All, .. wallets.Select(wallet => new WalletOption(wallet.Name, wallet.Id))];
        if (!options.SequenceEqual(WalletFilters))
        {
            WalletFilters = options;
            WalletFilter = options.FirstOrDefault(option => option.Id == chosen) ?? options[0];
        }
    }

    private void MarkEditedRow()
    {
        foreach (var row in Rows)
        {
            row.IsEdited = Draft.Original is { } original && original.Id == (row.Entry.FeeOf ?? row.Entry.Id);
        }
    }

    /// <summary>Runs a change that is not in the yellow line, and shows the result.</summary>
    private async Task<bool> TryChangeAsync(Func<Task> change)
    {
        try
        {
            await change();
        }
        catch (IOException)
        {
            Notify(CommonStrings.NotWritten, isProblem: true);
            return false;
        }
        catch (VaultLockedException)
        {
            return false;
        }

        SelectedRow = null;
        await RefreshAsync();
        return true;
    }

    /// <summary>The yellow line has already checked everything, so these only appear when something changed in between.</summary>
    private static DraftProblem Explain(Rejection? reason) => reason switch
    {
        Rejection.CategoryArchived => new(LedgerStrings.CategoryArchived, LedgerField.Category),
        Rejection.CategoryMissing or Rejection.CategoryWrongType => new(LedgerStrings.CategoryMissing, LedgerField.Category),
        Rejection.DateInFuture => new(LedgerStrings.DateUnreadable, LedgerField.Date),
        _ => new(LedgerStrings.AmountMissing, LedgerField.Expense),
    };

    private void Show(DraftProblem problem)
    {
        Notify(problem.Text, isProblem: true);
        RequestFocus(problem.Field);
    }

    private void Notify(string text, bool isProblem = false, bool canUndo = false)
    {
        SelectedRow = null;
        _notice = text;
        IsProblem = isProblem;
        CanUndo = canUndo;
        RefreshStatus();
    }

    private void ClearNotice()
    {
        _notice = null;
        IsProblem = false;
        CanUndo = false;
        RefreshStatus();
    }

    private void RefreshStatus()
    {
        OnPropertyChanged(nameof(Message));
        OnPropertyChanged(nameof(CanSave));
        OnPropertyChanged(nameof(BalancePreview));
    }

    private void RequestFocus(LedgerField field)
    {
        if (FocusRequested is null)
        {
            // The page is not on the screen yet. It gets the keyboard as soon as it has loaded.
            _waitingFocus = field;
        }
        else
        {
            FocusRequested(this, field);
        }
    }
}
