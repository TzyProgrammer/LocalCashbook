using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using LocalCashbook.Core.Contracts;
using LocalCashbook.Core.Reporting;
using LocalCashbook.Core.Rules;

namespace LocalCashbook.App.Tests;

/// <summary>Draws the pictures in the README. Nothing in them is real, because they are taken in the demo.</summary>
public class ReadmeTests
{
    private static readonly DateOnly Today = new(2027, 3, 18);

    [AvaloniaFact]
    public async Task Every_picture_in_the_readme_can_be_drawn_again()
    {
        using var app = new RunningApp(today: Today, language: Language.English);
        app.Click(app.Find<Button>(SetupStrings.Demo));
        await app.WaitForAsync(() => app.ViewModel.Shell is { IsDemo: true } && app.FocusedName == LedgerStrings.Category && app.Page.Rows.Count > 20);
        app.Click(app.Find<Button>(CommonStrings.Close));
        app.MoveTo(app.Window, default);

        app.Type("foo");
        app.Press(Key.Enter);
        app.Type("Fried rice");
        app.Press(Key.Enter);
        app.Type("22k");
        app.Photograph("ledger");
        app.Press(Key.Escape);

        await OpenDashboardAsync();
        app.Photograph("dashboard");
        app.Open(ShellStrings.Reports);
        await app.WaitForAsync(() => app.VisibleTexts.Contains(ReportText.Title(Period.MonthOf(Today))));
        app.Photograph("reports");

        // The other theme and the other language, in one picture.
        app.Services.Appearance.Choose(Theme.Dark);
        await app.ViewModel.ChooseLanguageCommand.ExecuteAsync(Language.Indonesian);
        app.Update();
        app.Click(app.Find<Button>(CommonStrings.Close));
        app.MoveTo(app.Window, default);
        await OpenDashboardAsync();
        app.Photograph("dashboard-dark");

        async Task OpenDashboardAsync()
        {
            app.Open(ShellStrings.Dashboard);
            await app.WaitForAsync(() => app.VisibleTexts.Contains(ReportText.ExpensePerCategory));
        }
    }

    [AvaloniaFact]
    public async Task The_lock_screen_in_the_readme_can_be_drawn_again()
    {
        using var app = await RunningApp.StartUnlockedAsync(today: Today, language: Language.English);
        app.Press(Key.L, RawInputModifiers.Control);
        Assert.Equal(VaultState.Locked, app.Vault.State);
        app.Photograph("locked");
    }
}
