using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using LocalCashbook.App.ViewModels;

namespace LocalCashbook.App.Views;

public sealed partial class RenewRecoveryKeyView : UserControl
{
    public RenewRecoveryKeyView()
    {
        InitializeComponent();
        KeyView.AddHandler(KeyDownEvent, OnKeyDown);
    }

    protected override void OnLoaded(RoutedEventArgs e)
    {
        base.OnLoaded(e);
        if (DataContext is RenewRecoveryKeyViewModel viewModel)
        {
            viewModel.Rejected += (_, field) => Select(field == RecoveryKeyField.Password ? PasswordBox : KeyView.GetVisualDescendants().OfType<TextBox>().Single());
        }
    }

    private static void Select(TextBox box)
    {
        box.Focus(NavigationMethod.Tab);
        box.SelectAll();
    }

    // Enter goes from the last group to the password instead of complaining that it is still empty.
    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && e.Source is TextBox && DataContext is RenewRecoveryKeyViewModel { Password.Length: 0, Key.IsWrittenDown: true })
        {
            PasswordBox.Focus(NavigationMethod.Tab);
            e.Handled = true;
        }
    }
}
