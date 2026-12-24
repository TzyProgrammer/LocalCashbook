using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LocalCashbook.Core.Contracts;
using LocalCashbook.Core.Rules;

namespace LocalCashbook.App.ViewModels;

public enum PasswordField
{
    Current,
    New,
    Repeat,
}

/// <summary>Asks for the current password, and twice for a new one.</summary>
public sealed partial class ChangePasswordViewModel(IVault vault) : DialogViewModel
{
    /// <summary>Raised when the text in a field has to be typed again.</summary>
    public event EventHandler<PasswordField>? Rejected;

    [ObservableProperty]
    public partial string Current { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string New { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Repeat { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? Problem { get; private set; }

    private (string Problem, PasswordField Field)? Mistake => this switch
    {
        { Current.Length: 0 } => (PasswordStrings.CurrentMissing, PasswordField.Current),
        _ when !PasswordRules.IsLongEnough(New) => (CommonStrings.PasswordTooShort, PasswordField.New),
        _ when New == Current => (PasswordStrings.SameAsBefore, PasswordField.New),
        _ when New != Repeat => (CommonStrings.PasswordsDiffer, PasswordField.Repeat),
        _ => null,
    };

    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task SaveAsync() => RunOnceAsync(async () =>
    {
        if (Mistake is { } mistake)
        {
            Reject(mistake.Problem, mistake.Field);
            return;
        }

        try
        {
            if (await vault.ChangePasswordAsync(Current, New))
            {
                Close(isDone: true);
            }
            else
            {
                Reject(PasswordStrings.CurrentWrong, PasswordField.Current);
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Reject(CommonStrings.NotWritten, PasswordField.Repeat);
        }
    });

    private void Reject(string problem, PasswordField field)
    {
        Problem = problem;
        Rejected?.Invoke(this, field);
    }

    // The explanation disappears as soon as the owner starts fixing the problem.
    partial void OnCurrentChanged(string value) => Problem = null;

    partial void OnNewChanged(string value) => Problem = null;

    partial void OnRepeatChanged(string value) => Problem = null;
}
