using CommunityToolkit.Mvvm.ComponentModel;

namespace LocalCashbook.App.ViewModels;

/// <summary>A page that a later stage of development fills in.</summary>
public sealed class ComingSoonViewModel(string title) : ObservableObject
{
    public string Title { get; } = title;
}
