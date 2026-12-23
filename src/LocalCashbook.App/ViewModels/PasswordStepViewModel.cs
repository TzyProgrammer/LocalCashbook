using CommunityToolkit.Mvvm.ComponentModel;
using LocalCashbook.Core.Rules;

namespace LocalCashbook.App.ViewModels;

public sealed partial class PasswordStepViewModel() : SetupStepViewModel(1, SetupStrings.PasswordTitle)
{
    [ObservableProperty]
    public partial string Password { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Repeat { get; set; } = string.Empty;

    public override string? FindProblem()
    {
        if (!PasswordRules.IsLongEnough(Password))
        {
            return CommonStrings.PasswordTooShort;
        }

        return Password == Repeat ? null : CommonStrings.PasswordsDiffer;
    }
}
