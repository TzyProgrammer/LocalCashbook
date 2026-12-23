namespace LocalCashbook.Core.Storage;

/// <summary>
/// Replaces a file in one step, so a crash leaves the old content or the new content, never a mix. Every step is
/// retried for half a second, because an antivirus program can hold a new file open for a moment.
/// </summary>
internal static class AtomicFile
{
    private const int Attempts = 10;
    private const int PauseMilliseconds = 50;

    public static byte[] Read(string path) => Retry(() => File.ReadAllBytes(path));

    public static void Write(string path, ReadOnlySpan<byte> content)
    {
        var temporaryPath = path + ".tmp";
        using (var stream = new FileStream(temporaryPath, FileMode.Create, FileAccess.Write, FileShare.None, 4096, FileOptions.WriteThrough))
        {
            stream.Write(content);
            stream.Flush(flushToDisk: true);
        }

        Move(temporaryPath, path);
    }

    public static void Move(string from, string to) => Retry(() =>
    {
        File.Move(from, to, overwrite: true);
        return true;
    });

    private static T Retry<T>(Func<T> work)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                return work();
            }
            catch (Exception e) when (attempt < Attempts && IsTemporary(e))
            {
                Thread.Sleep(PauseMilliseconds);
            }
        }
    }

    private static bool IsTemporary(Exception e) =>
        e is UnauthorizedAccessException or IOException and not (FileNotFoundException or DirectoryNotFoundException);
}
