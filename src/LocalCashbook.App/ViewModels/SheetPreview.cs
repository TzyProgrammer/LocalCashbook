using System.Globalization;
using LocalCashbook.Core.Contracts;
using LocalCashbook.Core.Reporting;
using LocalCashbook.Core.Rules;

namespace LocalCashbook.App.ViewModels;

/// <param name="Width">The width of its column, or not a number when it gets the rest of the line.</param>
public sealed record SheetCell(string Text, double Width, bool IsAmount, bool IsBold, bool IsMuted)
{
    public bool HasRest => double.IsNaN(Width);
}

public sealed record SheetRow(IReadOnlyList<SheetCell> Cells);

/// <summary>The first rows of a sheet, as Excel shows them on a computer in Indonesia.</summary>
/// <param name="Columns">The letters above the columns.</param>
public sealed record SheetPreview(string Name, SheetRow Columns, IReadOnlyList<SheetRow> Rows)
{
    private const int MostRows = 20;
    private const double Rest = double.NaN;

    public static IReadOnlyList<SheetPreview> CreateAll(Report report)
    {
        ArgumentNullException.ThrowIfNull(report);
        return [CreateOverview(report.Dashboard), CreateCategories(report), CreateDetails(report)];
    }

    private static SheetPreview CreateOverview(Dashboard data)
    {
        var rows = new List<string[]>
        {
            new[] { ReportText.Title(data.Period) },
            new[] { ReportText.Days(data) },
            Array.Empty<string>(),
            new[] { ReportText.Income, AmountText.Format(data.Totals.Income) },
            new[] { ReportText.Expense, AmountText.Format(data.Totals.Expense) },
            new[] { ReportText.Difference, AmountText.Format(data.Totals.Difference) },
            new[] { ReportText.SavingsRate, ReportText.SavingsRateOf(data.Totals) },
            new[] { ReportText.AveragePerDay, AmountText.Format(data.AveragePerDay) },
            Array.Empty<string>(),
            new[] { ReportText.Wallet, ReportText.BalanceOn(data.LastDay) },
        };
        rows.AddRange(data.Wallets.Select(wallet => new[] { wallet.Name, AmountText.Format(wallet.Balance) }));
        rows.Add([ReportText.Total, AmountText.Format(data.Balance)]);
        return Create(ReportText.Overview, [210, 176, 80, Rest], firstAmount: 1, rows, isBold: row => row is 0 or 5 or 9 || row == rows.Count - 1, isMuted: row => row == 1);
    }

    private static SheetPreview CreateCategories(Report report)
    {
        var rows = new List<string[]>();
        var bold = new HashSet<int>();
        AddCategories(EntryType.Expense, ReportText.ExpensePerCategory, ReportText.NoExpense);
        rows.Add([]);
        AddCategories(EntryType.Income, ReportText.IncomePerCategory, ReportText.NoIncome);
        return Create(ReportText.PerCategory, [210, 120, 80, Rest], firstAmount: 1, rows, bold.Contains, isMuted: _ => false);

        void AddCategories(EntryType type, string title, string nothing)
        {
            bold.Add(rows.Count);
            rows.Add([title]);
            var categories = report.Lines.Where(line => line.Type == type).GroupBy(ReportText.CategoryOf)
                .Select(category => (Name: category.Key, Amount: category.Sum(line => line.Amount)))
                .OrderByDescending(category => category.Amount)
                .ThenBy(category => category.Name, StringComparer.Ordinal)
                .ToList();
            if (categories.Count == 0)
            {
                rows.Add([nothing]);
                return;
            }

            var total = categories.Sum(category => category.Amount);
            bold.Add(rows.Count);
            rows.Add([ReportText.Category, ReportText.Amount, ReportText.Share]);
            rows.AddRange(categories.Select(category => new[] { category.Name, AmountText.Format(category.Amount), AmountText.Percent((decimal)category.Amount / total) }));
            bold.Add(rows.Count);
            rows.Add([ReportText.Total, AmountText.Format(total), AmountText.Percent(1)]);
        }
    }

    private static SheetPreview CreateDetails(Report report)
    {
        string[] header = [ReportText.Date, ReportText.Type, ReportText.Amount, ReportText.Wallet, ReportText.Category, ReportText.Note];
        var rows = report.Lines.Take(MostRows - 1).Select(line => new[]
        {
            line.Date.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture),
            ReportText.TypeOf(line.Type),
            AmountText.Format(line.Amount),
            ReportText.WalletOf(line),
            ReportText.CategoryOf(line),
            line.Note,
        });
        return Create(ReportText.Details, [92, 70, 100, 120, 140, Rest], firstAmount: 2, [header, .. rows], isBold: row => row == 0, isMuted: _ => false, lastAmount: 2);
    }

    /// <param name="widths">Every column that is shown, also when nothing is written in it.</param>
    private static SheetPreview Create(
        string name, double[] widths, int firstAmount, IReadOnlyList<string[]> rows, Func<int, bool> isBold, Func<int, bool> isMuted, int lastAmount = int.MaxValue) => new(
        name,
        new SheetRow([.. widths.Select((width, i) => new SheetCell(((char)('A' + i)).ToString(), width, IsAmount: false, IsBold: false, IsMuted: true))]),
        [
            .. rows.Take(MostRows).Select((texts, row) => new SheetRow(texts is [var title]
                ? [new SheetCell(title, Rest, IsAmount: false, isBold(row), isMuted(row))] // A title runs on over the empty cells next to it.
                : [
                    .. widths.Select((width, i) => new SheetCell(
                        i < texts.Length ? texts[i] : string.Empty, width, IsAmount: i >= firstAmount && i <= lastAmount, isBold(row), isMuted(row))),
                ])),
        ]);
}
