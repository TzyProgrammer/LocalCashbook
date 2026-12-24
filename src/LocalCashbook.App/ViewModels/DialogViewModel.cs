using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace LocalCashbook.App.ViewModels;

/// <summary>Shows a question in front of the page that asks it.</summary>
public interface IDialogs
{
    /// <returns>Whether the owner went ahead, instead of cancelling.</returns>
    Task<bool> ShowAsync(DialogViewModel dialog);
}

/// <summary>A question that the rest of the application waits for.</summary>
public abstract partial class DialogViewModel : ObservableObject
{
    private readonly TaskCompletionSource<bool> _answer = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>Whether the owner went ahead, instead of cancelling.</summary>
    public Task<bool> Answer => _answer.Task;

    protected void Close(bool isDone) => _answer.TrySetResult(isDone);

    [RelayCommand]
    private void Cancel() => Close(isDone: false);
}
