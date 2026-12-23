using Avalonia.Controls;
using Avalonia.Input;
using LocalCashbook.App.ViewModels;
using LocalCashbook.Core.Rules;

namespace LocalCashbook.App.Views;

public sealed partial class PasswordStepView : UserControl
{
    public PasswordStepView()
    {
        InitializeComponent();
        PasswordBox.KeyDown += OnPasswordKeyDown;
    }

    // Enter moves on to the second field instead of complaining that it is still empty.
    private void OnPasswordKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter
            && DataContext is PasswordStepViewModel { Repeat.Length: 0 } step
            && PasswordRules.IsLongEnough(step.Password))
        {
            RepeatBox.Focus();
            e.Handled = true;
        }
    }
}
