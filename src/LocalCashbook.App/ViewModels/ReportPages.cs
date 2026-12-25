using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.TextFormatting;
using LocalCashbook.Core.Contracts;
using LocalCashbook.Core.Reporting;
using LocalCashbook.Core.Rules;

namespace LocalCashbook.App.ViewModels;

/// <summary>One sheet of A4 paper.</summary>
public sealed record ReportPage(IReadOnlyList<ReportBlock> Blocks, string MadeOn, string Number);

/// <summary>Writes a report on sheets of A4 paper: the totals, the categories, the charts, and the largest expenses.</summary>
internal static class ReportPages
{
    public const double PaperWidth = 794;
    public const double PaperHeight = 1123;

    /// <summary>Two centimetres on every side.</summary>
    private const double Margin = 76;

    public const double TextWidth = PaperWidth - (2 * Margin);

    public const double TitleSize = 25;
    public const double TextSize = 14;
    public const double TableTextSize = 13;
    public const double SmallTextSize = 12.5;

    public const double TitleLine = 34;
    public const double TextLine = 21;
    public const double TableLine = 18;

    /// <summary>Between the text in a cell and the lines of the table, above and below as well as on the left and the right.</summary>
    public const double CellSpace = 6;

    public const double FooterHeight = 36;

    /// <summary>At least this much of the paper stays white above the footer.</summary>
    private const double FooterSpace = 14;

    private const double NameWidth = 210;
    private const double CategoryWidth = 150;
    private const double DateWidth = 84;
    private const double AmountWidth = 112;
    private const double ShareWidth = 72;
    private const double ChartHeight = 202;
    private const double BalanceChartHeight = 180;

    // What is left goes to the bars in the one table, and to the notes in the other.
    public static ColumnDefinitions CategoryColumns => Columns(NameWidth, null, AmountWidth, ShareWidth);

    public static ColumnDefinitions LargestColumns => Columns(null, CategoryWidth, DateWidth, AmountWidth);

    public static Thickness CellMargin { get; } = new(CellSpace, 0);

    public static Thickness PaperMargin { get; } = new(Margin);

    public static IReadOnlyList<ReportPage> Create(Dashboard data, DashboardContent content, DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(content);
        return Fill([.. WriteTotals(data), .. WriteCategories(data), .. WriteCharts(data, content), .. WriteLargest(data)], today);
    }

    private static ColumnDefinitions Columns(params ReadOnlySpan<double?> widths)
    {
        var columns = new ColumnDefinitions();
        foreach (var width in widths)
        {
            columns.Add(new ColumnDefinition(width is { } known ? new GridLength(known) : GridLength.Star));
        }

        return columns;
    }

    private static IEnumerable<ReportBlock> WriteTotals(Dashboard data)
    {
        var title = ReportText.Title(data.Period);
        yield return new TitleBlock(title, HeightOf(title, TitleSize, TitleLine, TextWidth, FontWeight.Bold));
        yield return Write([new Phrase(ReportText.Summary(data))]);
        if (ReportText.Comparison(data) is { } comparison)
        {
            yield return Write(comparison);
        }

        yield return new FigureBlock(ReportText.Income, AmountText.Format(data.Totals.Income), EntryType.Income, IsFirst: true);
        yield return new FigureBlock(ReportText.Expense, AmountText.Format(data.Totals.Expense), EntryType.Expense);
        yield return new FigureBlock(ReportText.Difference, AmountText.Format(data.Totals.Difference), IsDifference: true);
        yield return new FigureBlock(ReportText.SavingsRate, ReportText.SavingsRateOf(data.Totals));
        yield return new FigureBlock(ReportText.AveragePerDay, AmountText.Format(data.AveragePerDay)) with { StaysWithNext = false };
    }

    /// <summary>Every category, because on paper there is room for all of them.</summary>
    private static IEnumerable<ReportBlock> WriteCategories(Dashboard data)
    {
        yield return new HeadingBlock(ReportText.ExpensePerCategory);
        if (data.Categories is not [var largest, ..])
        {
            yield return Write([new Phrase(ReportText.NoExpense)]) with { Space = 0 };
            yield break;
        }

        yield return new CategoryHeaderBlock();
        foreach (var category in data.Categories)
        {
            yield return new CategoryBlock(
                category.Name,
                (double)category.Expense / largest.Expense,
                AmountText.Format(category.Expense),
                AmountText.Percent((decimal)category.Expense / data.Totals.Expense),
                HeightOfLine((category.Name, NameWidth)),
                IsLast: category == data.Categories[^1]);
        }

        yield return new CategoryTotalBlock(AmountText.Format(data.Totals.Expense), AmountText.Percent(1, 0));
    }

    /// <summary>A year is about its months. In anything else, the days or weeks say more.</summary>
    private static IEnumerable<ReportBlock> WriteCharts(Dashboard data, DashboardContent content)
    {
        if (data.Period.IsYear)
        {
            var summary = $"{ReportStrings.MonthsKey} {content.MonthsNote}".TrimEnd();
            yield return new MonthsChartBlock(ReportStrings.Months, summary, content.MonthsDescription, content.Months, HeightOfChart(summary, ChartHeight));
        }
        else if (content.HasSpending)
        {
            var spending = content.Spending;
            yield return new SpendingChartBlock(
                spending.Title, spending.Summary, content.SpendingDescription, spending.Bars, HeightOfChart(spending.Summary, ChartHeight));
        }

        yield return new BalanceChartBlock(
            content.BalanceTitle, content.BalanceSummary, content.BalanceDescription, content.Balances, content.LastDay, HeightOfChart(content.BalanceSummary, BalanceChartHeight));
    }

    private static IEnumerable<ReportBlock> WriteLargest(Dashboard data)
    {
        if (data.Largest.Count == 0)
        {
            yield break;
        }

        yield return new HeadingBlock(ReportText.LargestTitle(data));
        yield return new LargestHeaderBlock();
        foreach (var one in data.Largest)
        {
            yield return new LargestBlock(
                one.Title,
                one.Category,
                DateText.Compact(one.Date),
                AmountText.Format(one.Amount),
                HeightOfLine((one.Title, TextWidth - CategoryWidth - DateWidth - AmountWidth), (one.Category, CategoryWidth)));
        }
    }

    /// <summary>Puts as much as possible on every page.</summary>
    private static IReadOnlyList<ReportPage> Fill(IReadOnlyList<ReportBlock> blocks, DateOnly today)
    {
        const double available = PaperHeight - (2 * Margin) - FooterHeight - FooterSpace;
        List<List<ReportBlock>> pages = [[]];
        var used = 0.0;
        for (var start = 0; start < blocks.Count;)
        {
            var end = start + 1;
            while (end < blocks.Count && blocks[end - 1].StaysWithNext)
            {
                end++;
            }

            var together = blocks.Skip(start).Take(end - start).ToList();
            if (used + together.Sum(block => block.Space + block.Height) > available && pages[^1].Count > 0)
            {
                pages.Add([]);
                used = 0;
                if (together[0].Header is { } header)
                {
                    together.Insert(0, header);
                }

                together[0] = together[0] with { Space = 0 };
            }

            pages[^1].AddRange(together);
            used += together.Sum(block => block.Space + block.Height);
            start = end;
        }

        return [.. pages.Select((page, i) => new ReportPage(page, ReportText.MadeOn(today), ReportText.PageOf(i + 1, pages.Count)))];
    }

    private static SentenceBlock Write(IReadOnlyList<Phrase> phrases) =>
        new(phrases, HeightOf(string.Concat(phrases.Select(phrase => phrase.Text)), TextSize, TextLine, TextWidth, FontWeight.SemiBold));

    private static double HeightOfChart(string summary, double chart) =>
        24 + HeightOf(summary, SmallTextSize, TableLine, TextWidth) + 8 + chart;

    /// <summary>As high as the cell with the most lines of text.</summary>
    private static double HeightOfLine(params ReadOnlySpan<(string Text, double Width)> cells)
    {
        var highest = 0.0;
        foreach (var (text, width) in cells)
        {
            highest = Math.Max(highest, HeightOf(text, TableTextSize, TableLine, width - (2 * CellSpace)));
        }

        return highest + (2 * CellSpace);
    }

    private static double HeightOf(string text, double size, double line, double width, FontWeight weight = FontWeight.Normal)
    {
        var family = Application.Current!.TryGetResource("PaperFontFamily", null, out var found) && found is FontFamily paper ? paper : FontFamily.Default;
        using var layout = new TextLayout(text, new Typeface(family, FontStyle.Normal, weight), size, null, textWrapping: TextWrapping.Wrap, maxWidth: width, lineHeight: line);
        return Math.Max(line, layout.Height);
    }
}
