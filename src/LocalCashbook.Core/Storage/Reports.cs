using LocalCashbook.Core.Contracts;
using LocalCashbook.Core.Reporting;
using LocalCashbook.Core.Rules;
using Microsoft.Data.Sqlite;

namespace LocalCashbook.Core.Storage;

public sealed class Reports(LedgerStore store, TimeProvider? time = null) : IReports
{
    private readonly TimeProvider _time = time ?? TimeProvider.System;

    public Task<Report> GetAsync(Period period)
    {
        ArgumentNullException.ThrowIfNull(period);
        return store.QueryAsync(connection => new Report(Insights.Read(connection, period, _time.Today()), ReadLines(connection, period)));
    }

    public Task ExportExcelAsync(Report report, string path, string? password = null)
    {
        ArgumentNullException.ThrowIfNull(report);
        return SaveAsync(path, stream =>
        {
            if (password is null)
            {
                ExcelReport.Write(report, stream);
                return;
            }

            using var workbook = new MemoryStream();
            ExcelReport.Write(report, workbook);
            ExcelLock.Write(workbook.GetBuffer().AsSpan(0, (int)workbook.Length), password, stream);
        });
    }

    public Task ExportPdfAsync(byte[] pages, string path, string? password = null) =>
        SaveAsync(path, stream => stream.Write(password is null ? pages : PdfLock.Apply(pages, password)));

    private static List<ReportLine> ReadLines(SqliteConnection connection, Period period) => connection.Query(
        """
        SELECT t.date, t.type, t.amount, w.name, o.name, c.name, t.note
        FROM transactions t
        JOIN wallets w ON w.id = t.wallet_id
        LEFT JOIN wallets o ON o.id = t.to_wallet_id
        LEFT JOIN categories c ON c.id = t.category_id
        WHERE t.deleted_at IS NULL AND t.date BETWEEN $from AND $to
        ORDER BY t.date, COALESCE(t.fee_of, t.id), t.id
        """,
        row => new ReportLine(
            row.GetFieldValue<DateOnly>(0),
            EntryTypeText.FromDatabase(row.GetString(1)),
            row.GetInt64(2),
            row.GetString(3),
            row.IsDBNull(4) ? null : row.GetString(4),
            row.IsDBNull(5) ? null : row.GetString(5),
            row.GetString(6)),
        ("$from", period.From),
        ("$to", period.To));

    private static async Task SaveAsync(string path, Action<Stream> write)
    {
        Languages.Keep(Languages.Current);
        await Task.Run(() => AtomicFile.WriteElsewhere(path, write));
    }
}
