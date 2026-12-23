using Avalonia.Controls;
using Avalonia.Interactivity;
using LocalCashbook.App.ViewModels;

namespace LocalCashbook.App.Views;

public sealed partial class LedgerView : UserControl
{
    public LedgerView() => InitializeComponent();

    protected override async void OnLoaded(RoutedEventArgs e)
    {
        base.OnLoaded(e);
        if (DataContext is LedgerViewModel viewModel)
        {
            await viewModel.LoadAsync();
        }
    }
}
