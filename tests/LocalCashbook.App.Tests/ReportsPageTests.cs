using System.Globalization;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.VisualTree;
using ClosedXML.Excel;
using LocalCashbook.App.Charts;
using LocalCashbook.App.ViewModels;
using LocalCashbook.App.Views;
using LocalCashbook.Core.Contracts;
using UglyToad.PdfPig;
using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.Exceptions;
using static LocalCashbook.App.Tests.LedgerSteps;

namespace LocalCashbook.App.Tests;

public class ReportsPageTests
{
    private const string Password = "teh manis";

    [AvaloniaFact]
    public async Task A_report_is_saved_and_opened_with_only_the_keyboard()
    {
        using var app = await StartAsync();
        var page = await OpenReportsAsync(app);
        Assert.Contains("Laporan keuangan Maret 2027", app.VisibleTexts);
        Assert.Contains("Sampai 18 Maret, pemasukan bulan ini Rp5.850.000 dan pengeluarannya Rp1.370.000. Sisanya Rp4.480.000, atau 76,6% dari pemasukan.", app.VisibleTexts);
        Assert.Contains("Siapa pun yang memegang filenya bisa membaca isinya.", app.VisibleTexts);
        app.Photograph("6-laporan-pdf");

        app.Files.Choice = app.Files.PathOf("LocalCashbook 2027-03.pdf");
        TabTo(app, "Simpan laporan PDF");
        app.Press(Key.Enter);
        await app.WaitForAsync(() => page.HasSaved);
        Assert.Equal(["LocalCashbook 2027-03.pdf"], app.Files.Asked);
        Assert.StartsWith("Tersimpan sebagai LocalCashbook 2027-03.pdf di folder ", page.Message, StringComparison.Ordinal);
        Assert.Equal("Simpan laporan PDF", app.FocusedName);

        app.Press(Key.Tab);
        Assert.Equal("Buka file", app.FocusedName);
        app.Press(Key.Enter);
        Assert.Equal([app.Files.Choice], app.Files.Shown);
    }

    /// <summary>Also the amounts, which are drawn with digits of one width, and the labels in the charts.</summary>
    [AvaloniaFact]
    public async Task Every_word_of_the_preview_can_be_found_in_the_file()
    {
        using var app = await StartAsync();
        await OpenReportsAsync(app);
        using var file = PdfDocument.Open(await SaveAsync(app, "laporan.pdf"));
        Assert.Equal(("Laporan keuangan Maret 2027", "LocalCashbook"), (file.Information.Title, file.Information.Author));

        var pages = app.Window.GetVisualDescendants().OfType<ReportPageView>().ToList();
        Assert.Equal(pages.Count, file.NumberOfPages);
        foreach (var (page, i) in pages.Select((page, i) => (page, i)))
        {
            Assert.Equal(PageSize.A4, file.GetPage(i + 1).Size);
            var text = WithoutSpaces(file.GetPage(i + 1).Text);
            var words = RunningApp.TextsIn(page).ToList();
            Assert.Contains("LocalCashbook", words);
            Assert.Contains($"Halaman {i + 1} dari {pages.Count}", words);
            Assert.All(words, word => Assert.Contains(WithoutSpaces(word), text, StringComparison.Ordinal));
        }

        Assert.Contains("500rb", file.GetPages().SelectMany(page => page.GetWords()).Select(word => word.Text));

        // Lines and letters, and not a picture that gets blurred on paper.
        Assert.All(file.GetPages(), page => Assert.Empty(page.GetImages()));
    }

    [AvaloniaFact]
    public async Task A_long_report_goes_on_on_the_next_page()
    {
        using var app = await StartAsync();
        for (var i = 1; i <= 34; i++)
        {
            var name = $"Kategori yang ke-{i} dengan nama yang panjang";
            Assert.Null((await app.Services.Catalog.AddCategoryAsync(name, EntryType.Expense)).Reason);
            await RecordAsync(app, 1 + (i % 18), name, string.Join(' ', Enumerable.Repeat("Catatan yang tidak muat dalam satu baris", i > 30 ? 5 : 1)), wallet: 1, 1_000_000 + i);
        }

        await OpenReportsAsync(app);
        var pages = app.Window.GetVisualDescendants().OfType<ReportPageView>().ToList();
        Assert.Equal(4, pages.Count);
        foreach (var page in pages)
        {
            // Nothing ends up below the page, or on top of the footer.
            var blocks = page.GetVisualDescendants().OfType<ItemsControl>().First();
            var lowest = blocks.GetVisualDescendants().OfType<TextBlock>().Max(text => text.TranslatePoint(new(0, text.Bounds.Height), page)!.Value.Y);
            var footer = page.GetVisualDescendants().OfType<TextBlock>().Single(text => text.Text == "LocalCashbook");
            Assert.True(lowest < footer.TranslatePoint(default, page)!.Value.Y, $"The page is written on until {lowest}.");
            Assert.All(page.GetVisualDescendants().OfType<TextBlock>().Where(text => text.IsEffectivelyVisible), text => Assert.True(text.DesiredSize.Height - text.Margin.Top - text.Margin.Bottom >= text.TextLayout.Height - 0.5, text.Text));
        }

        // The table has its heading again, and its total is never alone.
        var second = RunningApp.TextsIn(pages[1].GetVisualDescendants().OfType<ItemsControl>().First()).ToList();
        Assert.Equal(["Kategori", "Nominal", "Bagian"], second.Take(3));
        Assert.StartsWith("Kategori yang ke-", second[3], StringComparison.Ordinal);
        app.Photograph("6-laporan-panjang");
        using var file = PdfDocument.Open(await SaveAsync(app, "panjang.pdf"));
        Assert.Equal(4, file.NumberOfPages);
    }

    [AvaloniaFact]
    public async Task A_report_can_be_locked_with_a_password_with_only_the_keyboard()
    {
        using var app = await StartAsync();
        var page = await OpenReportsAsync(app);
        TabTo(app, "Kunci dengan kata sandi");
        app.Press(Key.Space);
        Assert.Contains("Aktif", app.VisibleTexts);

        TabTo(app, "Kata sandi laporan, minimal 8 karakter");
        app.Type("teh");
        app.Press(Key.Enter);
        Assert.Equal("Ulangi kata sandi laporan", app.FocusedName);
        app.Type("teh");
        app.Press(Key.Enter);
        Assert.Equal(("Kata sandi laporan minimal 8 karakter.", true, "Kata sandi laporan, minimal 8 karakter"), (page.Message, page.IsProblem, app.FocusedName));
        app.Photograph("6-laporan-kata-sandi");

        app.Type(Password);
        Assert.Empty(page.Message);
        app.Press(Key.Tab);
        app.Type("teh panas");
        app.Press(Key.Enter);
        Assert.Equal(("Kedua kata sandi belum sama.", "Ulangi kata sandi laporan"), (page.Message, app.FocusedName));
        Assert.Empty(app.Files.Asked);

        app.Type(Password);
        app.Files.Choice = app.Files.PathOf("terkunci.pdf");
        app.Press(Key.Enter);
        await app.WaitForAsync(() => page.HasSaved);
        Assert.StartsWith("Tersimpan dan terkunci sebagai terkunci.pdf di folder ", page.Message, StringComparison.Ordinal);
        app.Photograph("6-laporan-terkunci");

        Assert.Throws<PdfDocumentEncryptedException>(() => PdfDocument.Open(app.Files.Choice));
        using var file = PdfDocument.Open(app.Files.Choice, new ParsingOptions { Password = Password });
        Assert.Contains("Rp5.850.000", file.GetPage(1).Text, StringComparison.Ordinal);

        // The same password for the other kind of file, without typing it again.
        app.Click(app.Find<RadioButton>("Excel"));
        app.Files.Choice = app.Files.PathOf("terkunci.xlsx");
        app.Click(app.Find<Button>("Simpan laporan Excel"));
        await app.WaitForAsync(() => page.HasSaved);
        Assert.ThrowsAny<Exception>(() => new XLWorkbook(app.Files.Choice));
    }

    [AvaloniaFact]
    public async Task The_password_is_forgotten_when_the_page_is_left()
    {
        using var app = await StartAsync();
        var page = await OpenReportsAsync(app);
        app.Click(app.Find<ToggleButton>("Kunci dengan kata sandi"));
        (page.Password, page.Repeat) = (Password, Password);
        app.Open("Dashboard");
        Assert.Equal((string.Empty, string.Empty, true), (page.Password, page.Repeat, page.IsLocked));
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
        Assert.Single(app.Window.GetVisualDescendants().OfType<MonthlyChart>(), chart => AutomationProperties.GetName(chart)!.StartsWith("Grafik: Per bulan", StringComparison.Ordinal));
        await SaveThisAsync("LocalCashbook 2027.pdf");

        page.Period.Mode = PeriodMode.Choices[2];
        (page.Period.FromInput, page.Period.ToInput) = ("5 mar", "6 mar");
        page.Period.ApplyRangeCommand.Execute(null);
        await app.WaitForAsync(() => app.VisibleTexts.Contains("Laporan keuangan 5 sampai 6 Maret 2027"));
        await SaveThisAsync("LocalCashbook 2027-03-05 sampai 2027-03-06.pdf");

        // Nothing was recorded in January, which is worth a report too.
        page.Period.Mode = PeriodMode.Choices[0];
        page.Period.PreviousCommand.Execute(null);
        page.Period.PreviousCommand.Execute(null);
        await app.WaitForAsync(() => app.VisibleTexts.Contains("Tidak ada pemasukan maupun pengeluaran bulan ini."));
        app.Photograph("6-laporan-kosong");
        await SaveThisAsync("LocalCashbook 2027-01.pdf");

        async Task SaveThisAsync(string name)
        {
            using var file = PdfDocument.Open(await SaveAsync(app, name));
            Assert.Equal(name, app.Files.Asked[^1]);
            Assert.Contains("Halaman1dari", WithoutSpaces(file.GetPage(1).Text), StringComparison.Ordinal);
        }
    }

    [AvaloniaFact]
    public async Task A_file_that_is_still_open_in_another_program_is_explained()
    {
        using var app = await StartAsync();
        var page = await OpenReportsAsync(app);

        // A folder with the name of the file cannot be replaced either.
        app.Files.Choice = app.Files.PathOf("laporan.pdf");
        Directory.CreateDirectory(app.Files.Choice);
        app.Click(app.Find<Button>("Simpan laporan PDF"));
        await app.WaitForAsync(() => page.IsProblem);
        Assert.Equal("laporan.pdf sedang terbuka di program lain. Tutup dulu di sana, lalu simpan lagi.", page.Message);

        app.Files.Choice = app.Files.PathOf(Path.Combine("tidak ada", "laporan.pdf"));
        app.Click(app.Find<Button>("Simpan laporan PDF"));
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
        app.Files.Choice = app.Files.PathOf("laporan.pdf");
        app.Files.InBetween = app.Vault.Lock;
        app.Click(app.Find<Button>("Simpan laporan PDF"));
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

    /// <summary>A PDF has no spaces, only letters that stand further apart.</summary>
    private static string WithoutSpaces(string text) => string.Concat(text.Where(sign => !char.IsWhiteSpace(sign)));

    /// <returns>Where the file is.</returns>
    private static async Task<string> SaveAsync(RunningApp app, string name)
    {
        app.Files.Choice = app.Files.PathOf(name);
        app.Click(app.Find<Button>("Simpan laporan PDF"));
        await app.WaitForAsync(() => ((ReportsViewModel)app.ViewModel.Shell!.Current.Content).HasSaved);
        return app.Files.Choice;
    }

    private static void TabTo(RunningApp app, string name)
    {
        for (var i = 0; i < 14 && app.FocusedName != name; i++)
        {
            app.Press(Key.Tab);
        }

        Assert.Equal(name, app.FocusedName);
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
}
