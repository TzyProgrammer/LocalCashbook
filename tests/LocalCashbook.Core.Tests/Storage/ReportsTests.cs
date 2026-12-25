using ClosedXML.Excel;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Validation;
using LocalCashbook.Core.Contracts;
using LocalCashbook.Core.Rules;
using LocalCashbook.Core.Storage;
using LocalCashbook.Core.Tests.Reporting;
using static LocalCashbook.Core.Tests.OpenLedger;

namespace LocalCashbook.Core.Tests.Storage;

public sealed class ReportsTests : IDisposable
{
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
    }

    [Fact]
    public async Task A_locked_workbook_opens_with_the_password_and_with_nothing_else()
    {
        using var ledger = await CreateAsync(today: Day(6));
        await ledger.AddExampleAsync();
        var report = await ledger.Reports.GetAsync(January);
        var path = _folder.Data.PathOf("terkunci.xlsx");
        await ledger.Reports.ExportExcelAsync(report, path, "teh manis 2027");

        // Without the password it is not even a workbook, and nothing in it can be read.
        Assert.ThrowsAny<Exception>(() => new XLWorkbook(path));
        Assert.Null(ExcelKey.Open(path, "teh manis 2026"));

        using var content = new MemoryStream(ExcelKey.Open(path, "teh manis 2027")!);
        using (var file = SpreadsheetDocument.Open(content, isEditable: false))
        {
            ExpectValid(file);
        }

        using var workbook = new XLWorkbook(content);
        Assert.Equal(5_000_000, workbook.Worksheet("Ringkasan").Cell("B4").CachedValue.GetNumber());
        Assert.Equal(["terkunci.xlsx"], _folder.FileNames);
    }

    [Fact]
    public async Task A_report_in_english_adds_up_too()
    {
        Languages.Keep(Language.English);
        using var ledger = await CreateAsync(today: Day(6));
        await ledger.AddAsync(ledger.Income(1, "Salary", "January salary", Bank, 5_000_000));
        await ledger.TransferAsync(2, 300_000, Bank, Ewallet, fee: 1_000, note: "Top up");
        await ledger.AddAsync(ledger.Expense(5, "Housing", "Rent", Bank, 1_200_000));
        var (_, path) = await ExportExcelAsync(ledger, January);

        using var workbook = new XLWorkbook(path);
        Assert.Equal(["Summary", "Per category", "Details"], workbook.Worksheets.Select(sheet => sheet.Name));
        var overview = workbook.Worksheet("Summary");
        Assert.Equal("Financial report for January 2027", overview.Cell("A1").GetText());
        Assert.Equal([5_000_000, 1_201_000, 3_799_000], overview.Range("B4:B6").Cells().Select(cell => cell.CachedValue.GetNumber()));
        Assert.Equal(("Bank fees", 1_000), (workbook.Worksheet("Per category").Cell("A4").GetText(), workbook.Worksheet("Per category").Cell("B4").CachedValue.GetNumber()));
        Assert.Equal("Bank to E-wallet", workbook.Worksheet("Details").Cell("D3").GetText());
    }

    /// <summary>Half a file in another language would add up the wrong lines.</summary>
    [Fact]
    public async Task A_file_stays_in_the_language_in_which_it_was_started()
    {
        using var ledger = await CreateAsync(today: Day(6));
        await ledger.AddExampleAsync();
        var report = await ledger.Reports.GetAsync(January);
        var path = _folder.Data.PathOf("laporan.xlsx");
        var saving = ledger.Reports.ExportExcelAsync(report, path);
        Languages.Keep(Language.English);
        await saving;

        using var workbook = new XLWorkbook(path);
        Assert.Equal(["Ringkasan", "Per kategori", "Rincian"], workbook.Worksheets.Select(sheet => sheet.Name));
        Assert.Equal(1_296_000, workbook.Worksheet("Ringkasan").Cell("B5").CachedValue.GetNumber());
    }

    [Fact]
    public async Task A_period_without_transactions_still_gives_a_complete_file()
    {
        using var ledger = await CreateAsync(today: Day(6));
        var (_, path) = await ExportExcelAsync(ledger, January);
        using var workbook = new XLWorkbook(path);
        Assert.Equal(("\u2013", 0), (workbook.Worksheet("Ringkasan").Cell("B7").CachedValue.GetText(), workbook.Worksheet("Ringkasan").Cell("B5").CachedValue.GetNumber()));
        Assert.Equal("Tidak ada pengeluaran di periode ini.", workbook.Worksheet("Per kategori").Cell("A2").GetText());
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

        var missing = Path.Combine(_folder.Data.Path, "tidak ada", "laporan.pdf");
        Assert.IsNotType<FileInUseException>(await Assert.ThrowsAnyAsync<IOException>(() => ledger.Reports.ExportPdfAsync([1, 2, 3], missing)));
    }

    [Fact]
    public async Task A_locked_ledger_gives_no_report()
    {
        using var ledger = await CreateAsync();
        ledger.Vault.Lock();
        await Assert.ThrowsAsync<VaultLockedException>(() => ledger.Reports.GetAsync(January));
    }

    private static void ExpectValid(OpenXmlPackage file) => Assert.Empty(
        new OpenXmlValidator(FileFormatVersions.Microsoft365).Validate(file, TestContext.Current.CancellationToken).Select(error => $"{error.Part?.Uri} {error.Path?.XPath}: {error.Description}"));

    private async Task<(Report Report, string Path)> ExportExcelAsync(OpenLedger ledger, Period period)
    {
        var report = await ledger.Reports.GetAsync(period);
        var path = _folder.Data.PathOf("laporan.xlsx");
        await ledger.Reports.ExportExcelAsync(report, path);
        using var file = SpreadsheetDocument.Open(path, isEditable: false);
        ExpectValid(file);
        return (report, path);
    }
}
