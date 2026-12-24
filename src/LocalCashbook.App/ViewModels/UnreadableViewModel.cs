using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace LocalCashbook.App.ViewModels;

/// <summary>Shown when files are missing or damaged, instead of silently starting an empty ledger over them.</summary>
public sealed partial class UnreadableViewModel(string folderPath, IFiles files, ICommand restoreCommand) : ObservableObject
{
    public string FolderPath { get; } = folderPath;

    public ICommand RestoreCommand { get; } = restoreCommand;

    [RelayCommand]
    private Task OpenFolderAsync() => files.ShowAsync(FolderPath);
}
