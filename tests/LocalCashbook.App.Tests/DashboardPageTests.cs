using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.VisualTree;
using LocalCashbook.App.Charts;
using LocalCashbook.App.Controls;
using LocalCashbook.App.ViewModels;
using LocalCashbook.Core.Contracts;
using LocalCashbook.Core.Rules;
using LocalCashbook.Core.Storage;
using static LocalCashbook.App.Tests.LedgerSteps;
using static LocalCashbook.App.Tests.ThemeTests;

namespace LocalCashbook.App.Tests;

public class DashboardPageTests
{
    /// <summary>The example in the requirements: opening balances of 2.200.000 and six transactions in the first week.</summary>
    [AvaloniaFact]
    public async Task The_worked_example_of_the_requirements_is_right()
    {
        using var app = await RunningApp.StartUnlockedAsync(today: new DateOnly(2027, 1, 6));
        await ChangeDateAsync(app, "1", "Jum 1");
        await WriteAsync(app, "gaji", "Gaji Januari", "5jt");
        await ChangeDateAsync(app, "2", "Sab 2");
        await TransferAsync(app, "300rb", "1rb");
        await ChangeDateAsync(app, "5", "Sel 5");
        await WriteAsync(app, "tempat", "Sewa kamar", "1,2jt");
        await ChangeDateAsync(app, "3", "Min 3");
        await WriteAsync(app, "makan", "Makan siang", "45rb", wallet: Key.Down);
        await ChangeDateAsync(app, "6", "Rab 6");
        await WriteAsync(app, "trans", "Bensin", "50rb", wallet: Key.Down);

        var dashboard = await OpenDashboardAsync(app);

        string[] figures = ["5.000.000", "1.296.000", "3.704.000", "74,1%", "216.000", "Saldo 5.904.000"];
        Assert.All(figures, figure => Assert.Contains(figure, app.VisibleTexts));
        Assert.Contains("Bank 5.499.000, E-wallet 255.000, Tunai 150.000", app.VisibleTexts);
        Assert.Contains("Belum ada catatan 1 sampai 6 Desember 2026 untuk dibandingkan.", app.VisibleTexts);
        Assert.Contains("Tertinggi Selasa, 5 Januari: Rp1.200.000", app.VisibleTexts);
        Assert.Equal(
            [("Tempat tinggal", "1.200.000", "92,6%"), ("Transportasi", "50.000", "3,9%"), ("Makan", "45.000", "3,5%"), ("Biaya admin", "1.000", "0,1%")],
            dashboard.Content!.Categories.Select(category => (category.Name, category.Amount, category.Note)));
        Assert.Equal(["Sewa kamar", "Bensin", "Makan siang", "Biaya transfer"], dashboard.Content.Largest.Select(one => one.Title));
        app.Photograph("5-dashboard");
    }

    [AvaloniaFact]
    public async Task A_month_a_year_or_two_dates_can_be_chosen_with_only_the_keyboard()
    {
        using var app = await StartAsync();
        await RecordAsync(app, new DateOnly(2026, 12, 28), "Makan", "Bakso", wallet: 3, 80_000);
        await RecordAsync(app, new DateOnly(2027, 2, 20), "Makan", "Soto", wallet: 3, 20_000);
        await RecordAsync(app, new DateOnly(2027, 3, 18), "Belanja", "Sabun", wallet: 3, 40_000);
        var dashboard = await OpenDashboardAsync(app);
        Assert.Equal(("Maret 2027", "40.000"), (dashboard.Period.Text, dashboard.Content!.Expense));

        app.Press(Key.Tab);
        Assert.Equal("Periode sebelumnya", app.FocusedName);
        app.Press(Key.Enter);
        await ExpectAsync(dashboard, app, "Februari 2027", "20.000");
        app.Press(Key.Tab);
        Assert.Equal("Periode berikutnya", app.FocusedName);
        app.Press(Key.Enter);
        await ExpectAsync(dashboard, app, "Maret 2027", "40.000");

        // The future has not happened yet, and the keyboard is still where it was.
        app.Press(Key.Enter);
        await ExpectAsync(dashboard, app, "Maret 2027", "40.000");
        Assert.Equal("Periode berikutnya", app.FocusedName);

        app.Press(Key.Tab);
        Assert.Equal("Periode", app.FocusedName);
        app.Press(Key.Down);
        await ExpectAsync(dashboard, app, "2027", "60.000");
        app.Press(Key.Down);
        app.Press(Key.Tab, RawInputModifiers.Shift);
        app.Press(Key.Tab, RawInputModifiers.Shift);
        Assert.Equal("Dari tanggal", app.FocusedName);
        Assert.Equal(("1 Jan 27", "18 Mar 27"), (dashboard.Period.FromInput, dashboard.Period.ToInput));
        app.Type("25/12/2026");
        app.Press(Key.Enter);
        Assert.Equal("Sampai tanggal", app.FocusedName);
        app.Type("20 feb");
        app.Press(Key.Enter);
        await app.WaitForAsync(() => dashboard.Content.Expense == "100.000");
        Assert.Equal(("25 Des 26", "20 Feb 27"), (dashboard.Period.FromInput, dashboard.Period.ToInput));
        Assert.Contains("100.000", app.VisibleTexts);
    }

    [AvaloniaFact]
    public async Task Dates_that_do_not_fit_are_explained()
    {
        using var app = await StartAsync();
        var dashboard = await OpenDashboardAsync(app);
        dashboard.Period.Mode = PeriodMode.Choices[2];
        app.Update();

        // Between the two fields, the new start may come after the old end. That is not a mistake yet.
        var (from, to) = (app.Find<TextBox>("Dari tanggal"), app.Find<TextBox>("Sampai tanggal"));
        await TypeAsync("20/2", "10/2", "Tanggal akhir 10 Feb 27 lebih awal dari tanggal awal 20 Feb 27.");
        await TypeAsync("31/2", "18/3", "Tanggal tidak terbaca. Tulis misalnya 18, 18/3, atau 18 Maret 2027.");
        await TypeAsync("19/3/2027", "20/3/2027", "19 Mar 27 belum terjadi, jadi belum ada yang bisa dihitung.");
        await TypeAsync("1/2", "10/2", problem: null);
        Assert.Equal(new Period(new DateOnly(2027, 2, 1), new DateOnly(2027, 2, 10)), dashboard.Period.Current);

        async Task TypeAsync(string first, string last, string? problem)
        {
            from.Focus(NavigationMethod.Tab);
            app.Type(first);
            var before = dashboard.Period.Problem;
            app.Press(Key.Tab);
            Assert.Equal((to, before), (app.Window.FocusManager!.GetFocusedElement(), dashboard.Period.Problem));
            app.Type(last);
            app.Press(Key.Tab);
            await app.WaitForAsync(() => dashboard.Period.Problem == problem);
            if (problem is not null)
            {
                Assert.Contains(problem, app.VisibleTexts);
            }
        }
    }

    [AvaloniaFact]
    public async Task A_period_without_expenses_says_so()
    {
        using var app = await StartAsync();
        await OpenDashboardAsync(app);
        app.Photograph("5-dashboard-kosong");

        Assert.Equal(3, app.VisibleTexts.Count(text => text == "Belum ada pengeluaran di periode ini."));
        Assert.Contains("Saldo 2.200.000", app.VisibleTexts);
        Assert.Contains("\u2013", app.VisibleTexts);
    }

    /// <summary>Good news is green and bad news is red, in the sentence as well as in the table.</summary>
    [AvaloniaFact]
    public async Task The_difference_with_the_month_before_has_the_colour_of_good_or_bad_news()
    {
        using var app = await StartAsync();
        await RecordAsync(app, new DateOnly(2027, 2, 1), "Gaji", "Gaji Februari", wallet: 1, 4_000_000, EntryType.Income);
        await RecordAsync(app, new DateOnly(2027, 2, 2), "Makan", "Bakso", wallet: 1, 100_000);
        await RecordAsync(app, new DateOnly(2027, 2, 3), "Transportasi", "Bensin", wallet: 1, 50_000);
        await RecordAsync(app, new DateOnly(2027, 2, 4), "Hiburan", "Bioskop", wallet: 1, 40_000);
        await RecordAsync(app, 1, "Gaji", "Gaji Maret", wallet: 1, 5_000_000, EntryType.Income);
        await RecordAsync(app, 2, "Makan", "Bakso", wallet: 1, 180_000);
        await RecordAsync(app, 3, "Transportasi", "Bensin", wallet: 1, 30_000);
        await RecordAsync(app, 4, "Hiburan", "Bioskop", wallet: 1, 40_000);
        await RecordAsync(app, 5, "Belanja", "Sabun", wallet: 1, 10_000);
        await OpenDashboardAsync(app);
        app.Photograph("5-dashboard-perubahan");

        var (green, red, muted) = (ColorOf("Green"), ColorOf("Red"), ColorOf("MutedInk"));
        var texts = app.Window.GetVisualDescendants().OfType<TextBlock>().Where(text => text.IsEffectivelyVisible).ToList();
        var sentence = texts.Single(text => Phrases.GetText(text) is not null).Inlines!.OfType<Run>().Select(run => (run.Text, Color: ColorOf(run.Foreground)));
        Assert.Equal([("naik 25,0%", green), ("naik 36,8%", red)], sentence.Where(run => run.Color == green || run.Color == red));
        Assert.All(
            ((string Text, Color Color)[])[("80.000 lebih", red), ("20.000 kurang", green), ("sama", muted), ("baru", muted)],
            change => Assert.Equal(change.Color, ColorOf(texts.Single(text => text.Text == change.Text).Foreground)));
    }

    [AvaloniaFact]
    public async Task A_full_month_fits_in_a_normal_window_without_scrolling()
    {
        using var app = await StartAsync();
        string[] categories = ["Makan", "Transportasi", "Tempat tinggal", "Tagihan dan internet", "Belanja", "Kesehatan", "Pendidikan", "Hiburan", "Sosial"];
        await RecordAsync(app, 1, "Gaji", "Gaji Maret", wallet: 1, 5_850_000, EntryType.Income);
        foreach (var (day, category) in categories.Index())
        {
            await RecordAsync(app, day + 1, category, string.Empty, wallet: 1 + (day % 3), 1_000 * (day + 100));
        }

        var dashboard = await OpenDashboardAsync(app);
        Assert.Equal((8, "2 kategori lain", 5), (dashboard.Content!.Categories.Count, dashboard.Content.Categories[^1].Name, dashboard.Content.Largest.Count));
        var page = app.Window.GetVisualDescendants().OfType<ScrollViewer>().Single(scroller => scroller.Classes.Contains("page"));
        Assert.True(page.Extent.Height <= page.Viewport.Height, $"{page.Extent.Height} does not fit in {page.Viewport.Height}.");
        app.Photograph("5-dashboard-penuh");
    }

    [AvaloniaTheory]
    [InlineData("1/3/2027", "31/3/2027", "Pengeluaran per hari", "1 5 10 15 18 20 25 31")]
    [InlineData("25/1/2027", "3/2/2027", "Pengeluaran per hari", "25 Jan 26 27 28 29 30 31 1 Feb 2 3")]
    [InlineData("1/1/2027", "31/12/2027", "Pengeluaran per minggu", "Jan Feb Mar Apr Mei Jun Jul Agu Sep Okt Nov Des")]
    [InlineData("1/1/2026", "18/3/2027", "Pengeluaran per bulan", "2026 Apr Jul Okt 2027")]
    [InlineData("1/7/2023", "18/3/2027", "Pengeluaran per bulan", "2023 2024 2025 2026 2027")]
    public async Task Any_period_is_cut_into_bars_with_names_at_regular_distances(string from, string to, string title, string labels)
    {
        using var app = await StartAsync();
        await RecordAsync(app, new DateOnly(2027, 1, 28), "Makan", "Bakso", wallet: 3, 80_000);
        await RecordAsync(app, new DateOnly(2027, 3, 5), "Tempat tinggal", "Sewa kamar", wallet: 1, 1_200_000);
        var period = new Period(DateOnly.ParseExact(from, "d/M/yyyy"), DateOnly.ParseExact(to, "d/M/yyyy"));
        var content = new DashboardContent(await new Insights(app.Vault, app.Time).GetDashboardAsync(period), app.Time.Today());

        Assert.Equal(title, content.Spending.Title);
        Assert.Equal(labels, string.Join(' ', content.Spending.Bars.Select(bar => bar.Label).Where(label => label.Length > 0)));
        Assert.Equal(content.Expense, AmountText.Format(content.Spending.Bars.Sum(bar => bar.Amount)));
        Assert.All(content.Spending.Bars.Where(bar => bar.Amount == 0), bar => Assert.Matches("tidak ada pengeluaran|belum terjadi", bar.Description));
    }

    [AvaloniaFact]
    public async Task What_was_just_recorded_is_there_right_away()
    {
        using var app = await StartAsync();
        var dashboard = await OpenDashboardAsync(app);
        app.Press(Key.N, RawInputModifiers.Control);
        await app.WaitForAsync(() => app.FocusedName == "Kategori");
        await WriteAsync(app, "makan", "Bakso", "20rb");

        app.Open("Dashboard");
        await app.WaitForAsync(() => dashboard.Content!.Expense == "20.000");
        Assert.Contains("Makan paling besar, 100% dari semua pengeluaran", app.VisibleTexts);
    }

    [AvaloniaFact]
    public async Task A_chart_explains_the_part_that_the_pointer_is_on()
    {
        using var app = await StartAsync();
        await RecordAsync(app, 5, "Tempat tinggal", "Sewa kamar", wallet: 1, 1_200_000);
        var dashboard = await OpenDashboardAsync(app);

        Chart[] charts =
        [
            app.Find<SpendingChart>(dashboard.Content!.SpendingDescription),
            app.Find<BalanceChart>(dashboard.Content.BalanceDescription),
            app.Find<MonthlyChart>(dashboard.Content.MonthsDescription),
        ];
        foreach (var chart in charts)
        {
            var before = app.Capture();
            app.MoveTo(chart, new Point(chart.Bounds.Width / 2, chart.Bounds.Height / 2));
            Assert.False(before.AsSpan().SequenceEqual(app.Capture()));

            app.MoveTo(app.Window, default);
            Assert.True(before.AsSpan().SequenceEqual(app.Capture()));
        }
    }

    private static async Task<DashboardViewModel> OpenDashboardAsync(RunningApp app)
    {
        app.Open("Dashboard");
        var dashboard = Assert.IsType<DashboardViewModel>(app.ViewModel.Shell!.Current.Content);
        await app.WaitForAsync(() => dashboard.Content is not null);
        return dashboard;
    }

    private static async Task ExpectAsync(DashboardViewModel dashboard, RunningApp app, string period, string expense)
    {
        await app.WaitForAsync(() => dashboard.Content!.Expense == expense);
        Assert.Contains(period, app.VisibleTexts);
        Assert.Contains(expense, app.VisibleTexts);
    }

    private static Task<RunningApp> StartAsync() => RunningApp.StartUnlockedAsync(today: new DateOnly(2027, 3, 18));
}
