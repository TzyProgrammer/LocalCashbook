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

    internal static string LedgerName(int number) => string.Create(CultureInfo.InvariantCulture, $"ledger-{number}.db");

    internal static bool IsLedgerName(string? fileName) => fileName is not null && LedgerFileName().IsMatch(fileName);

    internal static string NextLedgerName(string fileName)
    {
        var number = int.Parse(LedgerFileName().Match(fileName).Groups["number"].ValueSpan, NumberStyles.None, CultureInfo.InvariantCulture);
        return LedgerName(number + 1);
    }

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

    [GeneratedRegex(@"^ledger-(?<number>[1-9][0-9]{0,8})\.db$")]
    private static partial Regex LedgerFileName();
}
