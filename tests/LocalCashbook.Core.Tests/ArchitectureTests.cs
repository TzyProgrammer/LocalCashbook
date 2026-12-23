using LocalCashbook.Core.Contracts;

namespace LocalCashbook.Core.Tests;

public class ArchitectureTests
{
    private static readonly string[] References =
        [.. typeof(IVault).Assembly.GetReferencedAssemblies().Select(assembly => assembly.Name!)];

    [Fact]
    public void Core_knows_nothing_about_the_user_interface() =>
        Assert.DoesNotContain(References, name => name.StartsWith("Avalonia", StringComparison.Ordinal));

    [Fact]
    public void Core_uses_no_network_library() =>
        Assert.DoesNotContain(References, name => name.StartsWith("System.Net", StringComparison.Ordinal));
}
