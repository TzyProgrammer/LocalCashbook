using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LocalCashbook.Core.Contracts;
using LocalCashbook.Core.Rules;

namespace LocalCashbook.App.ViewModels;

public sealed record AutoLockOption(string Text, int Minutes)
{
    public static IReadOnlyList<AutoLockOption> Choices =>
        [.. Preferences.AutoLockChoices.Select(minutes => new AutoLockOption(SettingsStrings.LocksAfter(minutes), minutes))];
}

/// <summary>
/// What protects the ledger, what the application looks like, and what has been deleted. The first part is about the own
/// ledger, so it is not there in the demo.
/// </summary>
public sealed partial class SettingsViewModel(Services services, IDialogs dialogs, ShellCommands commands, bool isDemo) : ObservableObject
{
    private bool _isLoading;
    private bool _isCopying;

    /// <summary>Raised after a choice, a copy, or a look in the trash, which the rest of the application has to know about.</summary>
    public event EventHandler? Changed;

    public ICommand ToggleDemoCommand { get; } = commands.ToggleDemo;

    /// <summary>Whether the keyboard belongs to the choice of the language when the page appears.</summary>
    public bool StartsWithLanguage { get; set; }

    public bool IsDemo { get; } = isDemo;

    public string DemoState { get; } = isDemo ? SettingsStrings.On : SettingsStrings.Off;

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

    [ObservableProperty]
    public partial string TrashText { get; private set; } = string.Empty;

    public bool IsLight
    {
        get => services.Appearance.Theme == Theme.Light;
        set => Choose(Theme.Light, value);
    }

    public bool IsDark
    {
        get => services.Appearance.Theme == Theme.Dark;
        set => Choose(Theme.Dark, value);
    }

    public bool IsSystem
    {
        get => services.Appearance.Theme == Theme.System;
        set => Choose(Theme.System, value);
    }

    public bool IsIndonesian
    {
        get => services.Appearance.Language == Language.Indonesian;
        set => Choose(Language.Indonesian, value);
    }

    public bool IsEnglish
    {
        get => services.Appearance.Language == Language.English;
        set => Choose(Language.English, value);
    }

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
            TrashText = SettingsStrings.TrashText((await services.Ledger.GetTrashAsync()).Count);
            if (IsDemo)
            {
                IsLoaded = true;
                return;
            }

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
    private Task RestoreAsync() => AskAsync(new RestoreViewModel(services.Backups, services.Files, services.Time, replacesCurrent: true), string.Empty);

    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task ShowTrashAsync()
    {
        Say(string.Empty);
        await dialogs.ShowAsync(new TrashViewModel(services.Ledger, services.Catalog));
        await LoadAsync();
        Changed?.Invoke(this, EventArgs.Empty);
    }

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
            if (await services.Files.ChooseTargetAsync(FileKind.Backup, services.Backups.SuggestedName) is { } path)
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
        return OperatingSystem.IsWindows() && string.Equals(Path.GetPathRoot(path), Path.GetPathRoot(services.DataPath), StringComparison.OrdinalIgnoreCase)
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

    /// <param name="isChosen">The one that is switched off at the same moment says so too, but only the new one counts.</param>
    private void Choose(Theme theme, bool isChosen)
    {
        if (!isChosen)
        {
            return;
        }

        services.Appearance.Choose(theme);

        // A button that still thinks it is the chosen one says nothing when it really is chosen again.
        OnPropertyChanged(nameof(IsLight));
        OnPropertyChanged(nameof(IsDark));
        OnPropertyChanged(nameof(IsSystem));
    }

    private void Choose(Language language, bool isChosen)
    {
        if (isChosen && language != services.Appearance.Language)
        {
            commands.ChooseLanguage.Execute(language);
        }
    }

    private void Say(string message, bool isProblem = false) => (Message, IsProblem) = (message, isProblem);

    partial void OnAutoLockChanged(AutoLockOption? value) => SaveChoices();

    partial void OnHasWeeklyReminderChanged(bool value) => SaveChoices();
}
