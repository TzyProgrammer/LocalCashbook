using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LocalCashbook.Core.Contracts;
using LocalCashbook.Core.Rules;

namespace LocalCashbook.App.ViewModels;

/// <summary>Compares the balances with the money that is really there, and records the difference.</summary>
public sealed partial class ReconcileViewModel : DialogViewModel
{
    private readonly ICatalog _catalog;

    private ReconcileViewModel(ICatalog catalog, IReadOnlyList<Wallet> wallets)
    {
        _catalog = catalog;
        Lines = [.. wallets.Select(wallet => new ReconcileLineViewModel(wallet))];
        foreach (var line in Lines)
        {
            line.PropertyChanged += OnLineChanged;
        }
    }

    /// <summary>Raised when the keyboard has to go back to an amount.</summary>
    public event EventHandler<ReconcileLineViewModel>? FocusRequested;

    public IReadOnlyList<ReconcileLineViewModel> Lines { get; }

    /// <summary>What is going to happen, or why it cannot happen yet.</summary>
    public string Message => !HasFailed ? Announcement : CommonStrings.NotWritten;

    public bool IsProblem => HasFailed || HasUnreadable;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Message), nameof(IsProblem))]
    private partial bool HasFailed { get; set; }

    private bool HasUnreadable => Lines.Any(line => line.Actual is null);

    /// <returns>Whether the balances have been made to match, instead of cancelling.</returns>
    public static async Task<bool> AskAsync(ICatalog catalog, IDialogs dialogs)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        ArgumentNullException.ThrowIfNull(dialogs);
        try
        {
            return await dialogs.ShowAsync(new ReconcileViewModel(catalog, await catalog.GetWalletsAsync()));
        }
        catch (VaultLockedException)
        {
            return false;
        }
    }

    private string Announcement => HasUnreadable
        ? ReconcileStrings.Unreadable
        : ReconcileStrings.Announcement(missing: Lines.Sum(line => Math.Max(0, -line.Difference ?? 0)), leftOver: Lines.Sum(line => Math.Max(0, line.Difference ?? 0)));

    [RelayCommand]
    private async Task SaveAsync()
    {
        if (Lines.FirstOrDefault(line => line.Actual is null) is { } unreadable)
        {
            FocusRequested?.Invoke(this, unreadable);
            return;
        }

        try
        {
            await _catalog.ReconcileAsync(Lines.ToDictionary(line => line.Wallet.Id, line => line.Actual!.Value));
            Close(isDone: true);
        }
        catch (IOException)
        {
            // While it was busy, the button could not keep the keyboard.
            HasFailed = true;
            FocusRequested?.Invoke(this, Lines[0]);
        }
        catch (VaultLockedException)
        {
            // Locked while saving: this question is already gone.
        }
    }

    private void OnLineChanged(object? sender, PropertyChangedEventArgs e)
    {
        HasFailed = false;
        OnPropertyChanged(nameof(Message));
        OnPropertyChanged(nameof(IsProblem));
    }
}

/// <summary>One wallet, with what the application thinks is in it, and what was counted.</summary>
public sealed partial class ReconcileLineViewModel(Wallet wallet) : ObservableObject
{
    public Wallet Wallet { get; } = wallet;

    public string Recorded { get; } = AmountText.Format(wallet.Balance);

    public string Label { get; } = ReconcileStrings.ActualIn(wallet.Name);

    /// <summary>Starts with the balance of the application, so only what differs has to be typed. Nobody can count less than nothing.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Actual), nameof(Difference), nameof(DifferenceText), nameof(IsMatch), nameof(IsLeftOver), nameof(IsMissing))]
    public partial string Input { get; set; } = wallet.Balance >= 0 ? AmountText.Format(wallet.Balance) : string.Empty;

    /// <summary>Whole rupiah, or <see langword="null"/> when the text cannot be read. An empty field is not the same as zero here.</summary>
    public long? Actual => string.IsNullOrWhiteSpace(Input) ? null : AmountText.Parse(Input);

    public long? Difference => Actual - Wallet.Balance;

    public string DifferenceText => Difference switch
    {
        null => ReconcileStrings.NotReadable,
        0 => ReconcileStrings.Match,
        < 0 and var missing => ReconcileStrings.Missing(-missing),
        > 0 and var leftOver => ReconcileStrings.LeftOver(leftOver),
    };

    public bool IsMatch => Difference == 0;

    public bool IsLeftOver => Difference > 0;

    public bool IsMissing => Difference is null or < 0;

    /// <summary>Turns 94rb into 94.000 after typing.</summary>
    public void Tidy()
    {
        if (Actual is { } actual)
        {
            Input = AmountText.Format(actual);
        }
    }
}
