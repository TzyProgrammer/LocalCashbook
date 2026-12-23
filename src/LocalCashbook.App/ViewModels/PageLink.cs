using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;

namespace LocalCashbook.App.ViewModels;

/// <summary>An entry in the menu, and the page it opens.</summary>
public sealed record PageLink(string Title, Geometry Icon, ObservableObject Content);
