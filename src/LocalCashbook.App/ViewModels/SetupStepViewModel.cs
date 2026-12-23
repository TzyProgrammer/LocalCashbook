using CommunityToolkit.Mvvm.ComponentModel;

namespace LocalCashbook.App.ViewModels;

/// <summary>One of the three steps on the first run.</summary>
public abstract partial class SetupStepViewModel(int number, string title) : ObservableObject
{
    public int Number { get; } = number;

    public string Title { get; } = title;

    [ObservableProperty]
    public partial bool IsCurrent { get; set; }

    [ObservableProperty]
    public partial bool IsDone { get; set; }

    /// <returns>What still has to be fixed, or <see langword="null"/> when the step is complete.</returns>
    public abstract string? FindProblem();
}
