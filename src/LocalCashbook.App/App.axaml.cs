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

    /// <summary>Keeps the menu that Avalonia opens after a right click in a text field in the language of the rest.</summary>
    internal void Follow(Appearance appearance)
    {
        TranslateMenu();
        appearance.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(Appearance.Language))
            {
                TranslateMenu();
            }
        };
    }

    private void Start(IClassicDesktopStyleApplicationLifetime desktop)
    {
        var folder = DataFolder.Default;
        var instance = InstanceLock.TryAcquire(folder);
        if (instance is null)
        {
            var appearance = new Appearance(folder);
            desktop.MainWindow = new AlreadyOpenWindow { RequestedThemeVariant = appearance.Variant };
            return;
        }

        var time = TimeProvider.System;
        var vault = new Vault(folder, time);
        var autoLock = new AutoLock(vault, time);
        var window = new MainWindow();
        var services = Services.Create(vault, folder, time, autoLock, new WindowFiles(window));
        window.DataContext = new MainViewModel(services);
        autoLock.Watch(window);

        Follow(services.Appearance);

        desktop.MainWindow = window;
        desktop.Exit += (_, _) =>
        {
            autoLock.Dispose();
            vault.Dispose();
            instance.Dispose();
        };
    }

    private void TranslateMenu()
    {
        Resources["StringTextFlyoutCutText"] = CommonStrings.Cut;
        Resources["StringTextFlyoutCopyText"] = CommonStrings.Copy;
        Resources["StringTextFlyoutPasteText"] = CommonStrings.Paste;
    }
}
