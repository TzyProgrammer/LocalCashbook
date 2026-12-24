using LocalCashbook.App.Charts;
using LocalCashbook.Core.Contracts;
using LocalCashbook.Core.Reporting;
using LocalCashbook.Core.Rules;

namespace LocalCashbook.App.ViewModels;

public sealed record LargestRow(string Title, string Category, string Date, string Amount);

/// <summary>What the files are going to look like: the pages for Word, and the sheets for Excel.</summary>
public sealed class ReportPreview
{
    private readonly Dashboard _data;

    public ReportPreview(Report report, DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(report);
        _data = report.Dashboard;
        Content = new DashboardContent(_data, today);
        Sheets = SheetPreview.CreateAll(report);
        SheetNote = ReportStrings.SheetNote(report.Lines.Count);
    }

    /// <summary>The same figures as on the dashboard, which also has the charts.</summary>
    public DashboardContent Content { get; }

    public string Title => ReportText.Title(_data.Period);

    public string Summary => ReportText.Summary(_data);

    public string? Comparison => ReportText.Comparison(_data);

    /// <summary>Every category, because on paper there is room for all of them.</summary>
    public IReadOnlyList<CategoryRow> Categories =>
    [
        .. _data.Categories.Select(category => new CategoryRow(
            category.Name,
            (double)category.Expense / _data.Categories[0].Expense,
            AmountText.Format(category.Expense),
            AmountText.Percent((decimal)category.Expense / _data.Totals.Expense))),
    ];

    /// <summary>A year is about its months. In anything else, the days or weeks say more.</summary>
    public bool IsPerMonth => _data.Period.IsYear;

    public bool HasSpendingChart => !IsPerMonth && Content.HasSpending;

    public string MonthsSummary => $"{ReportStrings.MonthsKey} {Content.MonthsNote}".TrimEnd();

    public IReadOnlyList<LargestRow> Largest =>
        [.. _data.Largest.Select(one => new LargestRow(one.Title, one.Category, DateText.Compact(one.Date), AmountText.Format(one.Amount)))];

    public IReadOnlyList<SheetPreview> Sheets { get; }

    public string SheetNote { get; }

    /// <summary>Draws the charts for a document. This needs the thread of the user interface.</summary>
    public IReadOnlyList<ChartImage> PrintCharts()
    {
        var charts = new List<ChartImage>();
        if (IsPerMonth)
        {
            charts.Add(ChartPrinter.Print(new MonthlyChart { Months = Content.Months }, 220, ReportStrings.Months, MonthsSummary, Content.MonthsDescription));
        }
        else if (HasSpendingChart)
        {
            charts.Add(ChartPrinter.Print(new SpendingChart { Bars = Content.Spending.Bars }, 220, Content.Spending.Title, Content.Spending.Summary, Content.SpendingDescription));
        }

        charts.Add(ChartPrinter.Print(
            new BalanceChart { Points = Content.Balances, LastDay = Content.LastDay }, 190, Content.BalanceTitle, Content.BalanceSummary, Content.BalanceDescription));
        return charts;
    }
}
