using LocalCashbook.Core.Contracts;
using LocalCashbook.Core.Reporting;

namespace LocalCashbook.App.ViewModels;

/// <summary>What the files are going to look like: the pages of the PDF, which is drawn from this, and the sheets for Excel.</summary>
public sealed class ReportPreview
{
    public ReportPreview(Report report, DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(report);
        Report = report;
        Pages = ReportPages.Create(report.Dashboard, new DashboardContent(report.Dashboard, today), today);
        Sheets = SheetPreview.CreateAll(report);
        SheetNote = ReportStrings.SheetNote(report.Lines.Count);
    }

    public Report Report { get; }

    public string Title => ReportText.Title(Report.Dashboard.Period);

    public IReadOnlyList<ReportPage> Pages { get; }

    public IReadOnlyList<SheetPreview> Sheets { get; }

    public string SheetNote { get; }
}
