using System.Runtime.InteropServices;
using LocalCashbook.Core.Storage;

namespace LocalCashbook.App;

/// <summary>
/// The last thing that happens before an unexpected error closes the application. The details stay on this
/// computer in error.log, and never contain transactions or passwords.
/// </summary>
internal static class CrashReport
{
    private const uint ErrorIcon = 0x10;

    public static void Show(object error)
    {
        var path = Path.Combine(DataFolder.Default.Path, "error.log");
        try
        {
            DataFolder.Default.Create();
            var version = typeof(CrashReport).Assembly.GetName().Version;
            File.WriteAllText(path, $"{DateTimeOffset.Now:O}{Environment.NewLine}LocalCashbook {version}, {RuntimeInformation.OSDescription}{Environment.NewLine}{error}{Environment.NewLine}");
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            path = e.Message;
        }

        if (OperatingSystem.IsWindows())
        {
            // Avalonia may be the part that failed, so the message comes straight from Windows.
            _ = MessageBox(IntPtr.Zero, CommonStrings.Crash(path), CommonStrings.AppName, ErrorIcon);
        }
    }

    [DllImport("user32.dll", EntryPoint = "MessageBoxW", CharSet = CharSet.Unicode, ExactSpelling = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int MessageBox(IntPtr owner, string text, string caption, uint type);
}
