using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using LocalCashbook.App.ViewModels;

namespace LocalCashbook.App.Views;

/// <summary>Enter works its way down the yellow column. After the last amount, it reaches the button.</summary>
public sealed partial class ReconcileView : UserControl
{
    public ReconcileView()
    {
        InitializeComponent();
        LinesControl.AddHandler(KeyDownEvent, OnKeyDown);
    }

    private IEnumerable<TextBox> Boxes => LinesControl.GetVisualDescendants().OfType<TextBox>();

    protected override void OnLoaded(RoutedEventArgs e)
    {
        base.OnLoaded(e);
        Boxes.FirstOrDefault()?.Focus(NavigationMethod.Tab);
        if (DataContext is ReconcileViewModel viewModel)
        {
            viewModel.FocusRequested += (_, line) => Boxes.First(box => box.DataContext == line).Focus(NavigationMethod.Tab);
        }
    }

    private static void OnInputLostFocus(object? sender, RoutedEventArgs e)
    {
        if (sender is Control { DataContext: ReconcileLineViewModel line })
        {
            line.Tidy();
        }
    }

    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && Boxes.SkipWhile(box => box != e.Source).Skip(1).FirstOrDefault() is { } next)
        {
            next.Focus(NavigationMethod.Tab);
            e.Handled = true;
        }
    }
}
