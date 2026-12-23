using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.VisualTree;
using LocalCashbook.App.ViewModels;
using LocalCashbook.Core.Contracts;
using LocalCashbook.Core.Storage;

namespace LocalCashbook.App.Tests;

public class LedgerPageTests
{
    private static readonly DateOnly Thursday = new(2027, 3, 18);

    [AvaloniaFact]
    public async Task Ten_transactions_can_be_recorded_with_only_the_keyboard()
    {
        using var app = await StartAsync();
        Assert.Equal("Buku kas masih kosong. Tulis transaksi pertamamu di baris kuning, misalnya Makan 25rb.", app.Page.Message);
        app.Photograph("4-buku-kas-kosong");

        // Income: the category already says in which column the amount belongs.
        await ChangeDateAsync(app, "1", "Sen 1");
        app.Type("gaj");
        app.Press(Key.Enter);
        app.Type("Gaji Maret");
        app.Press(Key.Enter);
        Assert.Equal("Nominal masuk", app.FocusedName);
        app.Type("5jt");
        Assert.Equal("Masuk Rp5.000.000 ke Bank. Tekan Enter atau Simpan.", app.Page.Message);
        await SaveAsync(app);
        Assert.Equal("Tersimpan. Gaji Maret, masuk Rp5.000.000.", app.Page.Message);

        // The date and the wallet stay, so only what changes has to be typed.
        await WriteAsync(app, "tempat", "Sewa kamar", "1,2jt");
        await ChangeDateAsync(app, "2", "Sel 2");
        await TransferAsync(app, "500rb", "1rb");
        Assert.Equal("Tersimpan. Isi E-wallet, Rp500.000, biaya Rp1.000.", app.Page.Message);
        await WriteAsync(app, "makan", "Nasi padang", "25rb", wallet: Key.Down);
        await WriteAsync(app, "mak", "Kopi susu", "18000");
        await ChangeDateAsync(app, "18", "Kam 18");
        await WriteAsync(app, "trans", "Bensin", "30.000", wallet: Key.Down);
        await WriteAsync(app, "belanja", "Belanja mingguan", "128.500");
        await WriteAsync(app, "sos", string.Empty, "50rb");
        await WriteAsync(app, "lain", "Parkir", "Rp 5.000");

        Assert.Equal("10 transaksi", app.Page.CountText);
        Assert.Equal(("5.000.000", "1.457.500", "5.742.500"), (app.Page.IncomeTotal, app.Page.ExpenseTotal, app.Page.BalanceTotal));
        Assert.Equal([5_299_000, 457_000, -13_500], (await new Catalog(app.Vault).GetWalletsAsync()).Select(wallet => wallet.Balance));
        app.Photograph("4-buku-kas");
    }

    [AvaloniaFact]
    public async Task Holding_enter_too_long_does_not_save_twice()
    {
        using var app = await StartAsync();
        app.Type("makan");
        app.Press(Key.Enter);
        app.Press(Key.Enter);
        app.Type("25rb");

        // The second one arrives while the first is still being written.
        app.Press(Key.Enter);
        app.Press(Key.Enter);
        await app.WaitForAsync(() => app.Page.CanUndo && !app.Page.SaveCommand.IsRunning);

        Assert.Single((await app.Ledger.GetAsync(new LedgerFilter(Period.Everything))).Rows);
        Assert.Equal("Tersimpan. Makan, keluar Rp25.000.", app.Page.Message);
    }

    [AvaloniaFact]
    public async Task What_is_missing_is_explained_and_the_keyboard_goes_there()
    {
        using var app = await StartAsync();

        // The first Enter shows the categories, and the arrow keys choose one.
        app.Press(Key.Enter);
        Assert.Equal(["Makan", "Transportasi", "Tempat tinggal", "Tagihan dan internet", "Belanja", "Kesehatan"], app.Page.Draft.Suggestions);
        app.Photograph("4-saran-kategori");
        app.Press(Key.Down);
        app.Press(Key.Down);
        app.Press(Key.Up);
        app.Press(Key.Enter);
        Assert.Equal(("Transportasi", "Catatan"), (app.Page.Draft.CategoryInput, app.FocusedName));

        app.Press(Key.Enter);
        app.Press(Key.Enter);
        Expect(app, "Tulis nominal di kolom Masuk atau Keluar.", "Nominal keluar");
        app.Type("dua puluh");
        app.Press(Key.Enter);
        Expect(app, "Nominal tidak terbaca.", "Nominal keluar");
        app.Photograph("4-nominal-tidak-terbaca");

        // An amount on the wrong side is not moved silently, because one of the two is a mistake.
        app.Page.Draft.IncomeInput = "20rb";
        Assert.Empty(app.Page.Draft.ExpenseInput);
        await app.Page.SaveCommand.ExecuteAsync(null);
        app.Update();
        Expect(app, "Transportasi adalah kategori pengeluaran.", "Nominal keluar");
        app.Page.Draft.CategoryInput = "gaji";
        app.Type("20rb");
        app.Press(Key.Enter);
        Expect(app, "Gaji adalah kategori pemasukan.", "Nominal masuk");

        app.Page.Draft.CategoryInput = string.Empty;
        await app.Page.SaveCommand.ExecuteAsync(null);
        app.Update();
        Expect(app, "Pilih kategori dulu", "Kategori");
        app.Type("pajak");
        app.Press(Key.Enter);
        Expect(app, "Kategori \"pajak\" belum ada.", "Kategori");

        app.Find<TextBox>("Tanggal").Focus();
        app.Press(Key.A, RawInputModifiers.Control);
        app.Type("19");
        app.Press(Key.Enter);
        Expect(app, "Jumat, 19 Maret belum terjadi.", "Tanggal");
        app.Type("kapan-kapan");
        app.Press(Key.Enter);
        Expect(app, "Tanggal tidak terbaca.", "Tanggal");
        Assert.Empty(app.Page.Rows);
    }

    [AvaloniaFact]
    public async Task A_transaction_is_changed_in_the_yellow_line_and_changed_back_with_undo()
    {
        using var app = await StartAsync();
        await RecordAsync(app, 5, "Makan", "Bakso", wallet: 3, 20_000);
        await RecordAsync(app, 6, "Makan", "Soto", wallet: 3, 15_000);
        Assert.Equal(1, app.Page.Draft.Wallet?.Id);

        // Tab leaves the yellow line for the newest transaction, and Enter opens it.
        app.Find<TextBox>("Nominal keluar").Focus();
        app.Press(Key.Tab);
        Assert.Equal("Soto, Rp15.000, Sabtu, 6 Maret.", app.Page.Message);
        app.Press(Key.Down);
        Assert.Equal("Bakso, Rp20.000, Jumat, 5 Maret.", app.Page.Message);
        app.Photograph("4-baris-dipilih");
        app.Press(Key.Enter);
        Assert.Equal("Nominal keluar", app.FocusedName);
        Assert.Equal(("Jum 5", "Makan", "Bakso", "Tunai"), (app.Page.Draft.DateInput, app.Page.Draft.CategoryInput, app.Page.Draft.Note, app.Page.Draft.Wallet?.Name));
        Assert.True(app.Page.Rows[1].IsEdited);
        app.Photograph("4-mengubah");

        app.Type("22rb");
        Assert.Equal("2.163.000", app.Page.BalancePreview);
        await SaveAsync(app);
        Assert.Equal(["15.000", "22.000"], app.Page.Rows.Select(row => row.Expense));

        // The date and the wallet are the ones from before the change.
        Assert.Equal(("Kam 18", 1L), (app.Page.Draft.DateInput, app.Page.Draft.Wallet?.Id));

        app.Press(Key.Z, RawInputModifiers.Control);
        await app.WaitForAsync(() => app.Page.Message == "Dibatalkan. Buku kas kembali seperti semula.");
        Assert.Equal(["15.000", "20.000"], app.Page.Rows.Select(row => row.Expense));
        Assert.False(app.Page.CanUndo);
    }

    [AvaloniaFact]
    public async Task Escape_leaves_a_change_and_everything_else_as_it_was()
    {
        using var app = await StartAsync();
        await RecordAsync(app, 5, "Hadiah", "Angpao", wallet: 2, 100_000, EntryType.Income);

        app.Page.SelectedRow = app.Page.Rows[0];
        app.Page.EditCommand.Execute(null);
        app.Update();
        Assert.Equal("Nominal masuk", app.FocusedName);
        app.Type("1jt");
        app.Press(Key.Escape);

        Assert.False(app.Page.Draft.IsEditing);
        Assert.False(app.Page.Rows[0].IsEdited);
        Assert.Equal(("Kam 18", string.Empty, string.Empty), (app.Page.Draft.DateInput, app.Page.Draft.CategoryInput, app.Page.Draft.IncomeInput));
        Assert.Equal("100.000", app.Page.Rows[0].Income);

        // Escape also closes the suggestions, without touching what was typed.
        app.Type("mak");
        Assert.True(app.Page.Draft.IsChoosing);
        app.Press(Key.Escape);
        Assert.Equal((false, "mak"), (app.Page.Draft.IsChoosing, app.Page.Draft.CategoryInput));
        app.Press(Key.Tab);
        Assert.Equal(("Makan", "Catatan"), (app.Page.Draft.CategoryInput, app.FocusedName));
    }

    [AvaloniaFact]
    public async Task A_transfer_and_its_fee_are_changed_and_deleted_as_one()
    {
        using var app = await StartAsync();
        await app.Ledger.AddTransferAsync(new NewTransfer(new DateOnly(2027, 3, 2), 500_000, 1, 2, 1_000, "Isi e-wallet"));
        await app.Page.LoadAsync();
        Assert.Equal(["Biaya transfer", "Isi e-wallet, Rp500.000"], app.Page.Rows.Select(row => row.Note));

        // The fee leads to its transfer, also when the filter hides that.
        app.Page.TypeFilter = TypeOption.Choices.Single(option => option.Type == EntryType.Expense);
        await app.WaitForAsync(() => app.Page.Rows.Count == 1);
        app.Page.SelectedRow = app.Page.Rows[0];
        Assert.StartsWith("Biaya admin ini satu paket dengan transfernya", app.Page.Message, StringComparison.Ordinal);
        app.Page.EditCommand.Execute(null);
        await app.WaitForAsync(() => app.FocusedName == "Nominal transfer");
        Assert.Equal(("500.000", "1.000", "Bank ke E-wallet"), (app.Page.Draft.TransferInput, app.Page.Draft.FeeInput, app.Page.Draft.Route?.Text));
        app.Page.TypeFilter = TypeOption.Choices[0];
        await app.WaitForAsync(() => app.Page.Rows.Count == 2);

        app.Type("300rb");
        app.Press(Key.Enter);
        app.Press(Key.Delete);
        await SaveAsync(app);
        Assert.Equal("Isi e-wallet, Rp300.000", Assert.Single(app.Page.Rows).Note);
        app.Press(Key.Z, RawInputModifiers.Control);
        await app.WaitForAsync(() => app.Page.Rows.Count == 2);

        app.Find<ListBox>("Daftar transaksi").ContainerFromIndex(0)!.Focus(NavigationMethod.Tab);
        app.Press(Key.Delete);
        await app.WaitForAsync(() => app.Page.CanUndo);
        Assert.Equal("Transfer dihapus bersama biaya adminnya.", app.Page.Message);
        Assert.Empty(app.Page.Rows);
        app.Press(Key.Z, RawInputModifiers.Control);
        await app.WaitForAsync(() => app.Page.Rows.Count == 2);
    }

    [AvaloniaFact]
    public async Task A_search_looks_in_every_month()
    {
        using var app = await StartAsync();
        await RecordAsync(app, 5, "Makan", "Bakso", wallet: 3, 20_000);
        await RecordAsync(app, 6, "Makan", "Soto", wallet: 3, 15_000);
        await app.Ledger.AddAsync(new NewEntry(new DateOnly(2026, 12, 31), EntryType.Expense, 30_000, 3, 1, "Bakso tahun baru"));

        app.Press(Key.F, RawInputModifiers.Control);
        Assert.Equal("Cari transaksi", app.FocusedName);
        app.Type("bakso");
        await app.WaitForAsync(() => app.Page.CountText == "2 transaksi");
        Assert.Equal(["5 Mar 27", "31 Des 26"], app.Page.Rows.Select(row => row.DateText));
        Assert.Equal(("Semua bulan", "sesuai saringan", "50.000", string.Empty), (app.Page.PeriodText, app.Page.ScopeText, app.Page.ExpenseTotal, app.Page.BalanceTotal));
        Assert.False(app.Page.PreviousMonthCommand.CanExecute(null));
        app.Photograph("4-pencarian");

        // Enter goes to the results, where the arrow keys and Enter work as usual.
        app.Press(Key.Enter);
        Assert.Equal("Bakso, Rp20.000, Jumat, 5 Maret.", app.Page.Message);
        app.Press(Key.Down);
        Assert.StartsWith("Bakso tahun baru", app.Page.Message, StringComparison.Ordinal);

        app.Press(Key.F, RawInputModifiers.Control);
        app.Type("bakso kuah");
        await app.WaitForAsync(() => app.Page.Rows.Count == 0);
        Assert.StartsWith("Tidak ada transaksi yang cocok.", app.Page.Message, StringComparison.Ordinal);
        app.Press(Key.Escape);
        await app.WaitForAsync(() => app.Page.Rows.Count == 2);
        Assert.Equal(("Maret 2027", "Kategori"), (app.Page.PeriodText, app.FocusedName));
    }

    [AvaloniaFact]
    public async Task Filters_change_the_lines_the_balances_and_the_totals()
    {
        using var app = await StartAsync();
        await RecordAsync(app, 1, "Gaji", "Gaji Maret", wallet: 1, 5_000_000, EntryType.Income);
        await app.Ledger.AddTransferAsync(new NewTransfer(new DateOnly(2027, 3, 2), 500_000, 1, 2, 1_000, "Isi e-wallet"));
        await RecordAsync(app, 5, "Makan", "Bakso", wallet: 2, 20_000);
        app.Page.Draft.ExpenseInput = "5rb";
        Assert.Equal("7.174.000", app.Page.BalancePreview);

        app.Page.WalletFilter = app.Page.WalletFilters[2];
        await app.WaitForAsync(() => app.Page.Rows.Count == 2);
        Assert.Equal(["480.000", "500.000"], app.Page.Rows.Select(row => row.Balance));
        Assert.Equal(("0", "20.000", "480.000", "sesuai saringan"), (app.Page.IncomeTotal, app.Page.ExpenseTotal, app.Page.BalanceTotal, app.Page.ScopeText));

        // The yellow line still says Bank, so it changes nothing in the wallet on the screen.
        Assert.Equal("480.000", app.Page.BalancePreview);

        app.Page.WalletFilter = app.Page.WalletFilters[0];
        app.Page.TypeFilter = TypeOption.Choices.Single(option => option.Type == EntryType.Transfer);
        await app.WaitForAsync(() => app.Page.Rows.Count == 1);
        Assert.Equal((string.Empty, string.Empty), (app.Page.BalanceTotal, app.Page.BalancePreview));

        // A new line is always shown, even when the filter would have hidden it.
        app.Page.StartEntryCommand.Execute(null);
        app.Update();
        app.Page.Draft.ExpenseInput = string.Empty;
        await WriteAsync(app, "mak", "Soto", "15rb");
        Assert.Contains(app.Page.Rows, row => row.Note == "Soto");
        Assert.Equal((null, null), (app.Page.TypeFilter?.Type, app.Page.WalletFilter?.Id));
    }

    [AvaloniaFact]
    public async Task The_page_follows_the_month_and_the_date_that_is_typed()
    {
        using var app = await StartAsync();
        Assert.False(app.Page.NextMonthCommand.CanExecute(null));

        app.Page.PreviousMonthCommand.Execute(null);
        Assert.Equal(("Februari 2027", "Min 28"), (app.Page.PeriodText, app.Page.Draft.DateInput));
        await ChangeDateAsync(app, "14", "Min 14");
        await WriteAsync(app, "mak", "Bakso", "20rb");
        Assert.Equal(("Min 14", "sampai Minggu, 28 Februari"), (app.Page.Rows.Single().DateText, app.Page.ScopeText));

        app.Page.NextMonthCommand.Execute(null);
        await app.WaitForAsync(() => app.Page.Rows.Count == 0);
        Assert.Equal(("Maret 2027", "Kam 18", "2.180.000"), (app.Page.PeriodText, app.Page.Draft.DateInput, app.Page.BalanceTotal));

        // A date in another month takes the page along, so the new line does not seem to disappear.
        await ChangeDateAsync(app, "3/1", "3 Jan 27");
        await WriteAsync(app, "mak", "Soto", "15rb");
        Assert.Equal(("Januari 2027", "Min 3"), (app.Page.PeriodText, app.Page.Draft.DateInput));
        Assert.Equal("Soto", app.Page.Rows.Single().Note);
    }

    [AvaloniaFact]
    public async Task The_shortcuts_work_on_every_page()
    {
        using var app = await StartAsync();
        var shell = app.ViewModel.Shell!;

        foreach (var (key, field) in new[] { (Key.N, "Kategori"), (Key.T, "Nominal transfer"), (Key.F, "Cari transaksi") })
        {
            shell.Current = shell.Pages[3];
            app.Update();
            app.Press(key, RawInputModifiers.Control);
            await app.WaitForAsync(() => app.FocusedName == field);
            Assert.Equal(shell.Pages[0], shell.Current);
        }

        // The same key switches back to an ordinary transaction.
        Assert.True(app.Page.Draft.IsTransfer);
        app.Press(Key.T, RawInputModifiers.Control);
        Assert.False(app.Page.Draft.IsTransfer);
        Assert.Equal("Kategori", app.FocusedName);
    }

    [AvaloniaFact]
    public async Task The_list_of_wallets_opens_and_closes_without_leaving_the_line()
    {
        using var app = await StartAsync();
        app.Type("mak");
        app.Press(Key.Enter);
        app.Press(Key.Tab);
        app.Press(Key.Down, RawInputModifiers.Alt);
        var wallets = app.Find<ComboBox>("Dompet");
        Assert.True(wallets.IsDropDownOpen);

        // Escape only closes the list. Enter takes the wallet that was chosen, and the next one goes on to the amount.
        app.Press(Key.Escape);
        Assert.Equal((false, "Makan", "Dompet"), (wallets.IsDropDownOpen, app.Page.Draft.CategoryInput, app.FocusedName));
        app.Press(Key.Down, RawInputModifiers.Alt);
        app.Press(Key.Down);
        app.Press(Key.Enter);
        Assert.Equal((false, "E-wallet", "Dompet"), (wallets.IsDropDownOpen, app.Page.Draft.Wallet?.Name, app.FocusedName));
        app.Press(Key.Enter);
        Assert.Equal("Nominal keluar", app.FocusedName);
    }

    [AvaloniaFact]
    public async Task The_mouse_can_do_the_same()
    {
        using var app = await StartAsync();
        await RecordAsync(app, 5, "Makan", "Bakso", wallet: 3, 20_000);

        app.Type("t");
        Click(app, app.Find<ListBox>("Saran kategori").ContainerFromIndex(1)!);
        Assert.Equal((app.Page.Draft.Suggestions[0], "Catatan"), (app.Page.Draft.CategoryInput, app.FocusedName));

        // The first click in the date selects it, so typing replaces it.
        Click(app, app.Find<TextBox>("Tanggal"));
        app.Type("17");
        app.Press(Key.Tab);
        Assert.Equal("Rab 17", app.Page.Draft.DateInput);

        var row = app.Find<ListBox>("Daftar transaksi").ContainerFromIndex(0)!;
        Click(app, row);
        Assert.Equal(app.Page.Rows[0], app.Page.SelectedRow);
        Click(app, row);
        Assert.Null(app.Page.SelectedRow);

        Click(app, app.Find<Button>("Transfer antardompet"));
        Assert.Equal("Nominal transfer", app.FocusedName);
        app.Type("50rb");
        app.Photograph("4-transfer");
        Click(app, app.Find<Button>("Simpan"));
        await app.WaitForAsync(() => app.Page.CanUndo);
        Assert.Equal("Isi E-wallet, Rp50.000", app.Page.Rows[0].Note);
        Click(app, app.Find<Button>("Urungkan"));
        await app.WaitForAsync(() => app.Page.Rows.Count == 1);
    }

    [AvaloniaFact]
    public async Task Nothing_that_was_typed_or_done_survives_locking()
    {
        using var app = await StartAsync();
        await WriteAsync(app, "mak", "Bakso", "20rb");
        app.Type("mak");
        app.Press(Key.Enter);
        app.Type("Rahasia");

        app.Press(Key.L, RawInputModifiers.Control);
        app.Type(RunningApp.Password);
        app.Press(Key.Enter);
        await app.WaitForAsync(() => app.FocusedName == "Kategori");

        Assert.Equal((string.Empty, string.Empty, false), (app.Page.Draft.CategoryInput, app.Page.Draft.Note, app.Page.CanUndo));
        Assert.Equal("Bakso", app.Page.Rows.Single().Note);
        Assert.StartsWith("Baris kuning siap diisi.", app.Page.Message, StringComparison.Ordinal);
    }

    [AvaloniaFact]
    public async Task A_full_disk_does_not_lose_what_was_typed()
    {
        using var app = await StartAsync();
        await app.Vault.QueryAsync(connection => connection.Execute("PRAGMA max_page_count = 1"));

        app.Type("mak");
        app.Press(Key.Enter);
        app.Page.Draft.Note = new string('x', 20_000);
        app.Page.Draft.ExpenseInput = "20rb";
        await app.Page.SaveCommand.ExecuteAsync(null);

        Assert.StartsWith("Belum tersimpan karena datanya gagal ditulis.", app.Page.Message, StringComparison.Ordinal);
        Assert.Equal(("Makan", "20rb"), (app.Page.Draft.CategoryInput, app.Page.Draft.ExpenseInput));
        Assert.Empty(app.Page.Rows);
    }

    [AvaloniaFact]
    public async Task A_long_month_only_draws_the_lines_that_are_visible()
    {
        using var app = await StartAsync();
        await app.Vault.ChangeAsync(connection => connection.Execute(
            """
            WITH RECURSIVE n(i) AS (SELECT 0 UNION ALL SELECT i + 1 FROM n WHERE i < 499)
            INSERT INTO transactions (date, type, amount, wallet_id, category_id, note)
            SELECT date('2027-03-01', '+' || (i % 18) || ' days'), 'expense', 1000, 1, 1, 'Jajan ' || i FROM n
            """));
        await app.Page.LoadAsync();
        app.Update();

        var list = app.Find<ListBox>("Daftar transaksi");
        Assert.InRange(list.GetVisualDescendants().OfType<ListBoxItem>().Count(), 10, 40);

        // A line that was saved far down the list is scrolled into view.
        await ChangeDateAsync(app, "1", "Sen 1");
        await WriteAsync(app, "mak", "Paling bawah", "5rb");
        Assert.Contains("Paling bawah", app.VisibleTexts);
    }

    [AvaloniaFact]
    public async Task Lists_and_menus_have_the_font_and_the_language_of_the_rest()
    {
        using var app = await StartAsync();

        // The menu that Avalonia itself opens after a right click in a text field.
        var note = app.Find<TextBox>("Catatan");
        Click(app, note, MouseButton.Right);
        var menu = Assert.IsType<MenuFlyout>(note.ContextFlyout);
        Assert.Equal(["Potong", "Salin", "Tempel"], menu.Items.OfType<MenuItem>().Select(item => item.Header));
        menu.Hide();

        app.Find<TextBox>("Kategori").Focus();
        app.Type("t");
        Assert.True(app.Page.Draft.IsChoosing);
        Assert.All(
            app.Window.GetVisualDescendants().OfType<TextBlock>().Where(text => text.IsEffectivelyVisible),
            text => Assert.Equal("Plus Jakarta Sans", text.FontFamily.Name));
    }

    [AvaloniaTheory]
    [InlineData(1280, 860)]
    [InlineData(1100, 700)]
    public async Task Everything_fits_in_the_window(double width, double height)
    {
        using var app = await StartAsync();
        await RecordAsync(app, 5, "Makan", "Bakso", wallet: 3, 20_000);
        app.Window.Width = width;
        app.Window.Height = height;
        app.Page.SelectedRow = app.Page.Rows[0];
        app.Update();

        foreach (var control in app.Window.GetVisualDescendants().OfType<Control>().Where(c => c is Button or TextBox or ComboBox && c.IsEffectivelyVisible))
        {
            var corner = control.TranslatePoint(new Point(control.Bounds.Width, control.Bounds.Height), app.Window)!.Value;
            Assert.True(corner.X <= width && corner.Y <= height, $"{control} {control.Name} ends at {corner}.");
            Assert.True(control.Bounds.Width >= 36, $"{control} {control.Name} is only {control.Bounds.Width} wide.");
        }
    }

    private static Task<RunningApp> StartAsync() => RunningApp.StartUnlockedAsync(today: Thursday);

    private static void Expect(RunningApp app, string message, string field)
    {
        Assert.StartsWith(message, app.Page.Message, StringComparison.Ordinal);
        Assert.Equal((true, field), (app.Page.IsProblem, app.FocusedName));
    }

    /// <summary>Writes one line from the category to the amount, like a person who never touches the mouse.</summary>
    /// <param name="wallet">Pressed in the list of wallets, which Enter normally skips.</param>
    private static async Task WriteAsync(RunningApp app, string category, string note, string amount, Key? wallet = null)
    {
        Assert.Equal("Kategori", app.FocusedName);
        app.Type(category);
        app.Press(Key.Enter);
        Assert.Equal("Catatan", app.FocusedName);
        app.Type(note);
        if (wallet is { } key)
        {
            app.Press(Key.Tab);
            Assert.Equal("Dompet", app.FocusedName);
            app.Press(key);
        }

        app.Press(Key.Enter);
        app.Type(amount);
        await SaveAsync(app);
    }

    private static async Task TransferAsync(RunningApp app, string amount, string fee)
    {
        app.Press(Key.T, RawInputModifiers.Control);
        app.Type(amount);
        app.Press(Key.Enter);
        Assert.Equal("Biaya admin", app.FocusedName);
        app.Type(fee);
        await SaveAsync(app);
    }

    private static async Task ChangeDateAsync(RunningApp app, string typed, string shown)
    {
        app.Find<TextBox>("Kategori").Focus();
        app.Press(Key.Tab, RawInputModifiers.Shift);
        Assert.Equal("Tanggal", app.FocusedName);
        app.Type(typed);
        app.Press(Key.Enter);
        Assert.Equal((shown, "Kategori"), (app.Page.Draft.DateInput, app.FocusedName));
        await Task.CompletedTask;
    }

    private static async Task SaveAsync(RunningApp app)
    {
        app.Press(Key.Enter);
        await app.WaitForAsync(() => app.Page.CanUndo && app.FocusedName == "Kategori");
        Assert.StartsWith("Tersimpan.", app.Page.Message, StringComparison.Ordinal);
    }

    private static async Task RecordAsync(
        RunningApp app, int day, string category, string note, long wallet, long amount, EntryType type = EntryType.Expense)
    {
        var categories = await new Catalog(app.Vault).GetCategoriesAsync(includeArchived: false);
        var id = categories.Single(c => c.Name == category && c.Type == type).Id;
        Assert.Null((await app.Ledger.AddAsync(new NewEntry(new DateOnly(2027, 3, day), type, amount, wallet, id, note))).Reason);
        await app.Page.LoadAsync();
        app.Page.Draft.Wallet = app.Page.Draft.Wallets[0];
        app.Update();
    }

    private static void Click(RunningApp app, Control control, MouseButton button = MouseButton.Left)
    {
        var middle = control.TranslatePoint(control.Bounds.WithX(0).WithY(0).Center, app.Window)!.Value;
        app.Window.MouseMove(middle);
        app.Window.MouseDown(middle, button);
        app.Window.MouseUp(middle, button);
        app.Update();
    }
}
