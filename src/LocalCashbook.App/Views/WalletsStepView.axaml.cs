using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using LocalCashbook.App.ViewModels;

namespace LocalCashbook.App.Views;

/// <summary>Enter works its way through the table. Only after the last amount does it reach the button below.</summary>
public sealed partial class WalletsStepView : UserControl
{
    public WalletsStepView() => InitializeComponent();

    private IEnumerable<TextBox> BalanceBoxes =>
        RowsControl.GetVisualDescendants().OfType<TextBox>().Where(box => box.Classes.Contains("row"));

    protected override void OnLoaded(RoutedEventArgs e)
    {
        base.OnLoaded(e);
        BalanceBoxes.First().Focus();
    }

    private static void MoveTo(TextBox? box, KeyEventArgs e)
    {
        if (box is not null)
        {
            box.Focus();
            box.SelectAll();
            e.Handled = true;
        }
    }

    private void OnNameKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && sender is TextBox name)
        {
            MoveTo(BalanceBoxes.First(box => box.DataContext == name.DataContext), e);
        }
    }

    private void OnBalanceKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            MoveTo(BalanceBoxes.SkipWhile(box => box != sender).Skip(1).FirstOrDefault(), e);
        }
    }

    private void OnBalanceLostFocus(object? sender, RoutedEventArgs e)
    {
        if (sender is Control { DataContext: WalletRowViewModel row })
        {
            row.TidyBalance();
        }
    }
}
