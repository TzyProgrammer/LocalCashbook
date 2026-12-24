using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LocalCashbook.Core.Contracts;
using LocalCashbook.Core.Rules;

namespace LocalCashbook.App.ViewModels;

public enum CatalogField
{
    Name,
    OpeningBalance,
}

/// <summary>Where the keyboard has to go. That is the start of the page when there is no line.</summary>
public sealed record CatalogFocus(CatalogLineViewModel? Line, CatalogField Field = CatalogField.Name);

/// <summary>The page with wallets and categories. Both are changed right in their table, one line at a time.</summary>
public sealed partial class CatalogViewModel(ICatalog catalog, IDialogs dialogs) : ObservableObject
{
    private CatalogLineViewModel? _edited;

    /// <summary>Raised when the keyboard has to move to another line or field.</summary>
    public event EventHandler<CatalogFocus>? FocusRequested;

    public ObservableCollection<WalletLineViewModel> Wallets { get; } = [];

    public ObservableCollection<CategoryLineViewModel> Expenses { get; } = [];

    public ObservableCollection<CategoryLineViewModel> Incomes { get; } = [];

    [ObservableProperty]
    public partial string OpeningTotal { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial string BalanceTotal { get; private set; } = string.Empty;

    /// <summary>What just happened, or what to pay attention to.</summary>
    [ObservableProperty]
    public partial string Message { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial bool IsProblem { get; private set; }

    /// <summary>Reads everything again. Called every time the page appears.</summary>
    public async Task LoadAsync()
    {
        try
        {
            var wallets = await catalog.GetWalletsAsync();
            var categories = await catalog.GetCategoriesAsync(includeArchived: true);

            _edited = null;
            Say(string.Empty);
            Replace(Wallets, wallets.Select(wallet => new WalletLineViewModel(wallet)));
            Replace(Expenses, LinesOf(categories, EntryType.Expense));
            Replace(Incomes, LinesOf(categories, EntryType.Income));
            OpeningTotal = AmountText.Format(wallets.Sum(wallet => wallet.OpeningBalance));
            BalanceTotal = AmountText.Format(wallets.Sum(wallet => wallet.Balance));
        }
        catch (VaultLockedException)
        {
            // Locked while loading: this page is already gone.
        }
    }

    [RelayCommand]
    private void AddWallet()
    {
        CancelEditing();
        var line = new WalletLineViewModel(wallet: null);
        Wallets.Add(line);
        Edit(line);
    }

    [RelayCommand]
    private void AddCategory(EntryType type)
    {
        CancelEditing();
        var line = new CategoryLineViewModel(category: null, type);
        LinesFor(type).Insert(0, line);
        Edit(line);
    }

    [RelayCommand]
    private void Edit(CatalogLineViewModel line)
    {
        if (line != _edited)
        {
            CancelEditing();
        }

        _edited = line;
        line.IsEditing = true;
        Say(line switch
        {
            WalletLineViewModel { IsNew: true } => CatalogStrings.AddWalletHint,
            WalletLineViewModel => CatalogStrings.EditWalletHint,
            { IsNew: true } => string.Empty,
            _ => CatalogStrings.EditCategoryHint,
        });
        RequestFocus(line);
    }

    [RelayCommand]
    private void Cancel()
    {
        var line = _edited;
        CancelEditing();
        Say(string.Empty);
        RequestFocus(line is { IsNew: false } ? line : null);
    }

    [RelayCommand]
    private Task SaveAsync() => _edited switch
    {
        { } line when string.IsNullOrWhiteSpace(line.NameInput) => RefuseAsync(line, CatalogStrings.NameMissing),
        WalletLineViewModel { Opening: null } line => RefuseAsync(line, SetupStrings.BalanceUnreadable(line.NameInput.Trim()), CatalogField.OpeningBalance),
        WalletLineViewModel line => SaveAsync(
            line,
            async () => (await (line.Wallet is { } wallet ? catalog.UpdateWalletAsync(wallet.Id, line.ToWallet()) : catalog.AddWalletAsync(line.ToWallet()))).Reason,
            CatalogStrings.WalletNameTaken,
            CatalogStrings.WalletSaved),
        CategoryLineViewModel { Category: { } category } line => SaveAsync(
            line,
            async () => (await catalog.RenameCategoryAsync(category.Id, line.NameInput)).Reason,
            CatalogStrings.CategoryNameTaken,
            CatalogStrings.CategoryRenamed),
        CategoryLineViewModel line => SaveAsync(
            line,
            async () => (await catalog.AddCategoryAsync(line.NameInput, line.Type)).Reason,
            CatalogStrings.CategoryNameTaken,
            CatalogStrings.CategoryAdded),
        _ => Task.CompletedTask,
    };

    /// <summary>Hides a category, or offers it again.</summary>
    [RelayCommand]
    private async Task ToggleArchivedAsync(CategoryLineViewModel line)
    {
        if (line.Category is { } category && await TryAsync(() => catalog.SetArchivedAsync(category.Id, !category.Archived)))
        {
            await LoadAsync();
            Say(category.Archived ? CatalogStrings.CategoryUnarchived(category.Name) : CatalogStrings.CategoryArchived(category.Name));
            RequestFocus(FindAgain(line, category.Name));
        }
    }

    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task ReconcileAsync()
    {
        CancelEditing();
        if (await ReconcileViewModel.AskAsync(catalog, dialogs))
        {
            await LoadAsync();
            Say(ReconcileStrings.Done);
        }
    }

    /// <summary>The categories that can be chosen come first, then the ones that are filled in automatically, then the archived ones.</summary>
    private static IEnumerable<CategoryLineViewModel> LinesOf(IReadOnlyList<Category> categories, EntryType type) => categories
        .Where(category => category.Type == type)
        .OrderBy(category => category.Archived)
        .ThenBy(category => category.IsSystem)
        .Select(category => new CategoryLineViewModel(category, type));

    private static void Replace<T>(ObservableCollection<T> lines, IEnumerable<T> newLines)
    {
        lines.Clear();
        foreach (var line in newLines)
        {
            lines.Add(line);
        }
    }

    private ObservableCollection<CategoryLineViewModel> LinesFor(EntryType type) => type == EntryType.Income ? Incomes : Expenses;

    private void CancelEditing()
    {
        switch (_edited)
        {
            case WalletLineViewModel { IsNew: true } line:
                Wallets.Remove(line);
                break;
            case CategoryLineViewModel { IsNew: true } line:
                LinesFor(line.Type).Remove(line);
                break;
            case { } line:
                line.Reset();
                break;
        }

        _edited = null;
    }

    private async Task SaveAsync(CatalogLineViewModel line, Func<Task<Rejection?>> save, Func<string, string> explainTaken, Func<string, string> confirm)
    {
        var name = line.NameInput.Trim();
        Rejection? reason = null;
        if (!await TryAsync(async () => reason = await save()))
        {
            return;
        }

        if (reason is not null)
        {
            await RefuseAsync(line, reason == Rejection.NameTaken ? explainTaken(name) : CatalogStrings.NameMissing);
            return;
        }

        await LoadAsync();
        Say(confirm(name));
        RequestFocus(FindAgain(line, name));
    }

    private Task RefuseAsync(CatalogLineViewModel line, string problem, CatalogField field = CatalogField.Name)
    {
        Say(problem, isProblem: true);
        RequestFocus(line, field);
        return Task.CompletedTask;
    }

    private void RequestFocus(CatalogLineViewModel? line, CatalogField field = CatalogField.Name) =>
        FocusRequested?.Invoke(this, new CatalogFocus(line, field));

    /// <summary>After reading everything again, the same line is a new object.</summary>
    private CatalogLineViewModel? FindAgain(CatalogLineViewModel old, string name)
    {
        IEnumerable<CatalogLineViewModel> lines = old is CategoryLineViewModel category ? LinesFor(category.Type) : Wallets;
        return lines.FirstOrDefault(line => line.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
    }

    private async Task<bool> TryAsync(Func<Task> change)
    {
        try
        {
            await change();
            return true;
        }
        catch (IOException)
        {
            Say(CommonStrings.NotWritten, isProblem: true);
            return false;
        }
        catch (VaultLockedException)
        {
            return false;
        }
    }

    private void Say(string message, bool isProblem = false) => (Message, IsProblem) = (message, isProblem);
}
