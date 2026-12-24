using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using LocalCashbook.App.ViewModels;

namespace LocalCashbook.App.Views;

/// <summary>The arrow keys choose a line, and Enter takes it back.</summary>
public sealed partial class TrashView : UserControl
{
    public TrashView()
    {
        InitializeComponent();
        RowsList.AddHandler(KeyDownEvent, OnListKeyDown, RoutingStrategies.Tunnel);
    }

    protected override async void OnLoaded(RoutedEventArgs e)
    {
        base.OnLoaded(e);
        if (DataContext is TrashViewModel { Rows.Count: 0 } viewModel)
        {
            viewModel.FocusRequested += OnFocusRequested;
            await viewModel.LoadAsync();
        }
    }

    private void OnListKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && DataContext is TrashViewModel viewModel)
        {
            viewModel.RestoreCommand.Execute(null);
            e.Handled = true;
        }
    }

    // The list only accepts the focus after its lines have been drawn.
    private void OnFocusRequested(object? sender, EventArgs e) => Dispatcher.UIThread.Post(() =>
    {
        Control target = RowsList.SelectedItem is { } selected && RowsList.ContainerFromItem(selected) is { } line ? line : CloseButton;
        target.Focus(NavigationMethod.Tab);
    });
}
