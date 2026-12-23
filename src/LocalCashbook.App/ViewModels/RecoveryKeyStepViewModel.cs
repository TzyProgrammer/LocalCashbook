using CommunityToolkit.Mvvm.ComponentModel;

namespace LocalCashbook.App.ViewModels;

/// <summary>Shows the recovery key, and asks for its last group as proof that it has been written down.</summary>
public sealed partial class RecoveryKeyStepViewModel(string recoveryKey) : SetupStepViewModel(2, SetupStrings.RecoveryTitle)
{
    public string RecoveryKey { get; } = recoveryKey;

    public IReadOnlyList<string> Groups { get; } = Core.Rules.RecoveryKey.Groups(recoveryKey);

    [ObservableProperty]
    public partial string LastGroup { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string CopyText { get; set; } = CommonStrings.Copy;

    public override string? FindProblem() =>
        string.Equals(LastGroup.Trim(), Groups[^1], StringComparison.OrdinalIgnoreCase) ? null : SetupStrings.LastGroupWrong;
}
