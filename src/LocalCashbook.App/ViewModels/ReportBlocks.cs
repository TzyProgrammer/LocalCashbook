using Avalonia;
using LocalCashbook.App.Charts;
using LocalCashbook.Core.Contracts;
using LocalCashbook.Core.Reporting;

namespace LocalCashbook.App.ViewModels;

/// <summary>
/// A part of a report that is never cut in two. Its height is known before it is drawn, so it is also known on which
/// page it belongs. All measurements are in units of 1/96 inch, like everything on the screen.
/// </summary>
/// <param name="Space">Above it, except at the top of a page.</param>
/// <param name="StaysWithNext">Whether it means nothing without what comes after it, like a heading.</param>
/// <param name="Header">The first line of its table, which is repeated when the table goes on on the next page.</param>
public abstract record ReportBlock(double Height, double Space = 0, bool StaysWithNext = false, ReportBlock? Header = null)
{
    public Thickness Above => new(0, Space, 0, 0);
}

public sealed record TitleBlock(string Text, double Height) : ReportBlock(Height);

public sealed record SentenceBlock(IReadOnlyList<Phrase> Phrases, double Height) : ReportBlock(Height, Space: 8);

public sealed record HeadingBlock(string Text) : ReportBlock(24, Space: 28, StaysWithNext: true);

/// <summary>One of the totals at the top.</summary>
public sealed record FigureBlock(string Name, string Amount, EntryType? Type = null, bool IsDifference = false, bool IsFirst = false)
    : ReportBlock(IsDifference ? 36 : 30, Space: IsFirst ? 16 : 0, StaysWithNext: true)
{
    public bool IsIncome => Type == EntryType.Income;

    public bool IsExpense => Type == EntryType.Expense;
}

public sealed record CategoryHeaderBlock() : ReportBlock(30, StaysWithNext: true);

/// <param name="Share">The length of the bar, from 0 to 1.</param>
public sealed record CategoryBlock(string Name, double Share, string Amount, string Percentage, double Height, bool IsLast)
    : ReportBlock(Height, StaysWithNext: IsLast, Header: new CategoryHeaderBlock());

public sealed record CategoryTotalBlock(string Amount, string Percentage) : ReportBlock(38);

public sealed record LargestHeaderBlock() : ReportBlock(30, StaysWithNext: true);

public sealed record LargestBlock(string Title, string Category, string Date, string Amount, double Height) : ReportBlock(Height, Header: new LargestHeaderBlock());

/// <param name="Description">The chart in words, for people who cannot see it.</param>
public abstract record ChartBlock(string Title, string Summary, string Description, double Height) : ReportBlock(Height, Space: 28);

public sealed record SpendingChartBlock(string Title, string Summary, string Description, IReadOnlyList<SpendingBar> Bars, double Height)
    : ChartBlock(Title, Summary, Description, Height);

public sealed record MonthsChartBlock(string Title, string Summary, string Description, IReadOnlyList<MonthBars> Months, double Height)
    : ChartBlock(Title, Summary, Description, Height);

public sealed record BalanceChartBlock(string Title, string Summary, string Description, IReadOnlyList<BalancePoint> Points, DateOnly LastDay, double Height)
    : ChartBlock(Title, Summary, Description, Height);
