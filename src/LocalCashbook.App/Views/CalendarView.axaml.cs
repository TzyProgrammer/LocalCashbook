using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using LocalCashbook.Core.Contracts;
using LocalCashbook.Core.Rules;

namespace LocalCashbook.App.Views;

/// <summary>
/// A calendar in the words of this application. The arrow keys go from day to day, also into another month, Page Up and
/// Page Down go from month to month, and Enter chooses. Days that are still to come cannot be chosen.
/// </summary>
public sealed partial class CalendarView : UserControl
{
    private const int DaysInWeek = 7;
    private const int Weeks = 6;

    // Every button keeps its place, also when the ones before it are for another month and cannot be seen.
    private readonly Button[] _buttons =
    [
        .. Enumerable.Range(0, Weeks * DaysInWeek).Select(i => new Button { Classes = { "day" }, [Grid.RowProperty] = i / DaysInWeek, [Grid.ColumnProperty] = i % DaysInWeek }),
    ];

    private DateOnly _month;
    private DateOnly _selected;
    private DateOnly _latest;

    public CalendarView()
    {
        InitializeComponent();
        for (var i = 0; i < DaysInWeek; i++)
        {
            Weekdays.Children.Add(new TextBlock { Classes = { "weekday" }, Text = DateText.ShortDay((DayOfWeek)((i + 1) % DaysInWeek)), [Grid.ColumnProperty] = i });
        }

        foreach (var button in _buttons)
        {
            button.Click += (_, _) => Picked?.Invoke(this, DayOf(button));
        }

        Days.Children.AddRange(_buttons);
        Days.KeyDown += OnDaysKeyDown;
        PreviousButton.Click += (_, _) => Show(_month.AddMonths(-1));
        NextButton.Click += (_, _) => Show(_month.AddMonths(1));
        TodayButton.Click += (_, _) => Picked?.Invoke(this, _latest);
    }

    public event EventHandler<DateOnly>? Picked;

    /// <param name="selected">The day that is chosen at the moment.</param>
    /// <param name="latest">Today.</param>
    public void Show(DateOnly selected, DateOnly latest)
    {
        (_selected, _latest) = (selected < latest ? selected : latest, latest);
        Show(_selected);
    }

    public void FocusSelected() => Focus(_selected);

    private static DateOnly DayOf(Button button) => (DateOnly)button.Tag!;

    /// <summary>Shows the month that a day is in. The buttons for other months stay empty, so nobody chooses one by accident.</summary>
    private void Show(DateOnly day)
    {
        _month = Period.MonthOf(day).From;
        Title.Text = DateText.Month(_month);
        NextButton.Classes.Set("end", _month.AddMonths(1) > _latest);

        var first = _month.AddDays(-(((int)_month.DayOfWeek + DaysInWeek - 1) % DaysInWeek));
        foreach (var (button, i) in _buttons.Select((button, i) => (button, i)))
        {
            var date = first.AddDays(i);
            var isInMonth = date.Month == _month.Month;
            button.Tag = date;
            button.Content = isInMonth ? DateText.DayNumber(date) : null;
            button.IsVisible = isInMonth;
            button.IsEnabled = date <= _latest;
            button.Classes.Set("selected", date == _selected);
            button.Classes.Set("today", date == _latest);
            AutomationProperties.SetName(button, DateText.DayAndMonth(date));
        }

        // Tab only stops at one of the days, and the arrow keys do the rest.
        var stop = _buttons.LastOrDefault(button => button is { IsVisible: true, IsEnabled: true } && DayOf(button) <= _selected)
            ?? _buttons.First(button => button.IsVisible);
        foreach (var button in _buttons)
        {
            button.IsTabStop = button == stop;
        }
    }

    private void Focus(DateOnly day)
    {
        day = day > _latest ? _latest : day;
        if (Period.MonthOf(day).From != _month)
        {
            Show(day);
        }

        // A button that was hidden a moment ago only accepts the focus after it has become visible.
        UpdateLayout();
        var button = _buttons.Single(button => DayOf(button) == day);
        foreach (var other in _buttons)
        {
            other.IsTabStop = other == button;
        }

        button.Focus(NavigationMethod.Directional);
    }

    private void OnDaysKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Source is not Button { Tag: DateOnly day })
        {
            return;
        }

        DateOnly? next = e.Key switch
        {
            Key.Left => day.AddDays(-1),
            Key.Right => day.AddDays(1),
            Key.Up => day.AddDays(-DaysInWeek),
            Key.Down => day.AddDays(DaysInWeek),
            Key.PageUp => day.AddMonths(-1),
            Key.PageDown => day.AddMonths(1),
            Key.Home => _month,
            Key.End => Period.MonthOf(_month).To,
            _ => null,
        };
        if (next is { } date)
        {
            e.Handled = true;
            Focus(date);
        }
    }
}
