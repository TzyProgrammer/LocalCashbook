using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Avalonia.VisualTree;
using LocalCashbook.App.ViewModels;
using LocalCashbook.App.Views;
using LocalCashbook.Core.Contracts;
using LocalCashbook.Core.Rules;
using LocalCashbook.Core.Storage;

namespace LocalCashbook.App.Tests;

/// <summary>
/// The complete application on an empty data folder: the real window, the real encryption, and a user
/// who only has a keyboard.
/// </summary>
internal sealed class RunningApp : IDisposable
{
    public const string Password = "kopi susu tiga gelas";

    private readonly DataFolder _folder = new(Directory.CreateTempSubdirectory("LocalCashbook-").FullName);

    /// <param name="prepare">Puts files in the data folder before the application starts.</param>
    /// <param name="today">The date on the clock, or 1 January 2027 when empty.</param>
    /// <param name="language">What the owner has chosen before. There is never more than one application at the same time.</param>
    public RunningApp(Action<DataFolder>? prepare = null, DateOnly? today = null, Language language = Language.Indonesian)
    {
        prepare?.Invoke(_folder);
        if (language != Language.Indonesian)
        {
            new Appearance(_folder).Choose(language);
        }

        Time = new ManualTime(today ?? new DateOnly(2027, 1, 1));
        Vault = new Vault(_folder, Time);
        AutoLock = new AutoLock(Vault, Time);

        // Without its timer, which could look at the clock right after a test has moved it by a day.
        AutoLock.Dispose();
        Services = Services.Create(Vault, _folder, Time, AutoLock, Files);
        Assert.IsType<App>(Application.Current).Follow(Services.Appearance);
        ViewModel = new MainViewModel(Services);
        Window = new MainWindow { DataContext = ViewModel };
        AutoLock.Watch(Window);
        Window.Show();
        Update();
    }

    public ManualTime Time { get; }

    public Vault Vault { get; }

    public Services Services { get; }

    public ILedger Ledger => Services.Ledger;

    public AutoLock AutoLock { get; }

    /// <summary>Answers instead of the windows of the operating system for opening and saving files.</summary>
    public FakeFiles Files { get; } = new();

    public MainViewModel ViewModel { get; }

    public MainWindow Window { get; }

    /// <summary>The page with the transactions. Only there while the ledger is unlocked.</summary>
    public LedgerViewModel Page => Assert.IsType<LedgerViewModel>(ViewModel.Shell?.Pages[0].Content);

    /// <summary>The name of the control that receives the next key press.</summary>
    public string? FocusedName => Window.FocusManager?.GetFocusedElement() is Control control ? NameOf(control) : null;

    public IEnumerable<string> VisibleTexts => TextsIn(Window);

    /// <summary>Whether a question has found everything that can be chosen in it.</summary>
    public static bool HasRead(DialogViewModel dialog) => dialog switch
    {
        TrashViewModel trash => trash.IsEmpty || trash.Rows.Count > 0,
        RestoreViewModel restore => restore.Selected is not null,
        _ => true,
    };

    /// <summary>Creates a ledger without going through the screens.</summary>
    /// <param name="today">The date on the clock, or 1 January 2027 when empty.</param>
    public static async Task<RunningApp> StartUnlockedAsync(
        string? recoveryKey = null, DateOnly? today = null, Action<DataFolder>? prepare = null, Language language = Language.Indonesian)
    {
        var app = new RunningApp(prepare, today, language);
        await app.Vault.CreateAsync(
            Password,
            recoveryKey ?? RecoveryKey.Generate(),
            [new("Bank", WalletKind.Bank, 2_000_000), new("E-wallet", WalletKind.Ewallet, 0), new(SetupStrings.DefaultCash, WalletKind.Cash, 200_000)]);
        await app.WaitForAsync(() => app.FocusedName == LedgerStrings.Category);
        return app;
    }

    /// <summary>Everything that is written in a part of the window. A sentence with colours counts as one text.</summary>
    public static IEnumerable<string> TextsIn(Visual part) => part.GetVisualDescendants().OfType<TextBlock>()
        .Where(block => block.IsEffectivelyVisible)
        .Select(block => block.Inlines is { Count: > 0 } words ? string.Concat(words.OfType<Run>().Select(word => word.Text)) : block.Text)
        .Where(text => !string.IsNullOrEmpty(text))!;

    public void Type(string text)
    {
        Window.KeyTextInput(text);
        Update();
    }

    public void Press(Key key, RawInputModifiers modifiers = RawInputModifiers.None)
    {
        Window.KeyPress(key, modifiers, PhysicalKey.None, null);
        Window.KeyRelease(key, modifiers, PhysicalKey.None, null);
        Update();
    }

    public void Click(Control control, MouseButton button = MouseButton.Left) => Click(control, new Rect(control.Bounds.Size).Center, button);

    public void Click(Control control, Point position, MouseButton button = MouseButton.Left)
    {
        var point = MoveTo(control, position);
        Window.MouseDown(point, button);
        Window.MouseUp(point, button);
        Update();
    }

    /// <returns>The same position in the window.</returns>
    public Point MoveTo(Control control, Point position)
    {
        var point = control.TranslatePoint(position, Window)!.Value;
        Window.MouseMove(point);
        Update();
        return point;
    }

    /// <summary>Goes to a page in the menu with the arrow keys.</summary>
    public void Open(string page)
    {
        var shell = ViewModel.Shell!;
        var index = shell.Pages.ToList().FindIndex(link => link.Title == page);
        Find<ListBox>(ShellStrings.Menu).ContainerFromItem(shell.Current)!.Focus();
        for (var from = shell.Pages.ToList().IndexOf(shell.Current); from != index; from += Math.Sign(index - from))
        {
            Press(index > from ? Key.Down : Key.Up);
        }

        Assert.Equal(page, shell.Current.Title);
    }

    /// <summary>Goes to a page in the menu, and waits until it has read what it shows.</summary>
    public async Task OpenAsync(string page)
    {
        Open(page);
        await WaitForAsync(() => ViewModel.Shell!.Current.Content switch
        {
            LedgerViewModel ledger => ledger.Draft.Wallets.Count > 0,
            DashboardViewModel dashboard => dashboard.Content is not null,
            ReportsViewModel reports => reports.Preview is not null,
            CatalogViewModel catalog => catalog.BalanceTotal.Length > 0,
            SettingsViewModel settings => settings.IsLoaded,
            _ => false,
        });
    }

    public T Find<T>(string name)
        where T : Control =>
        Assert.Single(FindAll<T>(name));

    public IReadOnlyList<T> FindAll<T>(string name)
        where T : Control =>
        [.. Window.GetVisualDescendants().OfType<T>().Where(control => control.IsEffectivelyVisible && NameOf(control) == name)];

    public void Update()
    {
        // Twice, because a change that is made while the window is being drawn only shows up the next time.
        for (var i = 0; i < 2; i++)
        {
            Dispatcher.UIThread.RunJobs();
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        }

        Dispatcher.UIThread.RunJobs();
    }

    public async Task WaitForAsync(Func<bool> condition)
    {
        for (var i = 0; i < 1_500 && !condition(); i++)
        {
            await Task.Delay(20);
        }

        Assert.True(condition(), "The application did not get there within thirty seconds.");
        Update();
    }

    /// <returns>The colours of all pixels in the window, to compare with those of a moment later.</returns>
    public byte[] Capture()
    {
        using var frame = Draw();
        using var pixels = frame.Lock();
        var colours = new byte[pixels.RowBytes * pixels.Size.Height];
        Marshal.Copy(pixels.Address, colours, 0, colours.Length);
        return colours;
    }

    /// <summary>Saves what the window looks like when SCREENSHOTS names a folder, as it does on GitHub.</summary>
    public void Photograph(string name)
    {
        using var frame = Draw();
        if (Environment.GetEnvironmentVariable("SCREENSHOTS") is { Length: > 0 } folder)
        {
            Directory.CreateDirectory(folder);
            using var file = File.Create(Path.Combine(folder, $"{name}.png"));
            frame.Save(file, new PngBitmapEncoderOptions());
        }
    }

    public void Dispose()
    {
        Window.Close();
        AutoLock.Dispose();
        Vault.Dispose();
        Files.Dispose();
        Directory.Delete(_folder.Path, recursive: true);
    }

    private WriteableBitmap Draw()
    {
        Update();
        var frame = Window.CaptureRenderedFrame();
        Assert.NotNull(frame);
        return frame;
    }

    private static string? NameOf(Control control) =>
        AutomationProperties.GetName(control) ?? (control as ContentControl)?.Content as string;
}
