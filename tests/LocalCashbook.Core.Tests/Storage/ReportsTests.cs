using System.Diagnostics;
using ClosedXML.Excel;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Validation;
using DocumentFormat.OpenXml.Wordprocessing;
using LocalCashbook.Core.Contracts;
using LocalCashbook.Core.Storage;
using static LocalCashbook.Core.Tests.OpenLedger;

namespace LocalCashbook.Core.Tests.Storage;

public sealed class ReportsTests : IDisposable
{
    private static readonly ChartImage Chart = new(
        "Pengeluaran per hari",
        "Tertinggi Selasa, 5 Januari: Rp1.200.000",
        "Grafik: Pengeluaran per hari.",
        Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAIAAACQd1PeAAAADElEQVR42mPYJ6cLAAKnAQqEjdA1AAAAAElFTkSuQmCC"),
        640,
        220);

    private readonly TemporaryFolder _folder = new();

    public void Dispose() => _folder.Dispose();

    [Fact]
    public async Task The_excel_file_has_exactly_the_totals_of_the_dashboard()
    {
        using var ledger = await CreateAsync(today: Day(6));
        await ledger.AddExampleAsync();
        var (report, path) = await ExportExcelAsync(ledger, January);

        using var workbook = new XLWorkbook(path);
        Assert.Equal(["Ringkasan", "Per kategori", "Rincian"], workbook.Worksheets.Select(sheet => sheet.Name));

        var overview = workbook.Worksheet("Ringkasan");
        Assert.Equal(("Laporan keuangan Januari 2027", "1 Januari 2027 sampai 6 Januari 2027"), (overview.Cell("A1").GetText(), overview.Cell("A2").GetText()));
        Assert.Equal([5_000_000, 1_296_000, 3_704_000, 0.7408, 216_000], overview.Range("B4:B8").Cells().Select(cell => cell.CachedValue.GetNumber()));
        Assert.Equal((report.Dashboard.Totals.Income, report.Dashboard.AveragePerDay), ((long)overview.Cell("B4").GetDouble(), (long)overview.Cell("B8").GetDouble()));
        Assert.Equal(["Bank", "E-wallet", "Tunai", "Jumlah"], overview.Range("A11:A14").Cells().Select(cell => cell.GetText()));
        Assert.Equal([5_499_000, 255_000, 150_000, 5_904_000], overview.Range("B11:B14").Cells().Select(cell => cell.CachedValue.GetNumber()));

        var categories = workbook.Worksheet("Per kategori");
        Assert.Equal(["Tempat tinggal", "Transportasi", "Makan", "Biaya admin", "Jumlah"], categories.Range("A3:A7").Cells().Select(cell => cell.GetText()));
        Assert.Equal([1_200_000, 50_000, 45_000, 1_000, 1_296_000], categories.Range("B3:B7").Cells().Select(cell => cell.CachedValue.GetNumber()));
        Assert.Equal(("Gaji", 5_000_000, 1), (categories.Cell("A11").GetText(), categories.Cell("B11").CachedValue.GetNumber(), categories.Cell("C11").CachedValue.GetNumber()));

        // Real dates and numbers, so Excel can sort them and calculate with them.
        var details = workbook.Worksheet("Rincian");
        Assert.Equal(["Tanggal", "Jenis", "Nominal", "Dompet", "Kategori", "Catatan"], details.Range("A1:F1").Cells().Select(cell => cell.GetText()));
        Assert.Equal(7, details.LastRowUsed()!.RowNumber());
        Assert.Equal((new DateTime(2027, 1, 2), 300_000), (details.Cell("A3").GetDateTime(), details.Cell("C3").GetDouble()));
        Assert.Equal(["Transfer", "Bank ke E-wallet", "Transfer", "Isi e-wallet"], ((string[])["B3", "D3", "E3", "F3"]).Select(cell => details.Cell(cell).GetText()));
        Assert.Equal(["Keluar", "Bank", "Biaya admin", "Biaya transfer"], ((string[])["B4", "D4", "E4", "F4"]).Select(cell => details.Cell(cell).GetText()));
    }

    [Fact]
    public async Task Correcting_or_adding_a_line_in_excel_changes_the_totals()
    {
        using var ledger = await CreateAsync(today: Day(6));
        await ledger.AddExampleAsync();
        var (_, path) = await ExportExcelAsync(ledger, January);

        using var workbook = new XLWorkbook(path);
        var details = workbook.Worksheet("Rincian");
        details.Cell("C2").Value = 6_000_000;
        details.Cell("B8").Value = "Keluar";
        details.Cell("C8").Value = 4_000;
        details.Cell("E8").Value = "Makan";
        workbook.RecalculateAllFormulas();

        Assert.Equal((6_000_000, 1_300_000, 4_700_000), (Number("Ringkasan", "B4"), Number("Ringkasan", "B5"), Number("Ringkasan", "B6")));
        Assert.Equal((49_000, 1_300_000), (Number("Per kategori", "B5"), Number("Per kategori", "B7")));

        double Number(string sheet, string cell) => workbook.Worksheet(sheet).Cell(cell).GetDouble();
    }

    [Fact]
    public async Task Names_and_notes_that_mean_something_to_excel_are_only_text()
    {
        using var ledger = await CreateAsync(today: Day(6));
        string[] names = ["Makan*", "Jajan?", "~Kado~", ">100", "=1+1", "Tiket \"VIP\"", "Kopi & Teh <3"];
        foreach (var (name, i) in names.Select((name, i) => (name, i)))
        {
            var category = (await ledger.Catalog.AddCategoryAsync(name, EntryType.Expense)).Value!;
            await ledger.AddAsync(new NewEntry(Day(6), EntryType.Expense, 1_000 * (i + 1), Cash, category.Id, "=HYPERLINK(\"http://contoh\")\u0007"));
        }

        await ledger.AddAsync(ledger.Expense(6, "Makan", "Nasi \U0001F35A <b>&", Cash, 500));
        var (report, path) = await ExportExcelAsync(ledger, January);

        using var workbook = new XLWorkbook(path);
        var categories = workbook.Worksheet("Per kategori");
        Assert.Equal(
            report.Dashboard.Categories.Select(category => (category.Name, (double)category.Expense)),
            Enumerable.Range(3, 8).Select(row => (categories.Cell(row, 1).GetText(), categories.Cell(row, 2).CachedValue.GetNumber())));
        Assert.All(workbook.Worksheet("Rincian").Range("F2:F8").Cells(), cell => Assert.Equal((false, "=HYPERLINK(\"http://contoh\")"), (cell.HasFormula, cell.GetText())));
        Assert.Equal("Nasi \U0001F35A <b>&", workbook.Worksheet("Rincian").Cell("F9").GetText());

        var word = await ExportWordAsync(ledger, report);
        Assert.Contains("Kopi & Teh <3", TextOf(word), StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_word_document_has_the_same_figures_and_no_mistakes()
    {
        using var ledger = await CreateAsync(today: Day(6));
        await ledger.AddExampleAsync();
        var report = await ledger.Reports.GetAsync(January);
        var path = await ExportWordAsync(ledger, report);

        var text = TextOf(path);
        string[] expected =
        [
            "Laporan keuangan Januari 2027",
            "Sampai 6 Januari, pemasukan bulan ini Rp5.000.000 dan pengeluarannya Rp1.296.000. Sisanya Rp3.704.000, atau 74,1% dari pemasukan.",
            "Masuk\t5.000.000", "Keluar\t1.296.000", "Selisih\t3.704.000", "Rasio tabungan\t74,1%", "Rata-rata keluar per hari\t216.000",
            "Tempat tinggal\t\t1.200.000\t92,6%", "Biaya admin\t\t1.000\t0,1%", "Jumlah\t\t1.296.000\t100%",
            "Pengeluaran per hari", "Tertinggi Selasa, 5 Januari: Rp1.200.000",
            "Pengeluaran terbesar", "Sewa kamar\tTempat tinggal\t5 Jan 27\t1.200.000",
        ];
        Assert.All(expected, line => Assert.Contains(line, text, StringComparison.Ordinal));

        using var file = WordprocessingDocument.Open(path, isEditable: false);
        var pictures = file.MainDocumentPart!.Document!.Descendants<DocumentFormat.OpenXml.Drawing.Wordprocessing.Inline>().ToList();
        Assert.Equal(4 + 2, pictures.Count);
        Assert.Equal(2, pictures.Count(picture => picture.DocProperties!.Description == "Grafik: Pengeluaran per hari."));
        Assert.Equal(("LocalCashbook", "Laporan keuangan Januari 2027"), (file.PackageProperties.Creator, file.PackageProperties.Title));
    }

    [Fact]
    public async Task A_period_without_transactions_still_gives_two_complete_files()
    {
        using var ledger = await CreateAsync(today: Day(6));
        var (_, path) = await ExportExcelAsync(ledger, January);
        using var workbook = new XLWorkbook(path);
        Assert.Equal(("\u2013", 0), (workbook.Worksheet("Ringkasan").Cell("B7").CachedValue.GetText(), workbook.Worksheet("Ringkasan").Cell("B5").CachedValue.GetNumber()));
        Assert.Equal("Tidak ada pengeluaran di periode ini.", workbook.Worksheet("Per kategori").Cell("A2").GetText());

        var text = TextOf(await ExportWordAsync(ledger, await ledger.Reports.GetAsync(January)));
        Assert.Contains("Sampai 6 Januari, tidak ada pemasukan maupun pengeluaran bulan ini.", text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task What_is_in_the_trash_or_outside_the_period_is_not_in_the_report()
    {
        using var ledger = await CreateAsync(today: Day(20));
        await ledger.AddExampleAsync();
        var deleted = await ledger.TransferAsync(7, 100_000, Bank, Cash, fee: 2_500);
        await ledger.Ledger.DeleteAsync(deleted.Id);

        var report = await ledger.Reports.GetAsync(new Period(Day(2), Day(5)));
        Assert.Equal([(Day(2), 300_000), (Day(2), 1_000), (Day(3), 45_000), (Day(5), 1_200_000)], report.Lines.Select(line => (line.Date, line.Amount)));
        Assert.Equal(new Totals(0, 1_246_000), report.Dashboard.Totals);
    }

    [Fact]
    public async Task A_file_that_another_program_has_open_stays_as_it_was()
    {
        using var ledger = await CreateAsync(today: Day(6));
        var report = await ledger.Reports.GetAsync(January);

        // A folder with the name of the file cannot be replaced either, on any operating system.
        var path = _folder.Data.PathOf("LocalCashbook 2027-01.xlsx");
        Directory.CreateDirectory(path);
        await Assert.ThrowsAsync<FileInUseException>(() => ledger.Reports.ExportExcelAsync(report, path));
        Assert.Empty(_folder.FileNames);

        var missing = Path.Combine(_folder.Data.Path, "tidak ada", "laporan.docx");
        Assert.IsNotType<FileInUseException>(await Assert.ThrowsAnyAsync<IOException>(() => ledger.Reports.ExportWordAsync(report, [], missing)));
    }

    [Fact]
    public async Task A_year_with_ten_transactions_a_day_is_exported_within_five_seconds()
    {
        using var ledger = await CreateAsync(today: Day(31));
        await ledger.Vault.ChangeAsync(c => c.Execute(
            """
            WITH RECURSIVE n(i) AS (SELECT 0 UNION ALL SELECT i + 1 FROM n WHERE i < 3649)
            INSERT INTO transactions (date, type, amount, wallet_id, category_id, note)
            SELECT date('2026-01-01', '+' || (i / 10) || ' days'), 'expense', 1000 + i % 90 * 500, 1 + i % 3, 1 + i % 10, 'Belanja ke-' || i
            FROM n
            """));

        var watch = Stopwatch.StartNew();
        var (report, _) = await ExportExcelAsync(ledger, Period.YearOf(new DateOnly(2026, 1, 1)), isChecked: false);
        await ExportWordAsync(ledger, report, isChecked: false);
        Assert.Equal(3_650, report.Lines.Count);
        Assert.True(watch.Elapsed < TimeSpan.FromSeconds(5), $"It took {watch.Elapsed}.");
    }

    [Fact]
    public async Task A_locked_ledger_gives_no_report()
    {
        using var ledger = await CreateAsync();
        ledger.Vault.Lock();
        await Assert.ThrowsAsync<VaultLockedException>(() => ledger.Reports.GetAsync(January));
    }

    /// <summary>The rows of a table become one line each, with tabs between the cells.</summary>
    private static string TextOf(string path)
    {
        using var file = WordprocessingDocument.Open(path, isEditable: false);
        return string.Join('\n', file.MainDocumentPart!.Document!.Body!.Elements().Select(element => element is Table table
            ? string.Join('\n', table.Elements<TableRow>().Select(row => string.Join('\t', row.Elements<TableCell>().Select(cell => cell.InnerText.Trim()))))
            : element.InnerText));
    }

    private static void ExpectValid(OpenXmlPackage file) => Assert.Empty(
        new OpenXmlValidator(FileFormatVersions.Microsoft365).Validate(file, TestContext.Current.CancellationToken).Select(error => $"{error.Part?.Uri} {error.Path?.XPath}: {error.Description}"));

    private async Task<(Report Report, string Path)> ExportExcelAsync(OpenLedger ledger, Period period, bool isChecked = true)
    {
        var report = await ledger.Reports.GetAsync(period);
        var path = _folder.Data.PathOf("laporan.xlsx");
        await ledger.Reports.ExportExcelAsync(report, path);
        if (isChecked)
        {
            using var file = SpreadsheetDocument.Open(path, isEditable: false);
            ExpectValid(file);
        }

        return (report, path);
    }

    private async Task<string> ExportWordAsync(OpenLedger ledger, Report report, bool isChecked = true)
    {
        var path = _folder.Data.PathOf("laporan.docx");
        await ledger.Reports.ExportWordAsync(report, [Chart, Chart], path);
        if (isChecked)
        {
            using var file = WordprocessingDocument.Open(path, isEditable: false);
            ExpectValid(file);
        }

        return path;
    }
}
