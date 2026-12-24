using Avalonia.Controls;
using Avalonia.Platform.Storage;

namespace LocalCashbook.App;

/// <summary>
/// Asks in front of the window. No folder is suggested, because Windows then starts in the last one that was used.
/// </summary>
internal sealed class WindowFiles(TopLevel window) : IFiles
{
    public async Task<string?> ChooseTargetAsync(FileKind kind, string suggestedName)
    {
        var file = await window.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            SuggestedFileName = $"{suggestedName}.{kind.Extension}",
            DefaultExtension = kind.Extension,
            FileTypeChoices = [TypeOf(kind)],
            ShowOverwritePrompt = true,
        });
        return file?.TryGetLocalPath();
    }

    public async Task<string?> ChooseSourceAsync(FileKind kind) =>
        await window.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions { FileTypeFilter = [TypeOf(kind)] }) is [var file, ..]
            ? file.TryGetLocalPath()
            : null;

    public Task ShowAsync(string path) => Directory.Exists(path)
        ? window.Launcher.LaunchDirectoryInfoAsync(new DirectoryInfo(path))
        : window.Launcher.LaunchFileInfoAsync(new FileInfo(path));

    private static FilePickerFileType TypeOf(FileKind kind) => new(kind.Name) { Patterns = [$"*.{kind.Extension}"] };
}
