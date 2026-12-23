using Avalonia;
using Avalonia.Headless;
using LocalCashbook.App.Tests;

[assembly: AvaloniaTestApplication(typeof(TestApplication))]

namespace LocalCashbook.App.Tests;

/// <summary>Runs the real application without a screen, but with the real drawing engine.</summary>
public static class TestApplication
{
    public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<App>()
        .UseSkia()
        .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false });
}
