using System.Windows.Input;
using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LocalCashbook.App.Controls;
using LocalCashbook.Core.Contracts;

namespace LocalCashbook.App.ViewModels;

/// <summary>What the pages can ask from the window around them.</summary>
/// <param name="Lock">Also leaves the demo, which has nothing to lock.</param>
/// <param name="ChooseLanguage">Gets a <see cref="Core.Rules.Language"/>.</param>
public sealed record ShellCommands(ICommand Lock, ICommand ToggleDemo, ICommand ChooseLanguage);

/// <summary>The unlocked application: a menu on the left, one page next to it, and now and then a question in front.</summary>
public sealed partial class ShellViewModel : ObservableObject, IDialogs
{
    private readonly Services _services;
    private readonly LedgerViewModel _ledger;
    private readonly SettingsViewModel _settings;

    public ShellViewModel(Services services, ShellCommands commands, bool isDemo)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(commands);
        _services = services;
        _ledger = new LedgerViewModel(services.Ledger, services.Catalog, this, services.Time);
        _settings = new SettingsViewModel(services, this, commands, isDemo);
        _settings.Changed += async (_, _) =>
        {
            _ledger.ForgetLastChange();
            await ApplyChoicesAsync();
        };
        LockCommand = commands.Lock;
        IsDemo = isDemo;
        Pages =
        [
            new PageLink(ShellStrings.Ledger, Icons.Ledger, _ledger),
            new PageLink(ShellStrings.Dashboard, Icons.Dashboard, new DashboardViewModel(services.Insights, services.Time)),
            new PageLink(ShellStrings.Reports, Icons.Reports, new ReportsViewModel(services.Reports, services.Files, services.Time)),
            new PageLink(ShellStrings.Catalog, Icons.Catalog, new CatalogViewModel(services.Catalog, this)),
            new PageLink(ShellStrings.Settings, Icons.Settings, _settings),
        ];
        Current = Pages[0];
    }

    public IReadOnlyList<PageLink> Pages { get; }

    public ICommand LockCommand { get; }

    /// <summary>Whether everything on the pages is made up.</summary>
    public bool IsDemo { get; }

    public string LockText => IsDemo ? ShellStrings.LeaveDemo : ShellStrings.LockNow;

    public Geometry LockIcon => IsDemo ? Icons.Leave : Icons.Lock;

    [ObservableProperty]
    public partial PageLink Current { get; set; }

    /// <summary>The question that has to be answered first, if any.</summary>
    [ObservableProperty]
    public partial DialogViewModel? Dialog { get; private set; }

    [ObservableProperty]
    public partial Notice? Notice { get; private set; }

    /// <summary>Called once, right after the ledger has been opened.</summary>
    public async Task LoadAsync()
    {
        if (IsDemo)
        {
            Announce(ShellStrings.Demo);
            return;
        }

        try
        {
            await _services.Ledger.ClearTrashAsync();

            // Normally there is nothing to do, because locking the ledger already made one.
            await _services.Backups.CreateDailyAsync();
        }
        catch (IOException)
        {
            Notice = new Notice(ShellStrings.BackupFailed, CommonStrings.Close, DismissCommand, IsProblem: true);
        }
        catch (VaultLockedException)
        {
            return;
        }

        await ApplyChoicesAsync();
    }

    /// <summary>Goes back to where another language has just been chosen.</summary>
    public void ShowLanguage()
    {
        _settings.StartsWithLanguage = true;
        Current = Pages[^1];
    }

    /// <summary>Says something that the owner has to know, whatever page is open.</summary>
    public void Announce(string text) => Notice = new Notice(text, CommonStrings.Close, DismissCommand);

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

    /// <summary>Reminds the owner of a copy when it is time for one, unless there is something else to say.</summary>
    private async Task ApplyChoicesAsync()
    {
        if (IsDemo)
        {
            // The own ledger is locked, and its choices stay as they are.
            return;
        }

        try
        {
            _services.AutoLock.Delay = TimeSpan.FromMinutes((await _services.Settings.GetAsync()).AutoLockMinutes);
            var backups = await _services.Backups.GetStatusAsync();
            if (backups.IsCopyDue)
            {
                Notice ??= new Notice(
                    backups.CopiedAt is null ? ShellStrings.NeverCopied : ShellStrings.CopyDue,
                    ShellStrings.Later,
                    PostponeReminderCommand,
                    SettingsStrings.CopyNow,
                    CopyBackupCommand);
            }
            else if (Notice?.Action == CopyBackupCommand)
            {
                Notice = null;
            }
        }
        catch (VaultLockedException)
        {
            // Locked in between, so there is nobody to remind.
        }
    }

    // The shortcuts work on every page, and always lead to the ledger.
    [RelayCommand]
    private void WriteEntry() => OpenLedger(_ledger.StartEntryCommand);

    [RelayCommand]
    private void WriteTransfer() => OpenLedger(_ledger.StartTransferCommand);

    [RelayCommand]
    private void Search() => OpenLedger(_ledger.StartSearchCommand);

    [RelayCommand]
    private void Dismiss() => Notice = null;

    /// <summary>The page with the settings says how it went.</summary>
    [RelayCommand]
    private void CopyBackup()
    {
        Current = Pages[^1];
        _settings.CopyCommand.Execute(null);
    }

    [RelayCommand]
    private async Task PostponeReminderAsync()
    {
        Notice = null;
        try
        {
            await _services.Backups.PostponeReminderAsync();
        }
        catch (Exception e) when (e is IOException or VaultLockedException)
        {
            // The reminder comes back a little sooner than asked.
        }
    }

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
