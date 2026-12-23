using CommunityToolkit.Mvvm.ComponentModel;

namespace LocalCashbook.App.ViewModels;

/// <summary>Shown when files are missing or damaged, instead of silently starting an empty ledger over them.</summary>
public sealed class UnreadableViewModel(string folderPath) : ObservableObject
{
    public string FolderPath { get; } = folderPath;
}
