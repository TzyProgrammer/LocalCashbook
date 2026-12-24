using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;

namespace LocalCashbook.App.Controls;

/// <summary>
/// Selects everything in a text box on the first click. Meant for dates and amounts, where a new one nearly always
/// replaces the old one.
/// </summary>
public static class SelectOnClick
{
    public static readonly AttachedProperty<bool> IsEnabledProperty =
        AvaloniaProperty.RegisterAttached<TextBox, bool>("IsEnabled", typeof(SelectOnClick));

    static SelectOnClick() => IsEnabledProperty.Changed.AddClassHandler<TextBox>((box, change) =>
    {
        if (change.GetNewValue<bool>())
        {
            Attach(box);
        }
    });

    public static bool GetIsEnabled(TextBox box) => box.GetValue(IsEnabledProperty);

    public static void SetIsEnabled(TextBox box, bool value) => box.SetValue(IsEnabledProperty, value);

    private static void Attach(TextBox box)
    {
        var isFirst = false;
        box.GotFocus += (_, e) => isFirst = e.NavigationMethod == NavigationMethod.Pointer;
        box.AddHandler(InputElement.PointerReleasedEvent, SelectAll, handledEventsToo: true);

        void SelectAll(object? sender, PointerReleasedEventArgs e)
        {
            // Not after dragging, because then the selection was made on purpose.
            if (isFirst && box.SelectionStart == box.SelectionEnd)
            {
                box.SelectAll();
            }

            isFirst = false;
        }
    }
}
