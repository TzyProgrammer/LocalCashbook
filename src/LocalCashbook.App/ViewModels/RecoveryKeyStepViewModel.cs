namespace LocalCashbook.App.ViewModels;

/// <summary>Shows the recovery key for the first time.</summary>
public sealed class RecoveryKeyStepViewModel : SetupStepViewModel
{
    public RecoveryKeyStepViewModel(string recoveryKey)
        : base(2, SetupStrings.RecoveryTitle)
    {
        Key = new NewRecoveryKeyViewModel(recoveryKey);
        Key.PropertyChanged += (_, _) => OnPropertyChanged(nameof(Key));
    }

    public NewRecoveryKeyViewModel Key { get; }

    public override string? FindProblem() => Key.IsWrittenDown ? null : SetupStrings.LastGroupWrong;
}
