using System.Text.RegularExpressions;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.VisualTree;
using LocalCashbook.App.ViewModels;
using LocalCashbook.Core.Contracts;
using LocalCashbook.Core.Reporting;
using LocalCashbook.Core.Rules;
using LocalCashbook.Core.Storage;
using static LocalCashbook.App.Tests.LedgerSteps;

namespace LocalCashbook.App.Tests;

/// <summary>The whole application is there in Indonesian and in English, and changing it needs no restart.</summary>
public partial class LanguageTests
{
    private static readonly DateOnly Thursday = new(2027, 3, 18);

    /// <summary>Names, and words that are the same in both languages. Single letters are keys, or columns in Excel.</summary>
    private static readonly HashSet<string> SharedWords =
    [
        "LocalCashbook", "Dashboard", "Bank", "wallet", "PDF", "Excel", "Backup", "Data", "Transfer", "Bahasa", "Indonesia", "English", "Ctrl",
        "Nasi", "padang", "Gado", "gado", "Martabak", "Jan", "Feb", "Mar", "Apr", "Jun", "Jul", "Sep", "Nov", "April", "September", "November",
    ];

    [AvaloniaFact]
    public async Task The_other_language_can_be_chosen_on_the_first_screen_with_only_the_keyboard()
    {
        var path = string.Empty;
        using var app = new RunningApp(folder => path = folder.Path, Thursday);
        for (var i = 0; i < 10 && app.FocusedName != "English"; i++)
        {
            app.Press(Key.Tab);
        }

        app.Press(Key.Enter);
        await app.WaitForAsync(() => app.VisibleTexts.Contains("Create a password"));
        Assert.Equal("Password, at least 10 characters", app.FocusedName);
        app.Photograph("11-first-screen");

        app.Type(RunningApp.Password);
        app.Press(Key.Enter);
        app.Type(RunningApp.Password);
        app.Press(Key.Enter);
        var setup = Assert.IsType<SetupViewModel>(app.ViewModel.Screen);
        app.Photograph("11-recovery-key");
        app.Type(Assert.IsType<RecoveryKeyStepViewModel>(setup.Current).Key.Groups[^1]);
        app.Press(Key.Enter);
        Assert.Equal("Opening balance of Bank", app.FocusedName);
        app.Type("2m");
        app.Press(Key.Enter);
        app.Press(Key.Enter);
        Assert.Equal("Opening balance of Cash", app.FocusedName);
        app.Type("200k");
        app.Photograph("11-opening-balances");
        app.Press(Key.Enter);
        await app.WaitForAsync(() => app.ViewModel.Screen is ShellViewModel && app.VisibleTexts.Contains("2,200,000"));
        app.Photograph("11-cashbook");

        // The names in the new ledger are English as well, and so is the lock screen.
        app.Click(app.Find<TextBox>("Category"));
        Assert.Equal(["Food", "Transport", "Housing"], app.Page.Draft.Suggestions.Select(choice => choice.Name).Take(3));
        app.Press(Key.Escape);
        app.Press(Key.L, RawInputModifiers.Control);
        Assert.Contains("Forgot the password? Use the recovery key", app.FindAll<Button>("Forgot the password? Use the recovery key").Select(button => button.Content));
        app.Photograph("11-locked");

        // The next time that the application starts, it still knows.
        Assert.Equal(Language.English, new Appearance(new DataFolder(path)).Language);
    }

    [AvaloniaFact]
    public async Task The_language_changes_in_the_settings_and_nothing_else_does()
    {
        using var app = await RunningApp.StartUnlockedAsync(today: Thursday);
        await RecordAsync(app, 5, "Makan", "Bakso", wallet: 3, 20_000);
        await OpenSettingsAsync(app);
        app.Find<RadioButton>("English").Focus();
        app.Press(Key.Space);
        await app.WaitForAsync(() => app.VisibleTexts.Contains("Settings") && app.FocusedName == "English");
        Assert.Equal((true, false), (app.Find<RadioButton>("English").IsChecked, app.Find<RadioButton>("Bahasa Indonesia").IsChecked));

        app.Open("Cashbook");
        await app.WaitForAsync(() => app.Page.Rows.Count == 1);
        var row = app.Page.Rows.Single();
        Assert.Equal(("Fri 5", "Food", "Bakso", "Cash", "20,000"), (row.DateText, row.Category, row.Note, row.Wallet, row.Expense));
        app.Press(Key.N, RawInputModifiers.Control);
        await app.WaitForAsync(() => app.FocusedName == "Category");
        app.Type("foo");
        app.Press(Key.Enter);
        app.Type("Fried rice");
        app.Press(Key.Enter);
        app.Type("22k");
        app.Press(Key.Enter);
        await app.WaitForAsync(() => app.Page.Rows.Count == 2);
        Assert.StartsWith("Saved.", app.Page.Message, StringComparison.Ordinal);

        // And back again, with the mouse.
        await OpenSettingsAsync(app);
        app.Click(app.Find<RadioButton>("Bahasa Indonesia"));
        await app.WaitForAsync(() => app.VisibleTexts.Contains("Pengaturan") && app.FocusedName == "Bahasa Indonesia");
        app.Open("Buku kas");
        await app.WaitForAsync(() => app.Page.Rows.Count == 2);
        Assert.Equal([("Makan", "Fried rice"), ("Makan", "Bakso")], app.Page.Rows.Select(one => (one.Category, one.Note)));
        Assert.Equal("2.158.000", app.Page.BalanceTotal);
    }

    [AvaloniaFact]
    public async Task The_language_can_change_while_a_report_is_being_read()
    {
        using var app = await RunningApp.StartUnlockedAsync();
        app.Open("Laporan");
        var page = Assert.IsType<ReportsViewModel>(app.ViewModel.Shell!.Current.Content);
        await app.WaitForAsync(() => page.Sheet is not null);
        var before = page.Sheet!.Name;

        app.Services.Appearance.Choose(Language.English);
        await page.LoadAsync();
        Assert.Equal(("Rincian", "Details"), (before, page.Sheet!.Name));
    }

    [AvaloniaFact]
    public async Task The_demo_starts_again_in_the_language_that_was_chosen_last()
    {
        using var app = new RunningApp(today: Thursday);
        await StartDemoAsync(app);
        await OpenSettingsAsync(app);

        // Faster than the sample data can be made.
        var settings = Assert.IsType<SettingsViewModel>(app.ViewModel.Shell!.Current.Content);
        settings.IsEnglish = true;
        settings.IsIndonesian = true;
        settings.IsEnglish = true;
        await app.WaitForAsync(() => !app.ViewModel.ChooseLanguageCommand.IsRunning);
        Assert.Contains("Settings", app.VisibleTexts);
        Assert.True(app.ViewModel.Shell.IsDemo);
        app.Open("Cashbook");
        await app.WaitForAsync(() => app.Page.Rows.Count > 20);
        Assert.Contains(app.Page.Rows, row => row is { Category: "Housing", Note: "Room rent" });
    }

    /// <summary>
    /// Goes through every screen twice. What both have in common can only be a name or a number, and no sentence has a
    /// piece of the other language in it.
    /// </summary>
    [AvaloniaFact]
    public async Task No_text_stays_behind_in_the_other_language()
    {
        var indonesian = await ReadEverythingAsync(Language.Indonesian);
        var english = await ReadEverythingAsync(Language.English);
        Assert.True(indonesian.Count > 300 && english.Count > 300, $"Only {indonesian.Count} and {english.Count} texts.");

        ExpectNone(english.Intersect(indonesian).Where(text => WordsIn(text).Any(word => word.Length > 1 && !SharedWords.Contains(word))));
        ExpectNone(WithAnyOf(english, "dan", "yang", "dari", "sampai", "dompet", "kategori", "transaksi", "saldo", "tanggal", "belum", "tidak", "kamu", "laporan", "kata", "hari"));
        ExpectNone(WithAnyOf(indonesian, "the", "and", "of", "is", "not", "your", "with", "until", "category", "amount", "date", "report", "password", "day"));

        static IEnumerable<string> WithAnyOf(IEnumerable<string> texts, params string[] words) =>
            texts.Where(text => WordsIn(text).Any(word => words.Contains(word, StringComparer.OrdinalIgnoreCase)));

        static void ExpectNone(IEnumerable<string> texts)
        {
            var wrong = string.Join(Environment.NewLine, texts);
            Assert.True(wrong.Length == 0, wrong);
        }
    }

    /// <summary>Every part starts in the other language, because something that is already on the screen has to change too.</summary>
    private static async Task<HashSet<string>> ReadEverythingAsync(Language language)
    {
        var texts = new HashSet<string>();
        await ReadFirstRunAsync(texts, language);
        await ReadDemoAsync(texts, language);
        await ReadOwnLedgerAsync(texts, language);
        return texts;
    }

    private static async Task ReadFirstRunAsync(HashSet<string> texts, Language language)
    {
        using var app = new RunningApp(today: Thursday, language: OtherThan(language));
        await ChooseAsync(app, language);
        var setup = Assert.IsType<SetupViewModel>(app.ViewModel.Screen);
        app.Press(Key.Enter);
        app.Press(Key.Enter);
        Read(app, texts);
        var password = Assert.IsType<PasswordStepViewModel>(setup.Current);
        password.Password = password.Repeat = RunningApp.Password;
        setup.NextCommand.Execute(null);
        app.Press(Key.Enter);
        Read(app, texts);
        var key = Assert.IsType<RecoveryKeyStepViewModel>(setup.Current).Key;
        key.LastGroup = key.Groups[^1];
        setup.NextCommand.Execute(null);
        Assert.IsType<WalletsStepViewModel>(setup.Current).AddWalletCommand.Execute(null);
        setup.NextCommand.Execute(null);
        Read(app, texts);
    }

    private static async Task ReadDemoAsync(HashSet<string> texts, Language language)
    {
        using var app = new RunningApp(today: Thursday, language: OtherThan(language));
        await StartDemoAsync(app);
        await ChooseAsync(app, language);
        app.Open(ShellStrings.Ledger);
        await app.WaitForAsync(() => app.Page.Rows.Count > 20);
        app.Page.SelectedRow = app.Page.Rows[0];
        Read(app, texts);
        app.Page.EditCommand.Execute(null);
        Read(app, texts);
        app.Press(Key.Escape);
        app.Press(Key.T, RawInputModifiers.Control);
        Read(app, texts);
        app.Press(Key.Escape);
        app.Click(app.Find<TextBox>(LedgerStrings.Category));
        Read(app, texts);
        app.Press(Key.Escape);
        app.Click(app.Find<TextBox>(LedgerStrings.Date));
        Read(app, texts);

        app.Open(ShellStrings.Dashboard);
        var dashboard = Assert.IsType<DashboardViewModel>(app.ViewModel.Shell!.Current.Content);
        var content = dashboard.Content;
        foreach (var mode in PeriodMode.Choices)
        {
            var period = dashboard.Period.Current;
            dashboard.Period.Mode = mode;
            await app.WaitForAsync(() => dashboard.Content is not null && (dashboard.Content != content || dashboard.Period.Current == period));
            content = dashboard.Content;
            Read(app, texts);
        }

        app.Open(ShellStrings.Reports);
        await app.WaitForAsync(() => app.VisibleTexts.Contains(ReportText.Title(Period.MonthOf(Thursday))));
        var reports = Assert.IsType<ReportsViewModel>(app.ViewModel.Shell.Current.Content);
        reports.IsLocked = true;
        await reports.SaveCommand.ExecuteAsync(null);
        Read(app, texts);
        reports.IsLocked = false;
        reports.IsExcel = true;
        app.Update();
        foreach (var sheet in (string[])[ReportText.Details, ReportText.PerCategory, ReportText.Overview])
        {
            app.Click(app.Find<ListBoxItem>(sheet));
            Read(app, texts);
        }

        app.Files.Choice = app.Files.PathOf("x.xlsx");
        await reports.SaveCommand.ExecuteAsync(null);
        Read(app, texts);

        app.Open(ShellStrings.Catalog);
        await app.WaitForAsync(() => app.FindAll<Button>(CatalogStrings.EditLabel("Bank")).Count == 1);
        Read(app, texts);
        app.Click(app.Find<Button>(CatalogStrings.EditLabel("Bank")));
        Read(app, texts);
        app.Press(Key.Escape);
        app.Click(app.FindAll<Button>(CatalogStrings.AddCategory)[0]);
        app.Press(Key.Enter);
        Read(app, texts);
        app.Press(Key.Escape);
        app.Click(app.Find<Button>(ReconcileStrings.Title));
        await app.WaitForAsync(() => app.ViewModel.Shell.Dialog is not null);
        Read(app, texts);
        app.Type("1");
        Read(app, texts);
        app.Press(Key.Escape);
        await OpenSettingsAsync(app);
        Read(app, texts);
    }

    private static async Task ReadOwnLedgerAsync(HashSet<string> texts, Language language)
    {
        using var app = await RunningApp.StartUnlockedAsync(today: Thursday, language: OtherThan(language));
        await RecordAsync(app, 5, StartingData.Food.Current, "Martabak", wallet: 3, 20_000);
        await ChooseAsync(app, language);
        app.Open(ShellStrings.Ledger);
        await app.WaitForAsync(() => app.Page.Rows.Count == 1);
        app.Page.SelectedRow = app.Page.Rows[0];
        await app.Page.DeleteCommand.ExecuteAsync(null);
        Read(app, texts);
        await OpenSettingsAsync(app);
        Read(app, texts);
        foreach (var question in (string[])[SettingsStrings.ChangePassword, SettingsStrings.RenewRecoveryKey, SettingsStrings.Restore, SettingsStrings.ShowTrash])
        {
            app.Find<Button>(question).Focus();
            app.Press(Key.Enter);
            await app.WaitForAsync(() => app.ViewModel.Shell!.Dialog is { } dialog && RunningApp.HasRead(dialog));
            Read(app, texts);

            // The first time, every question misses something. In the trash, this restores the only transaction.
            app.Press(Key.Enter);
            app.Press(Key.Enter);
            await app.WaitForAsync(() => app.ViewModel.Shell!.Dialog is not TrashViewModel { IsEmpty: false });
            Read(app, texts);

            // Escape does nothing for as long as something is being saved.
            await app.WaitForAsync(() =>
            {
                if (app.ViewModel.Shell!.Dialog is not null)
                {
                    app.Press(Key.Escape);
                }

                return app.ViewModel.Shell.Dialog is null;
            });
        }

        app.Press(Key.L, RawInputModifiers.Control);
        app.Press(Key.Enter);
        Read(app, texts);
        Assert.IsType<LockViewModel>(app.ViewModel.Screen).SwitchModeCommand.Execute(null);
        app.Update();
        app.Press(Key.Enter);
        Read(app, texts);
    }

    /// <summary>Everything that somebody can see, or that a screen reader says. The names inside a scroll bar come from Avalonia.</summary>
    private static void Read(RunningApp app, HashSet<string> texts)
    {
        app.Update();
        texts.UnionWith(app.VisibleTexts);
        texts.Add(app.Window.Title!);
        foreach (var control in app.Window.GetVisualDescendants().OfType<Control>().Where(control => control.IsEffectivelyVisible && !control.GetVisualAncestors().OfType<ScrollBar>().Any()))
        {
            var hidden = (string?[])[AutomationProperties.GetName(control), AutomationProperties.GetHelpText(control), ToolTip.GetTip(control) as string, (control as TextBox)?.PlaceholderText];
            texts.UnionWith(hidden.OfType<string>());
        }
    }

    private static Language OtherThan(Language language) => language == Language.English ? Language.Indonesian : Language.English;

    private static async Task ChooseAsync(RunningApp app, Language language)
    {
        await app.ViewModel.ChooseLanguageCommand.ExecuteAsync(language);
        app.Update();
        Assert.Equal(language, Languages.Current);
    }

    private static async Task StartDemoAsync(RunningApp app)
    {
        app.Click(app.Find<Button>(SetupStrings.Demo));
        await app.WaitForAsync(() => app.ViewModel.Shell is { IsDemo: true } && app.FocusedName == LedgerStrings.Category && app.Page.Rows.Count > 20);
    }

    private static async Task OpenSettingsAsync(RunningApp app)
    {
        app.Open(ShellStrings.Settings);
        await app.WaitForAsync(() => app.FindAll<RadioButton>("English").Count == 1);
    }

    private static IEnumerable<string> WordsIn(string text) => Word().Matches(text).Select(match => match.Value);

    [GeneratedRegex(@"\p{L}+")]
    private static partial Regex Word();
}
