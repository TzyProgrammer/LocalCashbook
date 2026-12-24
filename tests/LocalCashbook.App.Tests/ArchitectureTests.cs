using System.Reflection;
using Avalonia.Headless.XUnit;
using LocalCashbook.Core.Storage;

namespace LocalCashbook.App.Tests;

public class ArchitectureTests
{
    [Fact]
    public void The_application_uses_no_network_library()
    {
        var references = typeof(App).Assembly.GetReferencedAssemblies().Select(assembly => assembly.Name!);
        Assert.DoesNotContain(references, name => name.StartsWith("System.Net", StringComparison.Ordinal));
    }

    /// <summary>Someone who tries out a change must not end up in the real ledger, and has to see the difference.</summary>
    [AvaloniaFact]
    public void Only_a_release_opens_the_real_ledger()
    {
        var isRelease = typeof(App).Assembly.GetCustomAttribute<AssemblyConfigurationAttribute>()?.Configuration == "Release";
        using var app = new RunningApp();
        Assert.Equal(
            isRelease ? ("LocalCashbook", "LocalCashbook") : ("LocalCashbook.Debug", "LocalCashbook (data uji coba)"),
            (Path.GetFileName(DataFolder.Default.Path), app.Window.Title));
    }
}
