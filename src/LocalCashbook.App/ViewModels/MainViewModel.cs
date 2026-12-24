using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LocalCashbook.Core.Contracts;
using LocalCashbook.Core.Rules;
using LocalCashbook.Core.Storage;

namespace LocalCashbook.App.ViewModels;

/// <summary>
/// Decides which screen fills the window. The lock screen replaces everything else, so no figures stay
/// in the window, or in memory behind it, after locking.
/// </summary>
public sealed partial class MainViewModel : ObservableObject
{
    private readonly Services _services;
    private DemoStore? _demo;

    public MainViewModel(Services services)
    {
        ArgumentNullException.ThrowIfNull(services);
        _services = services;
        Screen = CreateScreen();
        services.Vault.StateChanged += (_, _) => ShowScreen();
        services.Backups.Restored += (_, backup) => Shell?.Announce(RestoreStrings.Restored(backup, services.Time.Today()));
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Shell), nameof(Title))]
    public partial ObservableObject Screen { get; private set; }

    /// <summary>The unlocked application, for the shortcuts of the window. Empty while it is locked.</summary>
    public ShellViewModel? Shell => Screen as ShellViewModel;

    public string Title => _demo is null ? CommonStrings.WindowTitle : CommonStrings.DemoTitle;

    public Appearance Appearance => _services.Appearance;

    [RelayCommand]
    private void Lock()
    {
        if (_demo is null)
        {
            _services.Vault.Lock();
        }
        else
        {
            StopDemo();
        }
    }

    /// <summary>For a new computer, and for a ledger that cannot be opened any more.</summary>
    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task RestoreAsync()
    {
        var question = new RestoreViewModel(_services.Backups, _services.Files, _services.Time, replacesCurrent: false);
        Screen = new RestoreScreenViewModel(question);
        if (!await question.Answer)
        {
            ShowScreen();
        }
    }

    /// <summary>
    /// The own ledger is locked as long as the demo lasts. Leaving the demo asks for the password again, so nobody who is
    /// looking at a demonstration sees the real figures by accident.
    /// </summary>
    [RelayCommand]
    private async Task ToggleDemoAsync()
    {
        if (_demo is not null)
        {
            StopDemo();
            return;
        }

        var demo = await DemoStore.OpenAsync(_services.Time);
        _services.Vault.Lock();
        _demo = demo;
        ShowScreen();
    }

    private void StopDemo()
    {
        _demo?.Dispose();
        _demo = null;
        ShowScreen();
    }

    private void ShowScreen() => Screen = CreateScreen();

    private ObservableObject CreateScreen() => _services.Vault.State switch
    {
        _ when _demo is not null => new ShellViewModel(_services.For(_demo), LockCommand, ToggleDemoCommand, isDemo: true),
        VaultState.New => new SetupViewModel(_services.Vault, RestoreCommand, ToggleDemoCommand),
        VaultState.Locked => new LockViewModel(_services.Vault, _services.Time, RestoreCommand),
        VaultState.Unlocked => new ShellViewModel(_services, LockCommand, ToggleDemoCommand, isDemo: false),
        _ => new UnreadableViewModel(_services.DataPath, _services.Files, RestoreCommand),
    };
}
