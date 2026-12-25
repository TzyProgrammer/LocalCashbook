using System.Globalization;
using ClosedXML.Excel;
using LocalCashbook.Core.Contracts;

namespace LocalCashbook.Core.Reporting;

/// <summary>
/// Three sheets: the totals, the categories, and every transaction. The totals are formulas over the last sheet, so
/// they stay right when someone corrects or adds a line there.
/// </summary>
internal static class ExcelReport
{
    private const string AmountFormat = "#,##0";
    private const string ShareFormat = "0.0%";
    private const string DateFormat = "dd/mm/yyyy";

    private static readonly XLColor Ink = XLColor.FromHtml("#17203A");
    private static readonly XLColor MutedInk = XLColor.FromHtml("#55607C");
    private static readonly XLColor HeaderFill = XLColor.FromHtml("#E6EBFF");

    public static void Write(Report report, Stream stream)
    {
        using var workbook = new XLWorkbook();
        workbook.Properties.Title = ReportText.Title(report.Dashboard.Period);
        workbook.Properties.Author = "LocalCashbook";
        workbook.Style.Font.FontColor = Ink;

        WriteOverview(workbook.AddWorksheet(ReportText.Overview), report);
        WriteCategories(workbook.AddWorksheet(ReportText.PerCategory), report);
        WriteDetails(workbook.AddWorksheet(ReportText.Details), report);
        foreach (var sheet in workbook.Worksheets)
        {
            PrepareForPrinting(sheet);
        }

        // The results are saved together with the formulas, so a preview on a phone shows the totals too.
        workbook.SaveAs(stream, new SaveOptions { EvaluateFormulasBeforeSaving = true });
    }

    private static void WriteOverview(IXLWorksheet sheet, Report report)
    {
        var data = report.Dashboard;
        sheet.Column(1).Width = 32;
        sheet.Column(2).Width = 26;
        WriteTitle(sheet.Cell("A1"), ReportText.Title(data.Period), size: 16);
        sheet.Cell("A2").SetValue(ReportText.Days(data)).Style.Font.SetFontColor(MutedInk);

        var days = data.Period.Until(data.LastDay).Days.ToString(CultureInfo.InvariantCulture);
        WriteFigure(4, ReportText.Income, SumOf(EntryType.Income), AmountFormat);
        WriteFigure(5, ReportText.Expense, SumOf(EntryType.Expense), AmountFormat);
        WriteFigure(6, ReportText.Difference, "B4-B5", AmountFormat);
        WriteFigure(7, ReportText.SavingsRate, $"IF(B4=0,\"{ReportText.Unknown}\",B6/B4)", ShareFormat);
        WriteFigure(8, ReportText.AveragePerDay, $"ROUND(B5/{days},0)", AmountFormat);
        sheet.Range("A6:B6").Style.Font.SetBold();

        var row = 10;
        WriteHeader(sheet, row, ReportText.Wallet, ReportText.BalanceOn(data.LastDay));
        foreach (var wallet in data.Wallets)
        {
            row++;
            sheet.Cell(row, 1).Value = ReportText.Clean(wallet.Name);
            sheet.Cell(row, 2).SetValue(wallet.Balance).Style.NumberFormat.SetFormat(AmountFormat);
        }

        WriteTotal(sheet, row + 1, first: 11);

        void WriteFigure(int line, string name, string formula, string format)
        {
            sheet.Cell(line, 1).Value = name;
            sheet.Cell(line, 2).SetFormulaA1(formula).Style.NumberFormat.SetFormat(format).Alignment.SetHorizontal(XLAlignmentHorizontalValues.Right);
        }
    }

    private static void WriteCategories(IXLWorksheet sheet, Report report)
    {
        sheet.Column(1).Width = 32;
        sheet.Column(2).Width = 18;
        sheet.Column(3).Width = 12;
        var next = WriteCategories(sheet, 1, report, EntryType.Expense, ReportText.ExpensePerCategory, ReportText.NoExpense);
        WriteCategories(sheet, next + 1, report, EntryType.Income, ReportText.IncomePerCategory, ReportText.NoIncome);
    }

    /// <returns>The first row that is still free.</returns>
    private static int WriteCategories(IXLWorksheet sheet, int row, Report report, EntryType type, string title, string nothing)
    {
        WriteTitle(sheet.Cell(row, 1), title, size: 13);
        var names = report.Lines
            .Where(line => line.Type == type)
            .GroupBy(ReportText.CategoryOf)
            .OrderByDescending(category => category.Sum(line => line.Amount))
            .ThenBy(category => category.Key, StringComparer.Ordinal)
            .Select(category => category.Key)
            .ToList();
        if (names.Count == 0)
        {
            sheet.Cell(row + 1, 1).SetValue(nothing).Style.Font.SetFontColor(MutedInk);
            return row + 2;
        }

        WriteHeader(sheet, row + 1, ReportText.Category, ReportText.Amount, ReportText.Share);
        var first = row + 2;
        var total = first + names.Count;
        foreach (var (name, i) in names.Select((name, i) => (name, i)))
        {
            var cell = sheet.Cell(first + i, 1).SetValue(ReportText.Clean(name));
            sheet.Cell(first + i, 2)
                .SetFormulaA1(SumOf(type, CriterionFor(ReportText.Clean(name), cell.Address.ToString()!)))
                .Style.NumberFormat.SetFormat(AmountFormat);
            WriteShare(first + i);
        }

        WriteTotal(sheet, total, first);
        WriteShare(total);
        return total + 1;

        void WriteShare(int line) => sheet.Cell(line, 3).SetFormulaA1(FormattableString.Invariant($"B{line}/B${total}")).Style.NumberFormat.SetFormat(ShareFormat);
    }

    private static void WriteDetails(IXLWorksheet sheet, Report report)
    {
        double[] widths = [13, 11, 15, 24, 24, 40];
        for (var i = 0; i < widths.Length; i++)
        {
            sheet.Column(i + 1).Width = widths[i];
        }

        WriteHeader(sheet, 1, ReportText.Date, ReportText.Type, ReportText.Amount, ReportText.Wallet, ReportText.Category, ReportText.Note);
        sheet.Column(1).Style.DateFormat.SetFormat(DateFormat);
        sheet.Column(1).Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Left);
        sheet.Column(3).Style.NumberFormat.SetFormat(AmountFormat);

        // Otherwise the name of the wallet would touch the amount before it.
        sheet.Column(4).Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Left).Alignment.SetIndent(1);

        var row = 1;
        foreach (var line in report.Lines)
        {
            row++;
            sheet.Cell(row, 1).Value = line.Date.ToDateTime(TimeOnly.MinValue);
            sheet.Cell(row, 2).Value = ReportText.TypeOf(line.Type);
            sheet.Cell(row, 3).Value = line.Amount;
            sheet.Cell(row, 4).Value = ReportText.Clean(ReportText.WalletOf(line));
            sheet.Cell(row, 5).Value = ReportText.Clean(ReportText.CategoryOf(line));
            sheet.Cell(row, 6).Value = ReportText.Clean(line.Note);
        }

        sheet.SheetView.FreezeRows(1);
        sheet.Range(1, 1, row, widths.Length).SetAutoFilter();
        sheet.PageSetup.SetRowsToRepeatAtTop(1, 1);
    }

    /// <summary>Adds up the third column of the last sheet, which has the type in its second and the category in its fifth.</summary>
    /// <param name="category">Only the lines with this category, written as Excel wants it, or all of them when empty.</param>
    private static string SumOf(EntryType type, string? category = null)
    {
        var details = ReportText.Details;
        return $"SUMIFS({details}!C:C,{details}!B:B,\"{ReportText.TypeOf(type)}\"{(category is null ? string.Empty : $",{details}!E:E,{category}")})";
    }

    /// <summary>
    /// Points at the cell with the name. Excel gives some signs a meaning of their own, so a name with one of those
    /// is written out in the formula, in the way that takes the meaning away.
    /// </summary>
    private static string CriterionFor(string name, string cell)
    {
        if (name.IndexOfAny(['*', '?', '~', '<', '>', '=', '"']) < 0)
        {
            return cell;
        }

        var literal = name
            .Replace("~", "~~", StringComparison.Ordinal)
            .Replace("*", "~*", StringComparison.Ordinal)
            .Replace("?", "~?", StringComparison.Ordinal)
            .Replace("\"", "\"\"", StringComparison.Ordinal);
        return $"\"={literal}\"";
    }

    private static void WriteTitle(IXLCell cell, string text, int size) => cell.SetValue(text).Style.Font.SetBold().Font.SetFontSize(size);

    /// <summary>The first column is text, and the amounts after it have their heading on the right.</summary>
    private static void WriteHeader(IXLWorksheet sheet, int row, params string[] names)
    {
        for (var i = 0; i < names.Length; i++)
        {
            var isAmount = names[i] == ReportText.Amount || names[i] == ReportText.Share || (row > 1 && i == 1);
            sheet.Cell(row, i + 1).SetValue(names[i]).Style.Alignment.SetHorizontal(isAmount ? XLAlignmentHorizontalValues.Right : XLAlignmentHorizontalValues.Left);
        }

        sheet.Range(row, 1, row, names.Length).Style.Font.SetBold().Fill.SetBackgroundColor(HeaderFill);
    }

    private static void WriteTotal(IXLWorksheet sheet, int row, int first)
    {
        sheet.Cell(row, 1).Value = ReportText.Total;
        sheet.Cell(row, 2).SetFormulaA1(FormattableString.Invariant($"SUM(B{first}:B{row - 1})")).Style.NumberFormat.SetFormat(AmountFormat);
        sheet.Range(row, 1, row, sheet.Row(row - 1).LastCellUsed()!.Address.ColumnNumber).Style
            .Font.SetBold()
            .Border.SetTopBorder(XLBorderStyleValues.Thin)
            .Border.SetTopBorderColor(Ink)
            .Border.SetBottomBorder(XLBorderStyleValues.Double)
            .Border.SetBottomBorderColor(Ink);
    }

    private static void PrepareForPrinting(IXLWorksheet sheet)
    {
        sheet.PageSetup.PaperSize = XLPaperSize.A4Paper;
        sheet.PageSetup.FitToPages(1, 0);
        sheet.PageSetup.Footer.Left.AddText("LocalCashbook").SetBold();
        sheet.PageSetup.Footer.Right.AddText(XLHFPredefinedText.PageNumber);
    }
}
