using LocalCashbook.Core.Storage;

namespace LocalCashbook.Core.Tests.Storage;

public class InstanceLockTests
{
    [Fact]
    public void Only_one_application_can_use_a_folder()
    {
        using var folder = new TemporaryFolder();
        using (var first = InstanceLock.TryAcquire(folder.Data))
        {
            Assert.NotNull(first);
            Assert.Null(InstanceLock.TryAcquire(folder.Data));
        }

        using var next = InstanceLock.TryAcquire(folder.Data);
        Assert.NotNull(next);
    }
}
