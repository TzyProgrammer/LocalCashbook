using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LocalCashbook.Core.Contracts;
using LocalCashbook.Core.Rules;

namespace LocalCashbook.App.ViewModels;

public sealed record AutoLockOption(string Text, int Minutes)
{
    public static IReadOnlyList<AutoLockOption> Choices { get; } =
        [.. Preferences.AutoLockChoices.Select(minutes => new AutoLockOption(SettingsStrings.LocksAfter(minutes), minutes))];
}

/// <summary>What protects the ledger: the password, the recovery key, the automatic lock, and the backups.</summary>
public sealed partial class SettingsViewModel(Services services, IDialogs dialogs, IFiles files, string dataPath) : ObservableObject
{
    private bool _isLoading;
    private bool _isCopying;

    /// <summary>Raised after a choice or a copy that the rest of the application has to know about.</summary>
    public event EventHandler? Changed;

    /// <summary>Whether the choices have been read. Before that, the page would show some that nobody has made.</summary>
    [ObservableProperty]
    public partial bool IsLoaded { get; private set; }

    [ObservableProperty]
    public partial AutoLockOption? AutoLock { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ReminderState))]
    public partial bool HasWeeklyReminder { get; set; }

    public string ReminderState => HasWeeklyReminder ? SettingsStrings.On : SettingsStrings.Off;

    [ObservableProperty]
    public partial string RecoveryKeyText { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial string AutomaticText { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial string ElsewhereText { get; private set; } = string.Empty;

    /// <summary>What just happened.</summary>
    [ObservableProperty]
    public partial string Message { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial bool IsProblem { get; private set; }

    /// <summary>Reads everything again. Called every time the page appears.</summary>
    public async Task LoadAsync()
    {
        try
        {
            var preferences = await services.Settings.GetAsync();
            var status = await services.Backups.GetStatusAsync();
            RecoveryKeyText = SettingsStrings.RecoveryKeyText(await services.Vault.GetRecoveryKeyDateAsync());

            var today = services.Time.Today();
            AutomaticText = SettingsStrings.AutomaticText(status.Newest, today);
            ElsewhereText = SettingsStrings.ElsewhereText(status.CopiedAt, today);

            _isLoading = true;
            AutoLock = AutoLockOption.Choices.Single(option => option.Minutes == preferences.AutoLockMinutes);
            HasWeeklyReminder = preferences.HasWeeklyReminder;
            _isLoading = false;
            IsLoaded = true;
        }
        catch (VaultLockedException)
        {
            // Locked while loading: this page is already gone.
        }
    }

    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task ChangePasswordAsync() => AskAsync(new ChangePasswordViewModel(services.Vault), SettingsStrings.PasswordChanged);

    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task RenewRecoveryKeyAsync() => AskAsync(new RenewRecoveryKeyViewModel(services.Vault), SettingsStrings.RecoveryKeyRenewed);

    /// <summary>When it works, the whole application starts again with the restored ledger, so there is nothing left to say here.</summary>
    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task RestoreAsync() => AskAsync(new RestoreViewModel(services.Backups, files, services.Time, replacesCurrent: true), string.Empty);

    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task CopyAsync()
    {
        if (_isCopying)
        {
            return;
        }

        _isCopying = true;
        try
        {
            if (await files.ChooseTargetAsync(FileKind.Backup, services.Backups.SuggestedName) is { } path)
            {
                await services.Backups.CopyToAsync(path);
                await LoadAsync();
                Say(DescribeCopy(path));
                Changed?.Invoke(this, EventArgs.Empty);
            }
        }
        catch (IOException)
        {
            Say(SettingsStrings.CopyFailed, isProblem: true);
        }
        catch (VaultLockedException)
        {
            // Locked while the window of the operating system was open.
        }
        finally
        {
            _isCopying = false;
        }
    }

    /// <summary>A copy on the same drive does not help when the computer breaks. Only Windows can tell from the path.</summary>
    private string DescribeCopy(string path)
    {
        var folder = Path.GetDirectoryName(path) ?? path;
        return OperatingSystem.IsWindows() && string.Equals(Path.GetPathRoot(path), Path.GetPathRoot(dataPath), StringComparison.OrdinalIgnoreCase)
            ? SettingsStrings.CopiedToSameDrive(folder)
            : SettingsStrings.Copied(folder);
    }

    private async Task AskAsync(DialogViewModel question, string success)
    {
        Say(string.Empty);
        if (await dialogs.ShowAsync(question))
        {
            await LoadAsync();
            Say(success);
        }
    }

    private async void SaveChoices()
    {
        if (_isLoading || AutoLock is not { } autoLock)
        {
            return;
        }

        try
        {
            await services.Settings.SaveAsync(new Preferences(autoLock.Minutes, HasWeeklyReminder));
            Say(string.Empty);
            Changed?.Invoke(this, EventArgs.Empty);
        }
        catch (IOException)
        {
            await LoadAsync();
            Say(CommonStrings.NotWritten, isProblem: true);
        }
        catch (VaultLockedException)
        {
            // Locked at the same moment: this page is already gone.
        }
    }

    private void Say(string message, bool isProblem = false) => (Message, IsProblem) = (message, isProblem);

    partial void OnAutoLockChanged(AutoLockOption? value) => SaveChoices();

    partial void OnHasWeeklyReminderChanged(bool value) => SaveChoices();
}
