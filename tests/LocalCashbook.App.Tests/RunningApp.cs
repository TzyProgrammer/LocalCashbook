using Avalonia.Automation;
using Avalonia.Controls;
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
    public RunningApp(Action<DataFolder>? prepare = null)
    {
        prepare?.Invoke(_folder);
        Vault = new Vault(_folder, Time);
        AutoLock = new AutoLock(Vault, Time);
        Ledger = new Ledger(Vault, Time);
        ViewModel = new MainViewModel(Vault, Ledger, new Catalog(Vault), _folder, Time);
        Window = new MainWindow { DataContext = ViewModel };
        AutoLock.Watch(Window);
        Window.Show();
        Update();
    }

    public ManualTime Time { get; } = new();

    public Vault Vault { get; }

    public Ledger Ledger { get; }

    public AutoLock AutoLock { get; }

    public MainViewModel ViewModel { get; }

    public MainWindow Window { get; }

    /// <summary>The page with the transactions. Only there while the ledger is unlocked.</summary>
    public LedgerViewModel Page => Assert.IsType<LedgerViewModel>(ViewModel.Shell?.Pages[0].Content);

    /// <summary>The name of the control that receives the next key press.</summary>
    public string? FocusedName => Window.FocusManager?.GetFocusedElement() is Control control ? NameOf(control) : null;

    public IEnumerable<string> VisibleTexts => Window.GetVisualDescendants().OfType<TextBlock>()
        .Where(text => text.IsEffectivelyVisible && !string.IsNullOrEmpty(text.Text))
        .Select(text => text.Text!);

    /// <summary>Creates a ledger without going through the screens.</summary>
    /// <param name="today">The date on the clock, or 1 January 2027 when empty.</param>
    public static async Task<RunningApp> StartUnlockedAsync(string? recoveryKey = null, DateOnly? today = null)
    {
        var app = new RunningApp();
        app.Time.Advance(TimeSpan.FromDays((today ?? app.Time.Today()).DayNumber - app.Time.Today().DayNumber));
        await app.Vault.CreateAsync(
            Password,
            recoveryKey ?? RecoveryKey.Generate(),
            [new("Bank", WalletKind.Bank, 2_000_000), new("E-wallet", WalletKind.Ewallet, 0), new("Tunai", WalletKind.Cash, 200_000)]);
        await app.WaitForAsync(() => app.FocusedName == "Kategori");
        return app;
    }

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

    public T Find<T>(string name)
        where T : Control =>
        Window.GetVisualDescendants().OfType<T>().Single(control => control.IsEffectivelyVisible && NameOf(control) == name);

    public void Update()
    {
        Dispatcher.UIThread.RunJobs();
        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        Dispatcher.UIThread.RunJobs();
    }

    public async Task WaitForAsync(Func<bool> condition)
    {
        for (var i = 0; i < 500 && !condition(); i++)
        {
            await Task.Delay(20);
        }

        Assert.True(condition(), "The application did not get there within ten seconds.");
        Update();
    }

    /// <summary>Saves what the window looks like when SCREENSHOTS names a folder, as it does on GitHub.</summary>
    public void Photograph(string name)
    {
        Update();
        using var frame = Window.CaptureRenderedFrame();
        Assert.NotNull(frame);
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
        Directory.Delete(_folder.Path, recursive: true);
    }

    private static string? NameOf(Control control) =>
        AutomationProperties.GetName(control) ?? (control as ContentControl)?.Content as string;
}
