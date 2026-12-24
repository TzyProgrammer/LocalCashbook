using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LocalCashbook.Core.Contracts;
using LocalCashbook.Core.Rules;

namespace LocalCashbook.App.ViewModels;

/// <summary>
/// Decides which screen fills the window. The lock screen replaces everything else, so no figures stay
/// in the window, or in memory behind it, after locking.
/// </summary>
public sealed partial class MainViewModel : ObservableObject
{
    private readonly Services _services;
    private readonly AutoLock _autoLock;
    private readonly IFiles _files;
    private readonly string _dataPath;

    public MainViewModel(Services services, AutoLock autoLock, IFiles files, string dataPath)
    {
        ArgumentNullException.ThrowIfNull(services);
        _services = services;
        _autoLock = autoLock;
        _files = files;
        _dataPath = dataPath;
        Screen = CreateScreen();
        services.Vault.StateChanged += (_, _) => Screen = CreateScreen();
        services.Backups.Restored += (_, backup) => Shell?.Announce(RestoreStrings.Restored(backup, services.Time.Today()));
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Shell))]
    public partial ObservableObject Screen { get; private set; }

    /// <summary>The unlocked application, for the shortcuts of the window. Empty while it is locked.</summary>
    public ShellViewModel? Shell => Screen as ShellViewModel;

    [RelayCommand]
    private void Lock() => _services.Vault.Lock();

    /// <summary>For a new computer, and for a ledger that cannot be opened any more.</summary>
    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task RestoreAsync()
    {
        var question = new RestoreViewModel(_services.Backups, _files, _services.Time, replacesCurrent: false);
        Screen = new RestoreScreenViewModel(question);
        if (!await question.Answer)
        {
            Screen = CreateScreen();
        }
    }

    private ObservableObject CreateScreen() => _services.Vault.State switch
    {
        VaultState.New => new SetupViewModel(_services.Vault, RestoreCommand),
        VaultState.Locked => new LockViewModel(_services.Vault, _services.Time, RestoreCommand),
        VaultState.Unlocked => new ShellViewModel(_services, _autoLock, _files, _dataPath, LockCommand),
        _ => new UnreadableViewModel(_dataPath, _files, RestoreCommand),
    };
}
