using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using LocalCashbook.App.ViewModels;
using LocalCashbook.App.Views;
using LocalCashbook.Core.Storage;

namespace LocalCashbook.App;

public sealed class App : Application
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);

        // The menu that Avalonia opens after a right click in a text field would be in English.
        Resources["StringTextFlyoutCutText"] = CommonStrings.Cut;
        Resources["StringTextFlyoutCopyText"] = CommonStrings.Copy;
        Resources["StringTextFlyoutPasteText"] = CommonStrings.Paste;
    }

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
            desktop.MainWindow = new AlreadyOpenWindow { RequestedThemeVariant = new Appearance(folder).Variant };
            return;
        }

        var time = TimeProvider.System;
        var vault = new Vault(folder, time);
        var autoLock = new AutoLock(vault, time);
        var window = new MainWindow();
        window.DataContext = new MainViewModel(Services.Create(vault, folder, time, autoLock, new WindowFiles(window)));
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
