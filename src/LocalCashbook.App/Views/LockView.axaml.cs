using System.ComponentModel;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using LocalCashbook.App.ViewModels;
using LocalCashbook.Core.Rules;

namespace LocalCashbook.App.Views;

public sealed partial class LockView : UserControl
{
    public LockView()
    {
        InitializeComponent();
        NewPasswordBox.KeyDown += OnNewPasswordKeyDown;
    }

    private TextBox CurrentBox => (DataContext as LockViewModel)?.Mode switch
    {
        LockMode.RecoveryKey => RecoveryKeyBox,
        LockMode.NewPassword => NewPasswordBox,
        _ => PasswordBox,
    };

    protected override void OnLoaded(RoutedEventArgs e)
    {
        base.OnLoaded(e);
        if (DataContext is LockViewModel viewModel)
        {
            viewModel.PropertyChanged += OnViewModelChanged;
            viewModel.SecretRejected += OnSecretRejected;
        }

        PasswordBox.Focus();
    }

    protected override void OnUnloaded(RoutedEventArgs e)
    {
        base.OnUnloaded(e);
        if (DataContext is LockViewModel viewModel)
        {
            viewModel.PropertyChanged -= OnViewModelChanged;
            viewModel.SecretRejected -= OnSecretRejected;
        }
    }

    // The field for the new mode only accepts the focus after it has become visible.
    private void OnViewModelChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(LockViewModel.Mode))
        {
            Dispatcher.UIThread.Post(() => CurrentBox.Focus());
        }
    }

    // Selecting the rejected text means the next key press replaces it.
    private void OnSecretRejected(object? sender, EventArgs e)
    {
        CurrentBox.Focus();
        CurrentBox.SelectAll();
    }

    private void OnNewPasswordKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter
            && DataContext is LockViewModel { RepeatPassword.Length: 0 } viewModel
            && PasswordRules.IsLongEnough(viewModel.NewPassword))
        {
            RepeatPasswordBox.Focus();
            e.Handled = true;
        }
    }
}
