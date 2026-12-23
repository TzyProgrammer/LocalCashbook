using Avalonia.Input;
using Avalonia.Input.Platform;

namespace LocalCashbook.App;

internal static class SecretClipboard
{
    /// <summary>
    /// Copies a text that must not spread. On Windows, the extra format keeps it out of the clipboard history (Win+V)
    /// and out of the clipboard that is synchronized with other devices.
    /// </summary>
    public static async Task CopyAsync(IClipboard clipboard, string secret)
    {
        var item = DataTransferItem.CreateText(secret);
        if (OperatingSystem.IsWindows())
        {
            item.Set(DataFormat.CreateBytesPlatformFormat("ExcludeClipboardContentFromMonitorProcessing"), [0]);
        }

        var transfer = new DataTransfer();
        transfer.Add(item);
        await clipboard.SetDataAsync(transfer);
    }
}
