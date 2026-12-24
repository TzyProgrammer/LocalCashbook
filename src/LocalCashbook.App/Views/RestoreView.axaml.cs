using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using LocalCashbook.App.ViewModels;

namespace LocalCashbook.App.Views;

/// <summary>Enter goes from the chosen backup to its password, and restores it after that.</summary>
public sealed partial class RestoreView : UserControl
{
    public RestoreView()
    {
        InitializeComponent();
        RowsList.AddHandler(KeyDownEvent, OnListKeyDown, RoutingStrategies.Tunnel);
    }

    protected override async void OnLoaded(RoutedEventArgs e)
    {
        base.OnLoaded(e);
        if (DataContext is RestoreViewModel { Rows.Count: 0 } viewModel)
        {
            viewModel.FocusRequested += OnFocusRequested;
            await viewModel.LoadAsync();
        }
    }

    private void OnListKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            SecretBox.Focus(NavigationMethod.Tab);
            e.Handled = true;
        }
    }

    // The list only accepts the focus after its lines have been drawn.
    private void OnFocusRequested(object? sender, RestoreField field) => Dispatcher.UIThread.Post(() =>
    {
        switch (field)
        {
            case RestoreField.Secret:
                SecretBox.Focus(NavigationMethod.Tab);
                SecretBox.SelectAll();
                break;
            case RestoreField.Backup when RowsList.SelectedItem is { } selected:
                RowsList.ContainerFromItem(selected)?.Focus(NavigationMethod.Tab);
                break;
            default:
                ChooseButton.Focus(NavigationMethod.Tab);
                break;
        }
    });
}
