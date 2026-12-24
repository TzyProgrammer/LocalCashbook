using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LocalCashbook.Core.Contracts;

namespace LocalCashbook.App.ViewModels;

public enum RecoveryKeyField
{
    LastGroup,
    Password,
}

/// <summary>Shows a new recovery key. The old one stays valid until the new one has been written down.</summary>
public sealed partial class RenewRecoveryKeyViewModel : DialogViewModel
{
    private readonly IVault _vault;

    public RenewRecoveryKeyViewModel(IVault vault)
    {
        ArgumentNullException.ThrowIfNull(vault);
        _vault = vault;
        Key = new NewRecoveryKeyViewModel(vault.GenerateRecoveryKey());
        Key.PropertyChanged += (_, _) => Problem = null;
    }

    /// <summary>Raised when the text in a field has to be typed again.</summary>
    public event EventHandler<RecoveryKeyField>? Rejected;

    public NewRecoveryKeyViewModel Key { get; }

    [ObservableProperty]
    public partial string Password { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? Problem { get; private set; }

    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task SaveAsync() => RunOnceAsync(async () =>
    {
        if (!Key.IsWrittenDown)
        {
            Reject(SetupStrings.LastGroupWrong, RecoveryKeyField.LastGroup);
            return;
        }

        if (Password.Length == 0)
        {
            Reject(RecoveryKeyStrings.PasswordMissing, RecoveryKeyField.Password);
            return;
        }

        try
        {
            if (await _vault.RenewRecoveryKeyAsync(Password, Key.Text))
            {
                Close(isDone: true);
            }
            else
            {
                Reject(RecoveryKeyStrings.PasswordWrong, RecoveryKeyField.Password);
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Reject(CommonStrings.NotWritten, RecoveryKeyField.Password);
        }
        catch (VaultLockedException)
        {
            // Locked in between: this question is already gone.
        }
    });

    private void Reject(string problem, RecoveryKeyField field)
    {
        Problem = problem;
        Rejected?.Invoke(this, field);
    }

    partial void OnPasswordChanged(string value) => Problem = null;
}
