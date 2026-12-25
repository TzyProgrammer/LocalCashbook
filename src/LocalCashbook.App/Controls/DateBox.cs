using System.Windows.Input;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using LocalCashbook.App.Views;

namespace LocalCashbook.App.Controls;

/// <summary>
/// A text box for a date. Typing one is the fastest, and a click opens a calendar below it. The Down key does that too,
/// and takes the keyboard along.
/// </summary>
public sealed class DateBox : TextBox
{
    /// <summary>The day that is written in the box, as far as it can be read.</summary>
    public static readonly StyledProperty<DateOnly?> DateProperty = AvaloniaProperty.Register<DateBox, DateOnly?>(nameof(Date));

    /// <summary>Today, because nothing here is about the future.</summary>
    public static readonly StyledProperty<DateOnly> LatestProperty = AvaloniaProperty.Register<DateBox, DateOnly>(nameof(Latest));

    /// <summary>Gets the day that was chosen in the calendar.</summary>
    public static readonly StyledProperty<ICommand?> PickCommandProperty = AvaloniaProperty.Register<DateBox, ICommand?>(nameof(PickCommand));

    private readonly Icon _icon = new() { Classes = { "field" }, Data = Icons.Calendar };
    private readonly CalendarView _calendar = new();
    private readonly Popup _popup;

    static DateBox() => DateProperty.Changed.AddClassHandler<DateBox>((box, _) => box.ShowDate());

    public DateBox()
    {
        InnerRightContent = _icon;
        AutomationProperties.SetHelpText(this, CalendarStrings.Open);
        _popup = new Popup
        {
            Child = new Border { Classes = { "suggestions", "calendar" }, Child = _calendar },
            PlacementTarget = this,
            Placement = PlacementMode.BottomEdgeAlignedLeft,
            VerticalOffset = 4,
            ShouldUseOverlayLayer = true,
            IsLightDismissEnabled = true,
            OverlayDismissEventPassThrough = true,
            OverlayInputPassThroughElement = this,
        };
        LogicalChildren.Add(_popup);
        VisualChildren.Add(_popup);
        _calendar.Picked += OnPicked;
        _calendar.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape)
            {
                e.Handled = true;
                Close();
            }
        };
    }

    public DateOnly? Date
    {
        get => GetValue(DateProperty);
        set => SetValue(DateProperty, value);
    }

    public DateOnly Latest
    {
        get => GetValue(LatestProperty);
        set => SetValue(LatestProperty, value);
    }

    public ICommand? PickCommand
    {
        get => GetValue(PickCommandProperty);
        set => SetValue(PickCommandProperty, value);
    }

    public bool IsOpen => _popup.IsOpen;

    protected override Type StyleKeyOverride => typeof(TextBox);

    /// <summary>Closes the calendar, and takes the keyboard back when that was in it.</summary>
    public void Close()
    {
        var hadKeyboard = _calendar.IsKeyboardFocusWithin;
        _popup.Close();
        if (hadKeyboard)
        {
            Focus(NavigationMethod.Tab);
        }
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnPointerPressed(e);
        if (!e.Properties.IsLeftButtonPressed)
        {
            return;
        }

        if (!IsOpen)
        {
            Open();
        }
        else if (_icon.IsUnder(e))
        {
            Close();
        }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        if (e.Key is Key.Down or Key.F4 && e.Source == this)
        {
            e.Handled = true;
            Open();
            _calendar.FocusSelected();
            return;
        }

        if (e.Key == Key.Escape && IsOpen)
        {
            e.Handled = true;
            Close();
            return;
        }

        base.OnKeyDown(e);
    }

    protected override void OnLostFocus(FocusChangedEventArgs e)
    {
        base.OnLostFocus(e);
        if (!_calendar.IsKeyboardFocusWithin)
        {
            _popup.Close();
        }
    }

    private void Open()
    {
        ShowDate();
        _popup.Open();
    }

    // While somebody is typing, the calendar shows how the text is read.
    private void ShowDate() => _calendar.Show(Date ?? Latest, Latest);

    private void OnPicked(object? sender, DateOnly date)
    {
        Close();
        if (PickCommand?.CanExecute(date) == true)
        {
            PickCommand.Execute(date);
        }
    }
}
