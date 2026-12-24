using System.Windows.Input;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LocalCashbook.Core.Contracts;
using LocalCashbook.Core.Rules;

namespace LocalCashbook.App.ViewModels;

/// <summary>Opens the ledger with the password. A forgotten password is replaced with the help of the recovery key.</summary>
public sealed partial class LockViewModel : ObservableObject
{
    private readonly IVault _vault;
    private readonly DispatcherTimer _countdown;

    public LockViewModel(IVault vault, TimeProvider time, ICommand restoreCommand)
    {
        ArgumentNullException.ThrowIfNull(vault);
        ArgumentNullException.ThrowIfNull(time);
        _vault = vault;
        RestoreCommand = restoreCommand;
        BookTitle = LockStrings.BookOf(time.GetLocalNow().Year);
        _countdown = new DispatcherTimer(TimeSpan.FromSeconds(1), DispatcherPriority.Normal, (_, _) => ShowPause());
        _countdown.Stop();
        ShowMode(LockMode.Password);
        ShowPause();
    }

    /// <summary>Raised when the text in the field has to be typed again.</summary>
    public event EventHandler? SecretRejected;

    public string BookTitle { get; }

    public ICommand RestoreCommand { get; }

    /// <summary>Whether the right password does not help any more, because the ledger is damaged.</summary>
    [ObservableProperty]
    public partial bool IsDamaged { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsPasswordMode), nameof(IsRecoveryKeyMode), nameof(IsNewPasswordMode), nameof(SwitchText), nameof(SubmitText))]
    public partial LockMode Mode { get; private set; }

    [ObservableProperty]
    public partial string Password { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string RecoveryKeyText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string NewPassword { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string RepeatPassword { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Message { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial bool IsProblem { get; private set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SubmitCommand))]
    public partial bool IsPaused { get; private set; }

    public bool IsPasswordMode => Mode == LockMode.Password;

    public bool IsRecoveryKeyMode => Mode == LockMode.RecoveryKey;

    public bool IsNewPasswordMode => Mode == LockMode.NewPassword;

    public string SwitchText => IsPasswordMode ? LockStrings.UseRecoveryKey : LockStrings.UsePassword;

    public string SubmitText => Mode switch
    {
        LockMode.Password => LockStrings.Open,
        LockMode.RecoveryKey => LockStrings.CheckKey,
        _ => LockStrings.SaveAndOpen,
    };

    private bool CanSubmit => !IsPaused;

    [RelayCommand(CanExecute = nameof(CanSubmit))]
    private Task SubmitAsync() => Mode switch
    {
        LockMode.Password => OpenWithPasswordAsync(),
        LockMode.RecoveryKey => CheckRecoveryKeyAsync(),
        _ => SaveNewPasswordAsync(),
    };

    [RelayCommand]
    private void SwitchMode()
    {
        ShowMode(IsPasswordMode ? LockMode.RecoveryKey : LockMode.Password);
        ShowPause();
    }

    private async Task OpenWithPasswordAsync()
    {
        if (Password.Length == 0)
        {
            Reject(LockStrings.PasswordMissing);
            return;
        }

        // On success the vault changes state, and the main window replaces this screen.
        ShowResult(await _vault.UnlockAsync(Password), LockStrings.PasswordWrong);
        ShowPause();
    }

    private async Task CheckRecoveryKeyAsync()
    {
        if (!RecoveryKey.TryNormalize(RecoveryKeyText, out _))
        {
            Reject(LockStrings.RecoveryKeyIncomplete);
            return;
        }

        var result = await _vault.CheckRecoveryKeyAsync(RecoveryKeyText);
        if (result == UnlockResult.Success)
        {
            ShowMode(LockMode.NewPassword);
        }
        else
        {
            ShowResult(result, LockStrings.RecoveryKeyWrong);
        }
    }

    private async Task SaveNewPasswordAsync()
    {
        if (!PasswordRules.IsLongEnough(NewPassword))
        {
            Reject(CommonStrings.PasswordTooShort);
        }
        else if (NewPassword != RepeatPassword)
        {
            Reject(CommonStrings.PasswordsDiffer);
        }
        else
        {
            ShowResult(await _vault.ResetPasswordAsync(RecoveryKeyText, NewPassword), LockStrings.RecoveryKeyWrong);
        }
    }

    private void ShowMode(LockMode mode)
    {
        Mode = mode;
        Password = NewPassword = RepeatPassword = string.Empty;
        if (mode != LockMode.NewPassword)
        {
            RecoveryKeyText = string.Empty;
        }

        ShowHint();
    }

    private void ShowResult(UnlockResult result, string wrongSecret)
    {
        switch (result)
        {
            case UnlockResult.WrongSecret:
                Reject(wrongSecret);
                break;
            case UnlockResult.Unreadable:
                Reject(LockStrings.Unreadable);
                IsDamaged = true;
                break;
            case UnlockResult.NewerVersion:
                Reject(LockStrings.NewerVersion);
                break;
        }
    }

    /// <summary>Counts the seconds down while password attempts are blocked. The recovery key keeps working.</summary>
    private void ShowPause()
    {
        var left = IsPasswordMode ? _vault.RetryAfter : TimeSpan.Zero;
        var wasPaused = IsPaused;
        IsPaused = left > TimeSpan.Zero;
        _countdown.IsEnabled = IsPaused;

        if (IsPaused)
        {
            Message = LockStrings.Paused(left);
            IsProblem = true;
        }
        else if (wasPaused)
        {
            ShowHint();
        }
    }

    private void Reject(string problem)
    {
        Message = problem;
        IsProblem = true;
        SecretRejected?.Invoke(this, EventArgs.Empty);
    }

    private void ShowHint()
    {
        Message = Mode switch
        {
            LockMode.Password => LockStrings.AutoLockHint,
            LockMode.RecoveryKey => LockStrings.RecoveryKeyHint,
            _ => LockStrings.NewPasswordHint,
        };
        IsProblem = false;
    }

    // The explanation disappears as soon as the owner types again.
    private void OnTyping()
    {
        if (!IsPaused)
        {
            ShowHint();
        }
    }

    partial void OnPasswordChanged(string value) => OnTyping();

    partial void OnRecoveryKeyTextChanged(string value) => OnTyping();

    partial void OnNewPasswordChanged(string value) => OnTyping();

    partial void OnRepeatPasswordChanged(string value) => OnTyping();
}
