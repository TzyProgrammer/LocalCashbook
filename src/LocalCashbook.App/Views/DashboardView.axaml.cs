using Avalonia.Controls;
using Avalonia.Interactivity;
using LocalCashbook.App.ViewModels;

namespace LocalCashbook.App.Views;

public sealed partial class DashboardView : UserControl
{
    public DashboardView() => InitializeComponent();

    protected override async void OnLoaded(RoutedEventArgs e)
    {
        base.OnLoaded(e);
        if (DataContext is DashboardViewModel viewModel)
        {
            await viewModel.LoadAsync();
        }
    }
}
