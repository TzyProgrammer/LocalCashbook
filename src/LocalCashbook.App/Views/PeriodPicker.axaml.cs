using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using LocalCashbook.App.ViewModels;

namespace LocalCashbook.App.Views;

/// <summary>A month, a year, or two dates. The dates are used after the last Enter, or after leaving both fields.</summary>
public sealed partial class PeriodPicker : UserControl
{
    public PeriodPicker()
    {
        InitializeComponent();
        RangeBoxes.AddHandler(KeyDownEvent, OnKeyDown, RoutingStrategies.Tunnel);
        RangeBoxes.AddHandler(LostFocusEvent, OnLostFocus);
    }

    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        // In the calendar, Enter chooses a day.
        if (e.Key != Key.Enter || e.Source is not TextBox)
        {
            return;
        }

        e.Handled = true;
        if (FromBox.IsFocused)
        {
            ToBox.Focus(NavigationMethod.Tab);
        }
        else
        {
            Apply();
        }
    }

    // On the way from one field to the other, the dates may not fit together yet.
    private void OnLostFocus(object? sender, RoutedEventArgs e) => Dispatcher.UIThread.Post(() =>
    {
        if (!RangeBoxes.IsKeyboardFocusWithin && !FromBox.IsOpen && !ToBox.IsOpen)
        {
            Apply();
        }
    });

    private void Apply()
    {
        if (DataContext is PeriodViewModel { IsRange: true } period)
        {
            period.ApplyRangeCommand.Execute(null);
        }
    }
}
