using System.Collections.ObjectModel;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LocalCashbook.Core.Contracts;
using LocalCashbook.Core.Rules;

namespace LocalCashbook.App.ViewModels;

/// <summary>The wallets and how much money is in them today.</summary>
public sealed partial class WalletsStepViewModel : SetupStepViewModel
{
    public WalletsStepViewModel()
        : base(3, SetupStrings.WalletsTitle)
    {
        Add(new WalletRowViewModel(SetupStrings.DefaultBank, WalletKind.Bank, isAdded: false));
        Add(new WalletRowViewModel(SetupStrings.DefaultEwallet, WalletKind.Ewallet, isAdded: false));
        Add(new WalletRowViewModel(SetupStrings.DefaultCash, WalletKind.Cash, isAdded: false));
    }

    public ObservableCollection<WalletRowViewModel> Rows { get; } = [];

    public string Total => AmountText.Format(Rows.Sum(row => row.Balance ?? 0));

    public IReadOnlyList<NewWallet> ToWallets() =>
        [.. Rows.Select(row => new NewWallet(row.Name.Trim(), row.Kind, row.Balance ?? 0))];

    public override string? FindProblem()
    {
        if (Rows.Any(row => string.IsNullOrWhiteSpace(row.Name)))
        {
            return SetupStrings.WalletNameMissing;
        }

        var twice = Rows.GroupBy(row => row.Name.Trim(), StringComparer.OrdinalIgnoreCase).FirstOrDefault(group => group.Count() > 1);
        if (twice is not null)
        {
            return SetupStrings.WalletNameTwice(twice.Key);
        }

        return Rows.FirstOrDefault(row => row.Balance is null) is { } unreadable
            ? SetupStrings.BalanceUnreadable(unreadable.Name)
            : null;
    }

    [RelayCommand]
    private void AddWallet() => Add(new WalletRowViewModel(string.Empty, WalletKind.Bank, isAdded: true));

    [RelayCommand(CanExecute = nameof(CanRemoveWallet))]
    private void RemoveWallet(WalletRowViewModel row)
    {
        row.PropertyChanged -= OnRowChanged;
        Rows.Remove(row);
        RefreshAfterRowsChanged();
    }

    private bool CanRemoveWallet() => Rows.Count > 1;

    private void Add(WalletRowViewModel row)
    {
        row.PropertyChanged += OnRowChanged;
        Rows.Add(row);
        RefreshAfterRowsChanged();
    }

    private void OnRowChanged(object? sender, PropertyChangedEventArgs e) => OnPropertyChanged(nameof(Total));

    private void RefreshAfterRowsChanged()
    {
        OnPropertyChanged(nameof(Total));
        RemoveWalletCommand.NotifyCanExecuteChanged();
    }
}
