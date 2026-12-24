using System.ComponentModel;
using Avalonia.Controls;
using Avalonia.Interactivity;
using LocalCashbook.App.ViewModels;

namespace LocalCashbook.App.Views;

public sealed partial class ReportsView : UserControl
{
    public ReportsView() => InitializeComponent();

    protected override async void OnLoaded(RoutedEventArgs e)
    {
        base.OnLoaded(e);
        if (DataContext is ReportsViewModel viewModel)
        {
            viewModel.PropertyChanged += OnViewModelChanged;
            await viewModel.LoadAsync();
        }
    }

    protected override void OnUnloaded(RoutedEventArgs e)
    {
        base.OnUnloaded(e);
        if (DataContext is ReportsViewModel viewModel)
        {
            viewModel.PropertyChanged -= OnViewModelChanged;
        }
    }

    // Another report starts at the top again.
    private void OnViewModelChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(ReportsViewModel.Preview) or nameof(ReportsViewModel.IsWord))
        {
            PreviewScroller.ScrollToHome();
        }
    }
}
