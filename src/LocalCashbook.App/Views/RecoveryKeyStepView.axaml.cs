using System.Runtime.InteropServices;
using Avalonia.Controls;
using Avalonia.Interactivity;
using LocalCashbook.App.ViewModels;

namespace LocalCashbook.App.Views;

public sealed partial class RecoveryKeyStepView : UserControl
{
    public RecoveryKeyStepView() => InitializeComponent();

    private async void OnCopy(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not RecoveryKeyStepViewModel step || TopLevel.GetTopLevel(this)?.Clipboard is not { } clipboard)
        {
            return;
        }

        try
        {
            await SecretClipboard.CopyAsync(clipboard, step.RecoveryKey);
            step.CopyText = SetupStrings.Copied;
        }
        catch (Exception error) when (error is ExternalException or TimeoutException)
        {
            // Another program is holding the clipboard. The key can still be written down.
            step.CopyText = SetupStrings.CopyFailed;
        }
    }
}
