using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.VisualTree;
using LocalCashbook.App.Controls;
using LocalCashbook.App.ViewModels;
using LocalCashbook.App.Views;
using LocalCashbook.Core.Contracts;
using static LocalCashbook.App.Tests.LedgerSteps;

namespace LocalCashbook.App.Tests;

/// <summary>Dates and categories can be typed, but also chosen from a calendar and a list.</summary>
public class ChoosingTests
{
    private static readonly DateOnly Thursday = new(2027, 3, 18);

    [AvaloniaFact]
    public async Task A_day_is_chosen_in_the_calendar_with_the_mouse()
    {
        using var app = await RunningApp.StartUnlockedAsync(today: Thursday);
        var box = app.Find<DateBox>("Tanggal");
        app.Click(box);
        Assert.True(box.IsOpen);
        Assert.Equal((true, "Kam 18"), (box.IsFocused, box.SelectedText));
        Assert.Contains("Maret 2027", TextsInCalendar(app));
        Assert.Equal(["Sen", "Sel", "Rab", "Kam", "Jum", "Sab", "Min", "1", "2"], TextsInCalendar(app).SkipWhile(text => text != "Sen").Take(9));
        app.Photograph("10-kalender");

        // Tomorrow has not happened yet.
        Assert.False(app.Find<Button>("Jumat, 19 Maret").IsEnabled);
        app.Click(app.Find<Button>("Jumat, 5 Maret"));
        Assert.Equal((false, "Jum 5", "Kategori"), (box.IsOpen, app.Page.Draft.DateInput, app.FocusedName));

        // The buttons for the month are inside the calendar.
        app.Click(box);
        app.Click(CalendarOf(app).FindControl<Button>("PreviousButton")!);
        Assert.Contains("Februari 2027", TextsInCalendar(app));
        app.Click(app.Find<Button>("Minggu, 28 Februari"));
        Assert.Equal("28 Feb 27", app.Page.Draft.DateInput);

        // A click on the sign closes the calendar again, and so does one anywhere else, which also does its own work.
        app.Click(box);
        app.Click(box, new Point(box.Bounds.Width - 8, box.Bounds.Height / 2));
        Assert.False(box.IsOpen);
        app.Click(box);
        app.Click(app.Find<TextBox>("Catatan"));
        Assert.Equal((false, "Catatan"), (box.IsOpen, app.FocusedName));
    }

    [AvaloniaFact]
    public async Task A_day_is_chosen_in_the_calendar_with_the_keyboard()
    {
        using var app = await RunningApp.StartUnlockedAsync(today: Thursday);
        var box = app.Find<DateBox>("Tanggal");
        box.Focus();
        app.Press(Key.Down);
        Assert.Equal((true, "Kamis, 18 Maret"), (box.IsOpen, app.FocusedName));

        // The arrow keys also go to another month, but never into the future.
        app.Press(Key.Right);
        Assert.Equal("Kamis, 18 Maret", app.FocusedName);
        app.Press(Key.Up);
        app.Press(Key.Up);
        app.Press(Key.Up);
        app.Press(Key.Left);
        Assert.Equal("Rabu, 24 Februari", app.FocusedName);
        app.Press(Key.PageUp);
        Assert.Equal("Minggu, 24 Januari", app.FocusedName);
        app.Press(Key.Home);
        Assert.Equal("Jumat, 1 Januari", app.FocusedName);
        app.Press(Key.End);
        Assert.Equal("Minggu, 31 Januari", app.FocusedName);

        // Escape only closes the calendar, and keeps the date.
        app.Press(Key.Escape);
        Assert.Equal((false, "Tanggal", "Kam 18"), (box.IsOpen, app.FocusedName, app.Page.Draft.DateInput));

        app.Press(Key.Down);
        app.Press(Key.PageUp);
        app.Press(Key.Enter);
        Assert.Equal((false, "Kategori", "18 Feb 27"), (box.IsOpen, app.FocusedName, app.Page.Draft.DateInput));

        // Today is one of the stops for Tab.
        box.Focus();
        app.Press(Key.Down);
        for (var i = 0; i < 4 && app.FocusedName != "Hari ini"; i++)
        {
            app.Press(Key.Tab);
        }

        app.Press(Key.Enter);
        Assert.Equal("Kam 18", app.Page.Draft.DateInput);
    }

    /// <summary>Two years, so with months that start on every day of the week, and with a leap day.</summary>
    [AvaloniaFact]
    public async Task Every_date_is_below_its_own_day_of_the_week()
    {
        using var app = await RunningApp.StartUnlockedAsync(today: new DateOnly(2028, 12, 31));
        app.Click(app.Find<DateBox>("Tanggal"));
        var calendar = CalendarOf(app);
        string[] weekdays = ["Min", "Sen", "Sel", "Rab", "Kam", "Jum", "Sab"];
        for (var month = new DateOnly(2028, 12, 1); month.Year > 2026; month = month.AddMonths(-1))
        {
            var headers = calendar.GetVisualDescendants().OfType<TextBlock>().Where(text => text.Classes.Contains("weekday")).ToDictionary(text => text.Text!, PlaceOf);
            var days = calendar.GetVisualDescendants().OfType<Button>().Where(button => button.Classes.Contains("day") && button.IsVisible).ToList();
            Assert.Equal(DateTime.DaysInMonth(month.Year, month.Month), days.Count);
            var last = default(Point);
            foreach (var (i, button) in days.Index())
            {
                var place = PlaceOf(button);
                Assert.Equal($"{i + 1}", button.Content);
                Assert.Equal(headers[weekdays[(int)month.AddDays(i).DayOfWeek]].X, place.X, 1.0);
                Assert.True(i == 0 || (place.Y, place.X).CompareTo((last.Y, last.X)) > 0, $"{i + 1} {month:MMMM yyyy} is not after the day before.");
                last = place;
            }

            app.Click(calendar.FindControl<Button>("PreviousButton")!);
        }

        Point PlaceOf(Control control) => control.TranslatePoint(new Rect(control.Bounds.Size).Center, calendar)!.Value;
    }

    [AvaloniaFact]
    public async Task The_calendar_follows_what_is_typed()
    {
        using var app = await RunningApp.StartUnlockedAsync(today: Thursday);
        app.Click(app.Find<DateBox>("Tanggal"));
        app.Type("24/12");
        Assert.Contains("Desember 2026", TextsInCalendar(app));
        Assert.Contains("selected", app.Find<Button>("Kamis, 24 Desember").Classes);
        app.Press(Key.Enter);
        Assert.Equal((false, "Kategori", "24 Des 26"), (app.Find<DateBox>("Tanggal").IsOpen, app.FocusedName, app.Page.Draft.DateInput));
    }

    [AvaloniaFact]
    public async Task The_date_of_an_old_transaction_is_changed_with_two_clicks_and_enter()
    {
        using var app = await RunningApp.StartUnlockedAsync(today: Thursday);
        await RecordAsync(app, 5, "Makan", "Bakso", wallet: 3, 20_000);
        app.Page.SelectedRow = app.Page.Rows[0];
        app.Page.EditCommand.Execute(null);
        app.Update();
        app.Click(app.Find<DateBox>("Tanggal"));
        app.Click(app.Find<Button>("Selasa, 9 Maret"));
        Assert.Equal("Nominal keluar", app.FocusedName);
        await SaveAsync(app);
        Assert.Equal(new DateOnly(2027, 3, 9), app.Page.Rows.Single().Entry.Date);
    }

    [AvaloniaFact]
    public async Task The_category_opens_like_the_list_of_wallets()
    {
        using var app = await RunningApp.StartUnlockedAsync(today: Thursday);
        var box = app.Find<TextBox>("Kategori");
        app.Click(box);
        var list = app.Find<ListBox>("Daftar kategori");

        // Everything that can be chosen, first for expenses, and then for income. What the application fills in itself is not there.
        Assert.Equal(
            ["Makan", "Transportasi", "Tempat tinggal", "Tagihan dan internet", "Belanja", "Kesehatan", "Pendidikan", "Hiburan", "Sosial", "Lainnya", "Gaji", "Proyek lepas", "Hadiah"],
            app.Page.Draft.Suggestions.Select(choice => choice.Name));
        Assert.Equal(["Gaji", "Proyek lepas", "Hadiah"], app.Page.Draft.Suggestions.Where(choice => choice.IsIncome).Select(choice => choice.Name));
        app.Photograph("10-kategori");
        app.Click(list.ContainerFromIndex(4)!);
        Assert.Equal(("Belanja", "Catatan", false), (app.Page.Draft.CategoryInput, app.FocusedName, app.Page.Draft.IsChoosing));

        // With a name in the field, the list still has everything, and starts at that name.
        app.Click(box);
        Assert.Equal((13, 4), (app.Page.Draft.Suggestions.Count, app.Page.Draft.SuggestionIndex));
        app.Press(Key.Down);
        app.Press(Key.Enter);
        Assert.Equal(("Kesehatan", "Catatan"), (app.Page.Draft.CategoryInput, app.FocusedName));

        // The last ones only come into view with the arrow keys, and typing still makes the list shorter.
        app.Click(box);
        app.Press(Key.Up);
        app.Press(Key.Up);
        app.Press(Key.Up);
        app.Press(Key.Up);
        app.Press(Key.Up);
        app.Press(Key.Up);
        Assert.Equal("Hadiah", app.Page.Draft.Suggestions[app.Page.Draft.SuggestionIndex].Name);
        Assert.True(list.ContainerFromIndex(12)!.TranslatePoint(new(0, 36), list)!.Value.Y <= list.Bounds.Height + 1);
        app.Type("ga");
        Assert.Equal(["Gaji", "Tempat tinggal"], app.Page.Draft.Suggestions.Select(choice => choice.Name).Take(2));

        // A click on the arrow closes it, and so does one next to it.
        app.Click(box, new Point(box.Bounds.Width - 8, box.Bounds.Height / 2));
        Assert.Equal((false, "ga"), (app.Page.Draft.IsChoosing, app.Page.Draft.CategoryInput));
        app.Click(box);
        Assert.True(app.Page.Draft.IsChoosing);
        app.Click(app.Find<TextBox>("Catatan"));
        Assert.Equal((false, "Gaji"), (app.Page.Draft.IsChoosing, app.Page.Draft.CategoryInput));
    }

    [AvaloniaFact]
    public async Task A_range_is_chosen_in_the_calendar_too()
    {
        using var app = await RunningApp.StartUnlockedAsync(today: Thursday);
        await RecordAsync(app, 5, "Makan", "Bakso", wallet: 3, 20_000);
        app.Open("Dashboard");
        var page = Assert.IsType<DashboardViewModel>(app.ViewModel.Shell!.Current.Content);
        await app.WaitForAsync(() => page.Content is not null);
        page.Period.Mode = PeriodMode.Choices[2];
        app.Update();

        app.Click(app.Find<DateBox>("Dari tanggal"));
        app.Photograph("10-kalender-rentang");
        app.Click(app.Find<Button>("Jumat, 5 Maret"));
        Assert.Equal(new Period(new(2027, 3, 5), Thursday), page.Period.Current);

        // The end moves along with a beginning that is later, and the other way around.
        app.Click(app.Find<DateBox>("Sampai tanggal"));
        app.Click(app.Find<Button>("Selasa, 2 Maret"));
        Assert.Equal((new Period(new(2027, 3, 2), new(2027, 3, 2)), null), (page.Period.Current, page.Period.Problem));

        // Enter chooses in the calendar, and does not go to the other field.
        app.Find<DateBox>("Dari tanggal").Focus();
        app.Press(Key.Down);
        app.Press(Key.Left);
        app.Press(Key.Enter);
        Assert.Equal(new Period(new(2027, 3, 1), new(2027, 3, 2)), page.Period.Current);
    }

    private static CalendarView CalendarOf(RunningApp app) =>
        Assert.Single(app.Window.GetVisualDescendants().OfType<CalendarView>(), calendar => calendar.IsEffectivelyVisible);

    private static IEnumerable<string> TextsInCalendar(RunningApp app) => RunningApp.TextsIn(CalendarOf(app));
}
