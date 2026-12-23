using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using LocalCashbook.App.ViewModels;

namespace LocalCashbook.App.Views;

public sealed partial class UnreadableView : UserControl
{
    public UnreadableView() => InitializeComponent();

    private async void OnOpenFolder(object? sender, RoutedEventArgs e)
    {
        if (DataContext is UnreadableViewModel viewModel && TopLevel.GetTopLevel(this) is { } window)
        {
            await window.Launcher.LaunchDirectoryInfoAsync(new DirectoryInfo(viewModel.FolderPath));
        }
    }
}
