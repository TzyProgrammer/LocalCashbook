using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using LocalCashbook.App.ViewModels;

namespace LocalCashbook.App.Views;

/// <summary>Enter goes to the next field as long as that one is empty, and saves after the last one.</summary>
public sealed partial class ChangePasswordView : UserControl
{
    public ChangePasswordView()
    {
        InitializeComponent();
        AddHandler(KeyDownEvent, OnKeyDown);
    }

    private TextBox[] Boxes => [CurrentBox, NewBox, RepeatBox];

    protected override void OnLoaded(RoutedEventArgs e)
    {
        base.OnLoaded(e);
        CurrentBox.Focus();
        if (DataContext is ChangePasswordViewModel viewModel)
        {
            viewModel.Rejected += (_, field) => Select(Boxes[(int)field]);
        }
    }

    // Selecting the rejected text means the next key press replaces it.
    private static void Select(TextBox box)
    {
        box.Focus(NavigationMethod.Tab);
        box.SelectAll();
    }

    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter
            && e.Source is TextBox { Text.Length: > 0 } box
            && Boxes.SkipWhile(other => other != box).Skip(1).FirstOrDefault() is { Text: null or "" } next)
        {
            next.Focus(NavigationMethod.Tab);
            e.Handled = true;
        }
    }
}
