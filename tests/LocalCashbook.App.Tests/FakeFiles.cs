namespace LocalCashbook.App.Tests;

/// <summary>
/// An owner who answers right away when the operating system asks for a file. The files are in a folder outside the
/// one of the application, like on a USB stick.
/// </summary>
internal sealed class FakeFiles : IFiles, IDisposable
{
    private readonly DirectoryInfo _stick = Directory.CreateTempSubdirectory("LocalCashbook-");

    /// <summary>The file to choose, or <see langword="null"/> to press Cancel.</summary>
    public string? Choice { get; set; }

    /// <summary>What happens in the application while the window is still open.</summary>
    public Action? InBetween { get; set; }

    /// <summary>The names that were suggested.</summary>
    public List<string> Asked { get; } = [];

    /// <summary>What was opened with another program.</summary>
    public List<string> Shown { get; } = [];

    public string PathOf(string name) => Path.Combine(_stick.FullName, name);

    public Task<string?> ChooseTargetAsync(FileKind kind, string suggestedName) => AnswerAsync($"{suggestedName}.{kind.Extension}");

    public Task<string?> ChooseSourceAsync(FileKind kind) => AnswerAsync($"*.{kind.Extension}");

    public Task ShowAsync(string path)
    {
        Shown.Add(path);
        return Task.CompletedTask;
    }

    public void Dispose() => _stick.Delete(recursive: true);

    private Task<string?> AnswerAsync(string name)
    {
        Asked.Add(name);
        InBetween?.Invoke();
        return Task.FromResult(Choice);
    }
}
