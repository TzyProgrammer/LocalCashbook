using CommunityToolkit.Mvvm.ComponentModel;

namespace LocalCashbook.App.ViewModels;

/// <summary>The same question as in the settings, but in the whole window, because there is no ledger to show behind it.</summary>
public sealed class RestoreScreenViewModel(RestoreViewModel question) : ObservableObject
{
    public RestoreViewModel Question { get; } = question;
}
