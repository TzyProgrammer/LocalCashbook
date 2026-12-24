using System.Runtime.InteropServices;
using Avalonia.Controls;
using Avalonia.Interactivity;
using LocalCashbook.App.ViewModels;

namespace LocalCashbook.App.Views;

/// <summary>The six groups of a recovery key, and the field for the last one.</summary>
public sealed partial class NewRecoveryKeyView : UserControl
{
    public NewRecoveryKeyView() => InitializeComponent();

    private async void OnCopy(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not NewRecoveryKeyViewModel key || TopLevel.GetTopLevel(this)?.Clipboard is not { } clipboard)
        {
            return;
        }

        try
        {
            await SecretClipboard.CopyAsync(clipboard, key.Text);
            key.CopyText = CommonStrings.Copied;
        }
        catch (Exception error) when (error is ExternalException or TimeoutException)
        {
            // Another program is holding the clipboard. The key can still be written down.
            key.CopyText = CommonStrings.CopyFailed;
        }
    }
}
