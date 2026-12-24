using System.Globalization;
using System.Runtime.InteropServices;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using ClosedXML.Excel;
using DocumentFormat.OpenXml.Drawing.Wordprocessing;
using DocumentFormat.OpenXml.Packaging;
using LocalCashbook.App.ViewModels;
using LocalCashbook.Core.Contracts;
using static LocalCashbook.App.Tests.LedgerSteps;

namespace LocalCashbook.App.Tests;

public class ReportsPageTests
{
    [AvaloniaFact]
    public async Task A_report_for_word_is_saved_and_opened_with_only_the_keyboard()
    {
        using var app = await StartAsync();
        var page = await OpenReportsAsync(app);
        Assert.Contains("Laporan keuangan Maret 2027", app.VisibleTexts);
        Assert.Contains("Sampai 18 Maret, pemasukan bulan ini Rp5.850.000 dan pengeluarannya Rp1.370.000. Sisanya Rp4.480.000, atau 76,6% dari pemasukan.", app.VisibleTexts);
        app.Photograph("6-laporan-word");

        app.Files.Choice = app.Files.PathOf("LocalCashbook 2027-03.docx");
        await TabToAsync(app, "Simpan laporan Word");
        app.Press(Key.Enter);
        await app.WaitForAsync(() => page.HasSaved);
        Assert.Equal(["LocalCashbook 2027-03.docx"], app.Files.Asked);
        Assert.StartsWith("Tersimpan sebagai LocalCashbook 2027-03.docx di folder ", page.Message, StringComparison.Ordinal);
        Assert.Equal("Simpan laporan Word", app.FocusedName);

        app.Press(Key.Tab);
        Assert.Equal("Buka file", app.FocusedName);
        app.Press(Key.Enter);
        Assert.Equal([app.Files.Choice], app.Files.Shown);

        using var file = WordprocessingDocument.Open(app.Files.Choice, isEditable: false);
        var body = file.MainDocumentPart!.Document!.Body!;
        Assert.Contains("Rp5.850.000", body.InnerText, StringComparison.Ordinal);

        // Two charts, and a bar for each category. They were drawn without a window, but do have their colours.
        var pictures = body.Descendants<Inline>().Where(picture => picture.DocProperties!.Description!.Value!.StartsWith("Grafik:", StringComparison.Ordinal)).ToList();
        Assert.Equal(["Grafik: Pengeluaran per hari.", "Grafik: Saldo 6.680.000."], pictures.Select(picture => picture.DocProperties!.Description!.Value![..(picture.DocProperties.Description.Value!.IndexOf(". ", StringComparison.Ordinal) + 1)]));
        var charts = file.MainDocumentPart.ImageParts.Select(part => ColoursIn(part.GetStream())).Where(colours => colours.Count > 1).ToList();
        Assert.Equal(2, charts.Count);
        Assert.Contains(charts, colours => colours.Contains(0xBE1E2D));
        Assert.All(charts, colours => Assert.Contains(0x17203A, colours));
    }

    /// <summary>Every cell on the screen is compared with the cell at the same place in the file.</summary>
    [AvaloniaFact]
    public async Task The_preview_of_excel_shows_what_is_in_the_file()
    {
        using var app = await StartAsync();
        var page = await OpenReportsAsync(app);
        app.Click(app.Find<RadioButton>("Excel"));
        app.Photograph("6-laporan-excel");
        Assert.Contains("Lembar Rincian memuat 5 transaksi. Nominalnya tersimpan sebagai angka, jadi bisa dihitung ulang di Excel.", app.VisibleTexts);

        app.Files.Choice = app.Files.PathOf("laporan.xlsx");
        app.Click(app.Find<Button>("Simpan laporan Excel"));
        await app.WaitForAsync(() => page.HasSaved);
        using var workbook = new XLWorkbook(app.Files.Choice);
        Assert.Equal(workbook.Worksheets.Select(sheet => sheet.Name), page.Preview!.Sheets.Select(sheet => sheet.Name));
        var cells = 0;
        foreach (var sheet in page.Preview.Sheets)
        {
            for (var row = 0; row < sheet.Rows.Count; row++)
            {
                for (var column = 0; column < sheet.Rows[row].Cells.Count; column++, cells++)
                {
                    var cell = workbook.Worksheet(sheet.Name).Cell(row + 1, column + 1);
                    Assert.Equal(TextOf(cell), sheet.Rows[row].Cells[column].Text);
                }
            }

            Assert.True(workbook.Worksheet(sheet.Name).LastRowUsed()!.RowNumber() <= sheet.Rows.Count);
        }

        Assert.True(cells > 80);
    }

    [AvaloniaFact]
    public async Task Every_kind_of_period_has_a_preview_and_a_file()
    {
        using var app = await StartAsync();
        var page = await OpenReportsAsync(app);

        page.Period.Mode = PeriodMode.Choices[1];
        await app.WaitForAsync(() => app.VisibleTexts.Contains("Laporan keuangan tahun 2027"));
        Assert.Contains("Masuk dan keluar per bulan, dalam juta", app.VisibleTexts);
        Assert.Contains("Tahun", app.VisibleTexts);
        await SaveAsync("LocalCashbook 2027.docx");

        page.Period.Mode = PeriodMode.Choices[2];
        (page.Period.FromInput, page.Period.ToInput) = ("5 mar", "6 mar");
        page.Period.ApplyRangeCommand.Execute(null);
        await app.WaitForAsync(() => app.VisibleTexts.Contains("Laporan keuangan 5 sampai 6 Maret 2027"));
        await SaveAsync("LocalCashbook 2027-03-05 sampai 2027-03-06.docx");

        // Nothing was recorded in January, which is worth a report too.
        page.Period.Mode = PeriodMode.Choices[0];
        page.Period.PreviousCommand.Execute(null);
        page.Period.PreviousCommand.Execute(null);
        await app.WaitForAsync(() => app.VisibleTexts.Contains("Tidak ada pemasukan maupun pengeluaran bulan ini."));
        app.Photograph("6-laporan-kosong");
        await SaveAsync("LocalCashbook 2027-01.docx");

        async Task SaveAsync(string name)
        {
            app.Files.Choice = app.Files.PathOf(name);
            app.Click(app.Find<Button>("Simpan laporan Word"));
            await app.WaitForAsync(() => page.HasSaved);
            Assert.Equal(name, app.Files.Asked[^1]);
            Assert.True(new FileInfo(app.Files.Choice).Length > 5_000);
        }
    }

    [AvaloniaFact]
    public async Task A_file_that_is_still_open_in_another_program_is_explained()
    {
        using var app = await StartAsync();
        var page = await OpenReportsAsync(app);

        // A folder with the name of the file cannot be replaced either.
        app.Files.Choice = app.Files.PathOf("laporan.docx");
        Directory.CreateDirectory(app.Files.Choice);
        app.Click(app.Find<Button>("Simpan laporan Word"));
        await app.WaitForAsync(() => page.IsProblem);
        Assert.Equal("laporan.docx sedang terbuka di program lain. Tutup dulu di sana, lalu simpan lagi.", page.Message);

        app.Files.Choice = app.Files.PathOf(Path.Combine("tidak ada", "laporan.docx"));
        app.Click(app.Find<Button>("Simpan laporan Word"));
        await app.WaitForAsync(() => page.Message.StartsWith("Laporan belum tersimpan", StringComparison.Ordinal));
        app.Photograph("6-laporan-gagal");

        app.Files.Choice = null;
        app.Click(app.Find<RadioButton>("Excel"));
        app.Click(app.Find<Button>("Simpan laporan Excel"));
        Assert.Equal((string.Empty, false), (page.Message, page.HasSaved));
    }

    [AvaloniaFact]
    public async Task Nothing_is_written_when_the_app_locks_itself_while_a_file_is_being_chosen()
    {
        using var app = await StartAsync();
        await OpenReportsAsync(app);
        app.Files.Choice = app.Files.PathOf("laporan.docx");
        app.Files.InBetween = app.Vault.Lock;
        app.Click(app.Find<Button>("Simpan laporan Word"));
        await Task.Delay(500, TestContext.Current.CancellationToken);
        app.Update();
        Assert.IsType<LockViewModel>(app.ViewModel.Screen);
        Assert.False(File.Exists(app.Files.Choice));
    }

    private static async Task<RunningApp> StartAsync()
    {
        var app = await RunningApp.StartUnlockedAsync(today: new DateOnly(2027, 3, 18));
        await RecordAsync(app, 1, "Gaji", "Gaji Maret", wallet: 1, 5_850_000, EntryType.Income);
        await RecordAsync(app, 5, "Tempat tinggal", "Sewa kamar", wallet: 1, 1_200_000);
        await RecordAsync(app, 6, "Makan", "Bakso", wallet: 3, 20_000);
        await RecordAsync(app, 18, "Belanja", "Belanja mingguan", wallet: 1, 150_000);
        Assert.Null((await app.Ledger.AddTransferAsync(new NewTransfer(new DateOnly(2027, 3, 18), 300_000, 1, 2, 0, "Isi e-wallet"))).Reason);
        return app;
    }

    private static async Task<ReportsViewModel> OpenReportsAsync(RunningApp app)
    {
        app.Open("Laporan");
        var page = Assert.IsType<ReportsViewModel>(app.ViewModel.Shell!.Current.Content);
        await app.WaitForAsync(() => page.Preview is not null);
        return page;
    }

    private static async Task TabToAsync(RunningApp app, string name)
    {
        for (var i = 0; i < 12 && app.FocusedName != name; i++)
        {
            app.Press(Key.Tab);
        }

        Assert.Equal(name, app.FocusedName);
        await Task.CompletedTask;
    }

    /// <summary>What Excel writes in the cell on a computer in Indonesia.</summary>
    private static string TextOf(IXLCell cell)
    {
        var indonesian = new CultureInfo(string.Empty)
        {
            NumberFormat = { NumberGroupSeparator = ".", NumberDecimalSeparator = "," },
            DateTimeFormat = { DateSeparator = "/" },
        };
        return cell.GetFormattedString(indonesian);
    }

    private static HashSet<int> ColoursIn(Stream png)
    {
        using var content = new MemoryStream();
        png.CopyTo(content);
        content.Position = 0;
        using var picture = WriteableBitmap.Decode(content);
        using var pixels = picture.Lock();
        var bytes = new byte[pixels.RowBytes * pixels.Size.Height];
        Marshal.Copy(pixels.Address, bytes, 0, bytes.Length);
        var isBlueFirst = pixels.Format == PixelFormats.Bgra8888;
        var colours = new HashSet<int>();
        for (var i = 0; i < bytes.Length; i += 4)
        {
            Assert.Equal(byte.MaxValue, bytes[i + 3]);
            colours.Add(isBlueFirst ? (bytes[i + 2] << 16) | (bytes[i + 1] << 8) | bytes[i] : (bytes[i] << 16) | (bytes[i + 1] << 8) | bytes[i + 2]);
        }

        return colours;
    }
}
