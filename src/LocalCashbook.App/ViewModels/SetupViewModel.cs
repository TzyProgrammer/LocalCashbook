using System.ComponentModel;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LocalCashbook.Core.Contracts;
using LocalCashbook.Core.Rules;

namespace LocalCashbook.App.ViewModels;

/// <summary>
/// The first run: password, recovery key, opening balances. Nothing is written to disk until the last step is
/// complete, so closing the window halfway simply starts over next time.
/// </summary>
public sealed partial class SetupViewModel : ObservableObject
{
    private readonly IVault _vault;
    private readonly PasswordStepViewModel _password = new();
    private readonly RecoveryKeyStepViewModel _recoveryKey;
    private readonly WalletsStepViewModel _wallets = new();

    public SetupViewModel(IVault vault, ICommand restoreCommand, ICommand demoCommand, ICommand chooseLanguageCommand)
    {
        ArgumentNullException.ThrowIfNull(vault);
        _vault = vault;
        RestoreCommand = restoreCommand;
        DemoCommand = demoCommand;
        ChooseLanguageCommand = chooseLanguageCommand;
        _recoveryKey = new RecoveryKeyStepViewModel(vault.GenerateRecoveryKey());
        Steps = [_password, _recoveryKey, _wallets];
        Current = _password;
        foreach (var step in Steps)
        {
            step.PropertyChanged += OnStepChanged;
        }
    }

    public IReadOnlyList<SetupStepViewModel> Steps { get; }

    /// <summary>Starts with a backup instead. Only offered before anything has been filled in.</summary>
    public ICommand RestoreCommand { get; }

    /// <summary>Has a look around first, without a password.</summary>
    public ICommand DemoCommand { get; }

    /// <summary>Starts again in <see cref="OtherLanguage"/>.</summary>
    public ICommand ChooseLanguageCommand { get; }

    public Language OtherLanguage { get; } = Languages.Say(Language.English, Language.Indonesian);

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(NextText), nameof(IsFirst))]
    [NotifyCanExecuteChangedFor(nameof(BackCommand))]
    public partial SetupStepViewModel Current { get; private set; }

    [ObservableProperty]
    public partial string? Problem { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(NextText))]
    [NotifyCanExecuteChangedFor(nameof(BackCommand))]
    public partial bool IsWorking { get; private set; }

    public bool IsFirst => Current == _password;

    public string NextText => Current != _wallets ? CommonStrings.Next : IsWorking ? SetupStrings.Working : SetupStrings.Start;

    [RelayCommand]
    private async Task NextAsync()
    {
        Problem = Current.FindProblem();
        if (Problem is not null)
        {
            return;
        }

        if (Current != _wallets)
        {
            Current = Steps[Current.Number];
            return;
        }

        IsWorking = true;
        try
        {
            await _vault.CreateAsync(_password.Password, _recoveryKey.Key.Text, _wallets.ToWallets());
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Problem = SetupStrings.CreateFailed;
        }
        finally
        {
            IsWorking = false;
        }
    }

    [RelayCommand(CanExecute = nameof(CanGoBack))]
    private void Back()
    {
        Problem = null;
        Current = Steps[Current.Number - 2];
    }

    // The explanation disappears as soon as the owner starts fixing the problem.
    private void OnStepChanged(object? sender, PropertyChangedEventArgs e) => Problem = null;

    private bool CanGoBack() => !IsFirst && !IsWorking;

    partial void OnCurrentChanged(SetupStepViewModel value)
    {
        foreach (var step in Steps)
        {
            step.IsCurrent = step == value;
            step.IsDone = step.Number < value.Number;
        }
    }
}
