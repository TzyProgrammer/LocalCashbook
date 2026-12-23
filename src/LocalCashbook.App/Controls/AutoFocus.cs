using Avalonia;
using Avalonia.Controls;

namespace LocalCashbook.App.Controls;

/// <summary>Moves the keyboard focus to a control as soon as its screen appears.</summary>
public static class AutoFocus
{
    public static readonly AttachedProperty<bool> IsEnabledProperty =
        AvaloniaProperty.RegisterAttached<Control, bool>("IsEnabled", typeof(AutoFocus));

    static AutoFocus() => IsEnabledProperty.Changed.AddClassHandler<Control>((control, change) =>
    {
        if (change.GetNewValue<bool>())
        {
            control.Loaded += (_, _) => control.Focus();
        }
    });

    public static bool GetIsEnabled(Control control) => control.GetValue(IsEnabledProperty);

    public static void SetIsEnabled(Control control, bool value) => control.SetValue(IsEnabledProperty, value);
}
