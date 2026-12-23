namespace LocalCashbook.App.Tests;

public class ArchitectureTests
{
    [Fact]
    public void The_application_uses_no_network_library()
    {
        var references = typeof(App).Assembly.GetReferencedAssemblies().Select(assembly => assembly.Name!);
        Assert.DoesNotContain(references, name => name.StartsWith("System.Net", StringComparison.Ordinal));
    }
}
