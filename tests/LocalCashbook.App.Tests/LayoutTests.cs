using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.VisualTree;
using LocalCashbook.App.ViewModels;
using LocalCashbook.Core.Contracts;
using LocalCashbook.Core.Storage;
using static LocalCashbook.App.Tests.LedgerSteps;

namespace LocalCashbook.App.Tests;

/// <summary>What has to be true for every screen, whatever is on it.</summary>
public class LayoutTests
{
    /// <summary>The amounts are as large as they get in practice: hundreds of millions of rupiah.</summary>
    [AvaloniaTheory]
    [InlineData(1280, 860)]
    [InlineData(1100, 700)]
    public async Task No_amount_is_ever_cut_off(double width, double height)
    {
        using var app = await RunningApp.StartUnlockedAsync(today: new DateOnly(2027, 3, 18));
        app.Window.Width = width;
        app.Window.Height = height;
        await RecordAsync(app, new DateOnly(2027, 2, 5), "Gaji", "Gaji Februari", wallet: 1, 888_888_888, EntryType.Income);
        await RecordAsync(app, new DateOnly(2027, 2, 6), "Tagihan dan internet", "Listrik", wallet: 1, 222_222_222);
        await RecordAsync(app, 5, "Gaji", "Gaji Maret", wallet: 1, 999_999_999, EntryType.Income);
        await RecordAsync(app, 6, "Tagihan dan internet", "Belanja mingguan", wallet: 1, 666_666_666);
        await RecordAsync(app, 7, "Tempat tinggal", "Sewa kamar", wallet: 1, 199_999_999);

        foreach (var page in app.ViewModel.Shell!.Pages.Where(page => page.Content is not ComingSoonViewModel))
        {
            app.Open(page.Title);
            await app.WaitForAsync(() => AmountsOf(app).Count >= 9);
            app.Photograph($"9-{page.Title}-{width}");
            ExpectWhole(app);
        }

        app.Click(app.Find<Button>("Ubah Bank"));
        app.Press(Key.Enter);
        app.Type("999.999.999");
        ExpectWhole(app);
        app.Press(Key.Escape);

        app.Click(app.Find<Button>("Samakan saldo"));
        await app.WaitForAsync(() => app.ViewModel.Shell.Dialog is not null);
        app.Type("1");
        app.Photograph($"9-Samakan-{width}");
        ExpectWhole(app);
    }

    [AvaloniaTheory]
    [InlineData(1280, 860)]
    [InlineData(1100, 700)]
    public async Task Everything_that_can_be_used_is_within_reach(double width, double height)
    {
        using var app = await RunningApp.StartUnlockedAsync(today: new DateOnly(2027, 3, 18));
        app.Window.Width = width;
        app.Window.Height = height;
        await RecordAsync(app, 5, "Makan", "Bakso", wallet: 3, 20_000);
        app.Page.SelectedRow = app.Page.Rows[0];

        foreach (var page in app.ViewModel.Shell!.Pages)
        {
            app.Open(page.Title);
            await Task.Delay(100, TestContext.Current.CancellationToken);
            app.Update();
            foreach (var control in app.Window.GetVisualDescendants().OfType<Control>().Where(c => c is (Button and not RepeatButton) or TextBox or ComboBox && c.IsEffectivelyVisible))
            {
                var corner = control.TranslatePoint(new Point(control.Bounds.Width, control.Bounds.Height), app.Window)!.Value;
                var canScroll = control.FindAncestorOfType<ScrollViewer>() is { } scroller && scroller.Classes.Contains("page");
                Assert.True(corner.X <= width && (canScroll || corner.Y <= height), $"{control} {control.Name} ends at {corner}.");
                Assert.True(control.Bounds.Width >= 34, $"{control} {control.Name} is only {control.Bounds.Width} wide.");
            }
        }
    }

    /// <summary>Goes through a screen with Tab, and compares every stop with the same screen without the keyboard.</summary>
    [AvaloniaFact]
    public async Task The_control_that_has_the_keyboard_can_always_be_recognized()
    {
        using (var first = new RunningApp())
        {
            ExpectVisibleFocus(first, "Kata sandi");
        }

        using var app = await RunningApp.StartUnlockedAsync(today: new DateOnly(2027, 3, 18));
        await RecordAsync(app, 5, "Makan", "Bakso", wallet: 3, 20_000);
        foreach (var page in app.ViewModel.Shell!.Pages.Where(page => page.Content is not ComingSoonViewModel))
        {
            app.Open(page.Title);
            await Task.Delay(100, TestContext.Current.CancellationToken);
            app.Update();
            ExpectVisibleFocus(app, page.Title);
        }

        app.Click(app.Find<Button>("Samakan saldo"));
        await app.WaitForAsync(() => app.ViewModel.Shell.Dialog is not null);
        ExpectVisibleFocus(app, "Samakan saldo");
        app.Press(Key.L, RawInputModifiers.Control);
        ExpectVisibleFocus(app, "Terkunci");
    }

    [AvaloniaFact]
    public async Task A_long_page_scrolls_from_anywhere_with_the_keyboard()
    {
        using var app = await RunningApp.StartUnlockedAsync(today: new DateOnly(2027, 3, 18));
        app.Window.Height = 700;
        await RecordAsync(app, 5, "Makan", "Bakso", wallet: 3, 20_000);
        foreach (var title in (string[])["Dashboard", "Dompet dan kategori"])
        {
            app.Open(title);
            await app.WaitForAsync(() => Scroller()?.Extent.Height > Scroller()?.Viewport.Height);
            app.Press(Key.PageDown);
            Assert.True(Scroller()!.Offset.Y > 0, title);
            app.Press(Key.PageUp);
            Assert.Equal(0, Scroller()!.Offset.Y);
        }

        ScrollViewer? Scroller() => app.Window.GetVisualDescendants().OfType<ScrollViewer>().SingleOrDefault(one => one.Classes.Contains("page"));
    }

    private static List<TextBlock> AmountsOf(RunningApp app) =>
        [.. app.Window.GetVisualDescendants().OfType<TextBlock>().Where(text => text.IsEffectivelyVisible && (text.Classes.Contains("amount") || text.Classes.Contains("figure")))];

    private static void ExpectWhole(RunningApp app)
    {
        app.Update();
        Assert.All(AmountsOf(app), text =>
        {
            Assert.DoesNotContain(text.TextLayout.TextLines, line => line.HasCollapsed || line.HasOverflowed);
            var parent = text.GetVisualParent<Control>()!;
            Assert.True(text.DesiredSize.Width <= parent.Bounds.Width + 0.5, $"{text.Text} is cut off.");
        });
    }

    private static void ExpectVisibleFocus(RunningApp app, string screen)
    {
        var focus = app.Window.FocusManager!;
        var seen = new HashSet<IInputElement>();
        app.Press(Key.Tab);
        while (focus.GetFocusedElement() is { } element && seen.Add(element))
        {
            var with = app.Capture();
            var name = app.FocusedName;
            focus.Focus(null, NavigationMethod.Unspecified, KeyModifiers.None);
            var changes = CountChanges(with, app.Capture());
            Assert.True(changes > 400, $"{screen}: {element} {name} looks the same with and without the keyboard.");
            element.Focus(NavigationMethod.Tab);
            app.Press(Key.Tab);
        }

        Assert.True(seen.Count >= 3, $"{screen} only has {seen.Count} stops.");
    }

    /// <summary>Counts the colour values that are clearly different. A ring of two pixels wide has hundreds of them.</summary>
    private static int CountChanges(byte[] before, byte[] after)
    {
        var count = 0;
        for (var i = 0; i < before.Length; i++)
        {
            count += Math.Abs(before[i] - after[i]) > 32 ? 1 : 0;
        }

        return count;
    }
}
