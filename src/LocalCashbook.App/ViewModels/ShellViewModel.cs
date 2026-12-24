using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LocalCashbook.App.Controls;
using LocalCashbook.Core.Contracts;

namespace LocalCashbook.App.ViewModels;

/// <summary>The unlocked application: a menu on the left, one page next to it, and now and then a question in front.</summary>
public sealed partial class ShellViewModel : ObservableObject, IDialogs
{
    private readonly LedgerViewModel _ledger;

    public ShellViewModel(ILedger ledger, ICatalog catalog, IInsights insights, TimeProvider time, ICommand lockCommand)
    {
        _ledger = new LedgerViewModel(ledger, catalog, this, time);
        LockCommand = lockCommand;
        Pages =
        [
            new PageLink(ShellStrings.Ledger, Icons.Ledger, _ledger),
            new PageLink(ShellStrings.Dashboard, Icons.Dashboard, new DashboardViewModel(insights, time)),
            new PageLink(ShellStrings.Reports, Icons.Reports, new ComingSoonViewModel(ShellStrings.Reports)),
            new PageLink(ShellStrings.Catalog, Icons.Catalog, new CatalogViewModel(catalog, this)),
            new PageLink(ShellStrings.Settings, Icons.Settings, new ComingSoonViewModel(ShellStrings.Settings)),
        ];
        Current = Pages[0];
    }

    public IReadOnlyList<PageLink> Pages { get; }

    public ICommand LockCommand { get; }

    [ObservableProperty]
    public partial PageLink Current { get; set; }

    /// <summary>The question that has to be answered first, if any.</summary>
    [ObservableProperty]
    public partial DialogViewModel? Dialog { get; private set; }

    public async Task<bool> ShowAsync(DialogViewModel dialog)
    {
        ArgumentNullException.ThrowIfNull(dialog);
        if (Dialog is not null)
        {
            // Asked twice, because the button was pressed twice.
            return false;
        }

        Dialog = dialog;
        var isDone = await dialog.Answer;
        Dialog = null;
        return isDone;
    }

    // The shortcuts work on every page, and always lead to the ledger.
    [RelayCommand]
    private void WriteEntry() => OpenLedger(_ledger.StartEntryCommand);

    [RelayCommand]
    private void WriteTransfer() => OpenLedger(_ledger.StartTransferCommand);

    [RelayCommand]
    private void Search() => OpenLedger(_ledger.StartSearchCommand);

    private void OpenLedger(ICommand command)
    {
        if (Dialog is not null)
        {
            return;
        }

        Current = Pages[0];
        if (command.CanExecute(null))
        {
            command.Execute(null);
        }
    }
}
