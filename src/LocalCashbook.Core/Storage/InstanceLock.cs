namespace LocalCashbook.Core.Storage;

/// <summary>
/// Lets only one running application use a data folder. The operating system releases the lock
/// when the process ends, even after a crash.
/// </summary>
public sealed class InstanceLock : IDisposable
{
    private readonly FileStream _file;

    private InstanceLock(FileStream file) => _file = file;

    /// <returns><see langword="null"/> when another application already uses the folder.</returns>
    public static InstanceLock? TryAcquire(DataFolder folder)
    {
        ArgumentNullException.ThrowIfNull(folder);
        folder.Create();
        var path = folder.PathOf("app.lock");
        try
        {
            return new InstanceLock(new FileStream(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None));
        }
        catch (IOException) when (File.Exists(path))
        {
            return null;
        }
    }

    public void Dispose() => _file.Dispose();
}
