using LocalCashbook.Core.Contracts;

namespace LocalCashbook.Core.Storage;

/// <summary>
/// Replaces a file in one step, so a crash leaves the old content or the new content, never a mix. Every step is
/// retried for half a second, because an antivirus program can hold a new file open for a moment.
/// </summary>
internal static class AtomicFile
{
    /// <summary>Added to the name of a file that is still being written.</summary>
    public const string TemporaryExtension = ".tmp";

    private const int Attempts = 10;
    private const int PauseMilliseconds = 50;

    public static byte[] Read(string path) => Retry(() => File.ReadAllBytes(path));

    public static void Write(string path, byte[] content) => Write(path, stream => stream.Write(content));

    public static void Write(string path, Action<Stream> write)
    {
        var temporaryPath = TemporaryPathOf(path);
        WriteTemporary(temporaryPath, write);
        Move(temporaryPath, path);
    }

    /// <summary>Writes a file in a folder that the owner has chosen, where anything can be in the way.</summary>
    /// <exception cref="FileInUseException">Another program has the old file open.</exception>
    /// <exception cref="IOException">The file could not be written.</exception>
    public static void WriteElsewhere(string path, Action<Stream> write)
    {
        var temporaryPath = TemporaryPathOf(path);
        try
        {
            WriteTemporary(temporaryPath, write);
        }
        catch (UnauthorizedAccessException e)
        {
            throw new IOException("The file could not be written.", e);
        }

        try
        {
            Move(temporaryPath, path);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // The folder accepted the new file just now, so it is the old one that is in the way.
            Discard(temporaryPath);
            throw new FileInUseException("Another program is using the file.", e);
        }
    }

    public static void Move(string from, string to) => Retry(() =>
    {
        File.Move(from, to, overwrite: true);
        return true;
    });

    private static string TemporaryPathOf(string path) => path + TemporaryExtension;

    private static void WriteTemporary(string path, Action<Stream> write)
    {
        try
        {
            using var stream = new FileStream(path, FileMode.Create, FileAccess.ReadWrite, FileShare.None);
            write(stream);
            stream.Flush(flushToDisk: true);
        }
        catch
        {
            Discard(path);
            throw;
        }
    }

    private static void Discard(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // The disk may be gone, and then there is nothing left to clean up.
        }
    }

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
