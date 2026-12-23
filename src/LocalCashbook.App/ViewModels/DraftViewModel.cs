using CommunityToolkit.Mvvm.ComponentModel;
using LocalCashbook.Core.Contracts;
using LocalCashbook.Core.Rules;

namespace LocalCashbook.App.ViewModels;

/// <summary>The yellow line: the transaction that is being written, or an old one that is being changed.</summary>
public sealed partial class DraftViewModel(TimeProvider time) : ObservableObject
{
    private const int MaximumSuggestions = 6;

    private IReadOnlyList<Category> _categories = [];
    private DateOnly _shownMonth = time.Today();
    private (DateOnly Date, Wallet? Wallet) _beforeEditing;

    [ObservableProperty]
    public partial IReadOnlyList<Wallet> Wallets { get; private set; } = [];

    [ObservableProperty]
    public partial IReadOnlyList<TransferRoute> Routes { get; private set; } = [];

    /// <summary>The transaction that is being changed, or <see langword="null"/> for a new one.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEditing))]
    public partial Entry? Original { get; private set; }

    [ObservableProperty]
    public partial bool IsTransfer { get; private set; }

    [ObservableProperty]
    public partial string DateInput { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string CategoryInput { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Note { get; set; } = string.Empty;

    [ObservableProperty]
    public partial Wallet? Wallet { get; set; }

    [ObservableProperty]
    public partial string IncomeInput { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string ExpenseInput { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string TransferInput { get; set; } = string.Empty;

    [ObservableProperty]
    public partial TransferRoute? Route { get; set; }

    [ObservableProperty]
    public partial string FeeInput { get; set; } = string.Empty;

    [ObservableProperty]
    public partial IReadOnlyList<string> Suggestions { get; private set; } = [];

    [ObservableProperty]
    public partial int SuggestionIndex { get; private set; } = -1;

    /// <summary>Whether the list with suggested categories is open.</summary>
    [ObservableProperty]
    public partial bool IsChoosing { get; set; }

    public bool IsEditing => Original is not null;

    /// <summary>Whole rupiah, zero when empty, or <see langword="null"/> when the text cannot be read. The same goes for the other amounts.</summary>
    public long? Income => AmountText.Parse(IncomeInput);

    public long? Expense => AmountText.Parse(ExpenseInput);

    public long? TransferAmount => AmountText.Parse(TransferInput);

    public long? Fee => AmountText.Parse(FeeInput);

    /// <summary>Where the amount belongs. A category name that exists on both sides is usually an expense.</summary>
    public LedgerField AmountField =>
        IncomeInput.Length > 0 || (FindCategory(EntryType.Expense) is null && FindCategory(EntryType.Income) is not null)
            ? LedgerField.Income
            : LedgerField.Expense;

    private DateOnly? Date => DateText.Parse(DateInput, _shownMonth, time.Today());

    public void SetChoices(IReadOnlyList<Wallet> wallets, IReadOnlyList<Category> categories, long? lastWallet)
    {
        _categories = categories;
        var (wallet, route) = (Wallet?.Id ?? lastWallet, Route);
        Wallets = wallets;
        Routes = [.. wallets.SelectMany(from => wallets.Where(to => to != from).Select(to => new TransferRoute(from, to)))];
        Wallet = wallets.FirstOrDefault(w => w.Id == wallet) ?? (wallets is [var first, ..] ? first : null);
        Route = Routes.FirstOrDefault(r => r.From.Id == route?.From.Id && r.To.Id == route.To.Id) ?? (Routes is [var any, ..] ? any : null);
    }

    /// <summary>Keeps the date in the month on the screen: today, or the last day of an earlier month.</summary>
    public void ShowMonth(DateOnly month)
    {
        var (date, today) = (Date, time.Today());
        var period = Period.MonthOf(month);
        _shownMonth = month;
        if (date is { } written && (IsEditing || period.Contains(written)))
        {
            Write(written);
        }
        else
        {
            Write(period.Contains(today) ? today : period.To);
        }
    }

    /// <summary>Empties the line for the next transaction. The date and the wallet stay, because the next one often shares them.</summary>
    public void StartNext()
    {
        if (IsEditing)
        {
            Write(_beforeEditing.Date);
            Wallet = _beforeEditing.Wallet;
            Original = null;
        }

        IsTransfer = false;
        Clear();
    }

    public void StartTransfer()
    {
        IsTransfer = true;
        Clear();
    }

    public void StartEditing(Entry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        if (!IsEditing)
        {
            _beforeEditing = (Date ?? time.Today(), Wallet);
        }

        Clear();
        Original = entry;
        IsTransfer = entry.Type == EntryType.Transfer;
        Write(entry.Date);
        Note = entry.Note;
        if (IsTransfer)
        {
            Route = Routes.First(route => route.From.Id == entry.WalletId && route.To.Id == entry.ToWalletId);
            TransferInput = AmountText.Format(entry.Amount);
            FeeInput = entry.Fee == 0 ? string.Empty : AmountText.Format(entry.Fee);
            return;
        }

        Wallet = Wallets.First(wallet => wallet.Id == entry.WalletId);
        CategoryInput = _categories.First(category => category.Id == entry.CategoryId).Name;
        IsChoosing = false;
        if (entry.Type == EntryType.Income)
        {
            IncomeInput = AmountText.Format(entry.Amount);
        }
        else
        {
            ExpenseInput = AmountText.Format(entry.Amount);
        }
    }

    /// <summary>Shows how the date was read, so 17 becomes Rab 17.</summary>
    public DraftProblem? TidyDate()
    {
        if (Date is not { } date)
        {
            return new DraftProblem(LedgerStrings.DateUnreadable, LedgerField.Date);
        }

        if (date > time.Today())
        {
            return new DraftProblem(LedgerStrings.DateInFuture(date), LedgerField.Date);
        }

        Write(date);
        return null;
    }

    /// <summary>Moves through the suggestions, and opens the list first when it is closed.</summary>
    public void MoveSuggestion(int step)
    {
        if (!IsChoosing)
        {
            Offer(Suggest(CategoryInput));
            IsChoosing = Suggestions.Count > 0;
        }
        else
        {
            SuggestionIndex = (SuggestionIndex + step + Suggestions.Count) % Suggestions.Count;
        }
    }

    public void Choose(string category)
    {
        CategoryInput = category;
        IsChoosing = false;
    }

    /// <summary>Turns "mak" into Makan. A complete name stays as it is, unless another suggestion was picked.</summary>
    public DraftProblem? CompleteCategory()
    {
        var known = FindCategory(EntryType.Expense) ?? FindCategory(EntryType.Income);
        var typed = CategoryInput.Trim();
        if (IsChoosing && (known is null || SuggestionIndex > 0))
        {
            Choose(Suggestions[SuggestionIndex]);
        }
        else if (known is not null)
        {
            Choose(known.Name);
        }
        else if (typed.Length == 0)
        {
            return new DraftProblem(LedgerStrings.CategoryMissing, LedgerField.Category);
        }
        else if (Suggest(typed) is [var first, ..])
        {
            Choose(first);
        }
        else
        {
            return new DraftProblem(LedgerStrings.CategoryUnknown(typed), LedgerField.Category);
        }

        return null;
    }

    public DraftProblem? FindProblem() => TidyDate() ?? (IsTransfer ? FindProblemInTransfer() : FindProblemInEntry());

    /// <summary>Only for a line in which <see cref="FindProblem"/> found nothing.</summary>
    public NewEntry ToEntry()
    {
        var type = Income > 0 ? EntryType.Income : EntryType.Expense;
        var amount = type == EntryType.Income ? Income : Expense;
        return new NewEntry(Date!.Value, type, amount!.Value, Wallet!.Id, FindCategory(type)!.Id, Note.Trim());
    }

    /// <inheritdoc cref="ToEntry"/>
    public NewTransfer ToTransfer()
    {
        var note = IsEditing && Route!.From.Id == Original!.WalletId && Route.To.Id == Original.ToWalletId
            ? Original.Note
            : LedgerStrings.DefaultTransferNote(Route!.From, Route.To);
        return new NewTransfer(Date!.Value, TransferAmount!.Value, Route.From.Id, Route.To.Id, Fee!.Value, note);
    }

    /// <summary>What saving this line would change, in one wallet or in all of them together.</summary>
    public long ChangeOf(long? wallet)
    {
        var change = IsTransfer
            ? ChangeOfTransfer(wallet, TransferAmount ?? 0, Fee ?? 0, Route?.From.Id, Route?.To.Id)
            : ChangeOfEntry(wallet, (Income ?? 0) - (Expense ?? 0), Wallet?.Id);

        return change - (Original switch
        {
            null => 0,
            { Type: EntryType.Transfer } t => ChangeOfTransfer(wallet, t.Amount, t.Fee, t.WalletId, t.ToWalletId),
            var e => ChangeOfEntry(wallet, e.Type == EntryType.Income ? e.Amount : -e.Amount, e.WalletId),
        });
    }

    private static long ChangeOfEntry(long? wallet, long amount, long? entryWallet) => wallet is null || wallet == entryWallet ? amount : 0;

    private static long ChangeOfTransfer(long? wallet, long amount, long fee, long? from, long? to) =>
        wallet is null ? -fee : wallet == from ? -amount - fee : wallet == to ? amount : 0;

    // An amount is either income or an expense, so writing one side empties the other.
    partial void OnIncomeInputChanged(string value)
    {
        if (value.Length > 0)
        {
            ExpenseInput = string.Empty;
        }
    }

    partial void OnExpenseInputChanged(string value)
    {
        if (value.Length > 0)
        {
            IncomeInput = string.Empty;
        }
    }

    partial void OnCategoryInputChanged(string value)
    {
        Offer(Suggest(value));
        IsChoosing = value.Length > 0 && Suggestions.Count > 0;
    }

    private void Offer(IReadOnlyList<string> suggestions)
    {
        // The list on the screen forgets its selection with every new set, so this has to be a visible change.
        SuggestionIndex = -1;
        Suggestions = suggestions;
        SuggestionIndex = suggestions.Count > 0 ? 0 : -1;
    }

    private void Write(DateOnly date) =>
        DateInput = Period.MonthOf(_shownMonth).Contains(date) ? DateText.Day(date) : DateText.Compact(date);

    private void Clear() =>
        CategoryInput = Note = IncomeInput = ExpenseInput = TransferInput = FeeInput = string.Empty;

    private DraftProblem? FindProblemInTransfer()
    {
        if (TransferAmount is null)
        {
            return new DraftProblem(LedgerStrings.AmountUnreadable, LedgerField.TransferAmount);
        }

        if (TransferAmount == 0)
        {
            return new DraftProblem(LedgerStrings.TransferAmountMissing, LedgerField.TransferAmount);
        }

        return Fee is null ? new DraftProblem(LedgerStrings.FeeUnreadable, LedgerField.Fee) : null;
    }

    private DraftProblem? FindProblemInEntry()
    {
        if (Income is null || Expense is null)
        {
            return new DraftProblem(LedgerStrings.AmountUnreadable, Income is null ? LedgerField.Income : LedgerField.Expense);
        }

        if (Income == 0 && Expense == 0)
        {
            return new DraftProblem(LedgerStrings.AmountMissing, AmountField);
        }

        if (CompleteCategory() is { } problem)
        {
            return problem;
        }

        var type = Income > 0 ? EntryType.Income : EntryType.Expense;
        return FindCategory(type) is not null
            ? null
            : type == EntryType.Income
                ? new DraftProblem(LedgerStrings.CategoryIsForExpenses(CategoryInput), LedgerField.Expense)
                : new DraftProblem(LedgerStrings.CategoryIsForIncome(CategoryInput), LedgerField.Income);
    }

    private Category? FindCategory(EntryType type) => _categories.FirstOrDefault(category =>
        category.Type == type
        && (!category.Archived || category.Id == Original?.CategoryId)
        && category.Name.Equals(CategoryInput.Trim(), StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// Names that start with the text come first, then the ones that are used most. The categories that the
    /// application fills in by itself only show up when somebody asks for them.
    /// </summary>
    private IReadOnlyList<string> Suggest(string text)
    {
        var typed = text.Trim();
        return
        [
            .. _categories
                .Where(category => !category.Archived && category.Name.Contains(typed, StringComparison.OrdinalIgnoreCase))
                .GroupBy(category => category.Name)
                .Where(sameName => typed.Length > 0 || !sameName.All(category => category.IsSystem))
                .OrderByDescending(sameName => sameName.Key.StartsWith(typed, StringComparison.OrdinalIgnoreCase))
                .ThenBy(sameName => sameName.All(category => category.IsSystem))
                .ThenByDescending(sameName => sameName.Sum(category => category.UseCount))
                .Take(MaximumSuggestions)
                .Select(sameName => sameName.Key),
        ];
    }
}
