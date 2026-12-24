namespace LocalCashbook.App;

/// <summary>A kind of file that the owner can save or choose.</summary>
/// <param name="Extension">Without the dot.</param>
public sealed record FileKind(string Name, string Extension)
{
    public static FileKind Word { get; } = new(FileStrings.Word, "docx");

    public static FileKind Excel { get; } = new(FileStrings.Excel, "xlsx");

    public static FileKind Backup { get; } = new(FileStrings.Backup, "lcbackup");
}

/// <summary>Files outside the application. The windows for choosing them belong to the operating system.</summary>
public interface IFiles
{
    /// <param name="suggestedName">Without the extension.</param>
    /// <returns>Where to save a file, or <see langword="null"/> when the owner changed their mind.</returns>
    Task<string?> ChooseTargetAsync(FileKind kind, string suggestedName);

    /// <returns>An existing file, or <see langword="null"/> when the owner changed their mind.</returns>
    Task<string?> ChooseSourceAsync(FileKind kind);

    /// <summary>Opens a file or a folder with the program that the computer uses for it.</summary>
    Task ShowAsync(string path);
}
