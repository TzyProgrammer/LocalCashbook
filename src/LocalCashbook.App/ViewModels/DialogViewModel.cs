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

    /// <summary>Whether the answer is being carried out. The buttons stay enabled, because a disabled one loses the keyboard.</summary>
    [ObservableProperty]
    public partial bool IsWorking { get; private set; }

    protected void Close(bool isDone) => _answer.TrySetResult(isDone);

    /// <summary>Does nothing when the button is pressed again before the work is done.</summary>
    protected async Task RunOnceAsync(Func<Task> work)
    {
        ArgumentNullException.ThrowIfNull(work);
        if (IsWorking)
        {
            return;
        }

        IsWorking = true;
        try
        {
            await work();
        }
        finally
        {
            IsWorking = false;
        }
    }

    [RelayCommand]
    private void Cancel()
    {
        // It is too late for that while a file is being replaced.
        if (!IsWorking)
        {
            Close(isDone: false);
        }
    }
}
