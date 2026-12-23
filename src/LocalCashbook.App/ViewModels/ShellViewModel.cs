using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LocalCashbook.App.Controls;
using LocalCashbook.Core.Contracts;

namespace LocalCashbook.App.ViewModels;

/// <summary>The unlocked application: a menu on the left, and one page next to it.</summary>
public sealed partial class ShellViewModel : ObservableObject
{
    private readonly LedgerViewModel _ledger;

    public ShellViewModel(ILedger ledger, ICatalog catalog, TimeProvider time, ICommand lockCommand)
    {
        _ledger = new LedgerViewModel(ledger, catalog, time);
        LockCommand = lockCommand;
        Pages =
        [
            new PageLink(ShellStrings.Ledger, Icons.Ledger, _ledger),
            new PageLink(ShellStrings.Dashboard, Icons.Dashboard, new ComingSoonViewModel(ShellStrings.Dashboard)),
            new PageLink(ShellStrings.Reports, Icons.Reports, new ComingSoonViewModel(ShellStrings.Reports)),
            new PageLink(ShellStrings.Catalog, Icons.Catalog, new ComingSoonViewModel(ShellStrings.Catalog)),
            new PageLink(ShellStrings.Settings, Icons.Settings, new ComingSoonViewModel(ShellStrings.Settings)),
        ];
        Current = Pages[0];
    }

    public IReadOnlyList<PageLink> Pages { get; }

    public ICommand LockCommand { get; }

    [ObservableProperty]
    public partial PageLink Current { get; set; }

    // The shortcuts work on every page, and always lead to the ledger.
    [RelayCommand]
    private void WriteEntry() => OpenLedger(_ledger.StartEntryCommand);

    [RelayCommand]
    private void WriteTransfer() => OpenLedger(_ledger.StartTransferCommand);

    [RelayCommand]
    private void Search() => OpenLedger(_ledger.StartSearchCommand);

    private void OpenLedger(ICommand command)
    {
        Current = Pages[0];
        if (command.CanExecute(null))
        {
            command.Execute(null);
        }
    }
}
