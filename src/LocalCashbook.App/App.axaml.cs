using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using LocalCashbook.App.ViewModels;
using LocalCashbook.App.Views;
using LocalCashbook.Core.Storage;

namespace LocalCashbook.App;

public sealed class App : Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            Start(desktop);
        }

        base.OnFrameworkInitializationCompleted();
    }

    private static void Start(IClassicDesktopStyleApplicationLifetime desktop)
    {
        var folder = DataFolder.Default;
        var instance = InstanceLock.TryAcquire(folder);
        if (instance is null)
        {
            desktop.MainWindow = new AlreadyOpenWindow();
            return;
        }

        var vault = new Vault(folder);
        var autoLock = new AutoLock(vault, TimeProvider.System);
        var window = new MainWindow { DataContext = new MainViewModel(vault, new Catalog(vault), folder, TimeProvider.System) };
        autoLock.Watch(window);

        desktop.MainWindow = window;
        desktop.Exit += (_, _) =>
        {
            autoLock.Dispose();
            vault.Dispose();
            instance.Dispose();
        };
    }
}
