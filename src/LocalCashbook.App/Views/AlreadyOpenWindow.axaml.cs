using Avalonia.Controls;
using Avalonia.Interactivity;

namespace LocalCashbook.App.Views;

public sealed partial class AlreadyOpenWindow : Window
{
    public AlreadyOpenWindow() => InitializeComponent();

    private void OnClose(object? sender, RoutedEventArgs e) => Close();
}
