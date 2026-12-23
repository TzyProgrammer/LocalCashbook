using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using LocalCashbook.App.Controls;
using LocalCashbook.Core.Contracts;

namespace LocalCashbook.App.ViewModels;

/// <summary>The unlocked application: a menu on the left, and one page next to it.</summary>
public sealed partial class ShellViewModel : ObservableObject
{
    public ShellViewModel(ICatalog catalog, ICommand lockCommand)
    {
        LockCommand = lockCommand;
        Pages =
        [
            new PageLink(ShellStrings.Ledger, Icons.Ledger, new LedgerViewModel(catalog)),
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
}
