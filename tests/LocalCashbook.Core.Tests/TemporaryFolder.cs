using LocalCashbook.Core.Storage;

namespace LocalCashbook.Core.Tests;

/// <summary>An empty data folder that disappears after the test.</summary>
internal sealed class TemporaryFolder : IDisposable
{
    public TemporaryFolder() => Data = new DataFolder(Directory.CreateTempSubdirectory("LocalCashbook-").FullName);

    public DataFolder Data { get; }

    public IEnumerable<string> FileNames => Directory.EnumerateFiles(Data.Path).Select(file => Path.GetFileName(file)).Order();

    public void Dispose() => Directory.Delete(Data.Path, recursive: true);
}
