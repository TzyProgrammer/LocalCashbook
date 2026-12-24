using System.Globalization;
using System.Text.RegularExpressions;

namespace LocalCashbook.Core.Storage;

/// <summary>The folder that holds the encrypted ledger and its keys.</summary>
public sealed partial class DataFolder(string path)
{
    /// <summary>
    /// Whether this build was made to work on the application. It has a folder of its own, so trying something out
    /// never touches the real ledger.
    /// </summary>
#if DEBUG
    public const bool IsForDevelopment = true;
#else
    public const bool IsForDevelopment = false;
#endif

    /// <summary>%LOCALAPPDATA% on Windows, ~/.local/share on Linux, and ~/Library/Application Support on macOS.</summary>
    public static DataFolder Default { get; } = new(System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.DoNotVerify),
        IsForDevelopment ? "LocalCashbook.Debug" : "LocalCashbook"));

    public string Path { get; } = System.IO.Path.GetFullPath(path);

    internal string KeyFilePath => PathOf("keys.json");

    /// <summary>A new ledger is written here first. It only gets its real name after keys.json is safe on disk.</summary>
    internal string DraftPath => PathOf("ledger.new");

    /// <summary>The copy of the ledger that is being put into a backup.</summary>
    internal string CopyPath => PathOf("ledger.copy");

    internal string BackupsPath => PathOf("backups");

    public void Create()
    {
        if (OperatingSystem.IsWindows())
        {
            // A folder in %LOCALAPPDATA% is already private to the Windows account.
            Directory.CreateDirectory(Path);
        }
        else
        {
            Directory.CreateDirectory(Path, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }
    }

    internal string PathOf(string fileName) => System.IO.Path.Combine(Path, fileName);

    /// <summary>
    /// Moves a ledger that cannot be opened to a folder of its own, together with its keys, so someone can still try to
    /// rescue it. Does nothing in an empty folder.
    /// </summary>
    internal void SetAside(DateTimeOffset now)
    {
        var ledgers = Directory.Exists(Path) ? Directory.GetFiles(Path, "ledger-*") : [];
        if (ledgers.Length == 0 && !File.Exists(KeyFilePath))
        {
            return;
        }

        var target = Directory.CreateDirectory(PathOf(string.Create(CultureInfo.InvariantCulture, $"tidak terbaca {now:yyyy-MM-dd HH.mm.ss}"))).FullName;
        if (File.Exists(KeyFilePath))
        {
            // Only a copy. The next step replaces the original in one go.
            File.Copy(KeyFilePath, System.IO.Path.Combine(target, System.IO.Path.GetFileName(KeyFilePath)), overwrite: true);
        }

        foreach (var ledger in ledgers)
        {
            AtomicFile.Move(ledger, System.IO.Path.Combine(target, System.IO.Path.GetFileName(ledger)));
        }
    }

    internal static string LedgerName(int number) => string.Create(CultureInfo.InvariantCulture, $"ledger-{number}.db");

    internal static bool IsLedgerName(string? fileName) => fileName is not null && LedgerFileName().IsMatch(fileName);

    /// <summary>A name that no ledger in this folder has yet.</summary>
    internal string NextLedgerName() => LedgerName(1 + FindLedgers().Select(NumberOf).DefaultIfEmpty(0).Max());

    internal IReadOnlyList<string> FindLedgers() => Directory.Exists(Path)
        ? [.. Directory.EnumerateFiles(Path, "ledger-*.db").Select(file => System.IO.Path.GetFileName(file)).Where(IsLedgerName)]
        : [];

    /// <summary>Deletes a database together with the helper files that SQLite keeps next to it.</summary>
    internal static void DeleteDatabase(string path)
    {
        foreach (var suffix in (string[])["", "-wal", "-shm", "-journal"])
        {
            File.Delete(path + suffix);
        }
    }

    /// <summary>The same for a database that is only in the way. When another program is reading it, there is a next time.</summary>
    internal static void TryDeleteDatabase(string path)
    {
        try
        {
            DeleteDatabase(path);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // Harmless, because it is encrypted like the ledger itself.
        }
    }

    private static int NumberOf(string fileName) =>
        int.Parse(LedgerFileName().Match(fileName).Groups["number"].ValueSpan, NumberStyles.None, CultureInfo.InvariantCulture);

    [GeneratedRegex(@"^ledger-(?<number>[1-9][0-9]{0,8})\.db$")]
    private static partial Regex LedgerFileName();
}
