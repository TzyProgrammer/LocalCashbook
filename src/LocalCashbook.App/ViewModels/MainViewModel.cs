using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LocalCashbook.Core.Contracts;
using LocalCashbook.Core.Storage;

namespace LocalCashbook.App.ViewModels;

/// <summary>
/// Decides which screen fills the window. The lock screen replaces everything else, so no figures stay
/// in the window, or in memory behind it, after locking.
/// </summary>
public sealed partial class MainViewModel : ObservableObject
{
    private readonly IVault _vault;
    private readonly ICatalog _catalog;
    private readonly DataFolder _folder;
    private readonly TimeProvider _time;

    public MainViewModel(IVault vault, ICatalog catalog, DataFolder folder, TimeProvider time)
    {
        ArgumentNullException.ThrowIfNull(vault);
        _vault = vault;
        _catalog = catalog;
        _folder = folder;
        _time = time;
        Screen = CreateScreen();
        vault.StateChanged += (_, _) => Screen = CreateScreen();
    }

    [ObservableProperty]
    public partial ObservableObject Screen { get; private set; }

    [RelayCommand]
    private void Lock() => _vault.Lock();

    private ObservableObject CreateScreen() => _vault.State switch
    {
        VaultState.New => new SetupViewModel(_vault),
        VaultState.Locked => new LockViewModel(_vault, _time),
        VaultState.Unlocked => new ShellViewModel(_catalog, LockCommand),
        _ => new UnreadableViewModel(_folder.Path),
    };
}
