using Avalonia.Styling;
using CommunityToolkit.Mvvm.ComponentModel;
using LocalCashbook.Core.Rules;
using LocalCashbook.Core.Storage;

namespace LocalCashbook.App;

public enum Theme
{
    /// <summary>"Kertas": ruled paper.</summary>
    Light,

    /// <summary>"Karbon": carbon paper.</summary>
    Dark,

    /// <summary>One of the two, whatever the operating system uses.</summary>
    System,
}

/// <summary>
/// The colours and the language of the whole application. The choices are kept next to the ledger instead of in it,
/// because the lock screen already needs them. They say nothing about the owner, and are not part of a backup.
/// </summary>
public sealed partial class Appearance : ObservableObject
{
    private const string ThemeFile = "theme.txt";
    private const string LanguageFile = "language.txt";

    private readonly DataFolder _folder;

    public Appearance(DataFolder folder)
    {
        ArgumentNullException.ThrowIfNull(folder);
        _folder = folder;
        Theme = Read<Theme>(ThemeFile);
        Language = Read<Language>(LanguageFile);
        Languages.Choose(Language);
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Variant))]
    public partial Theme Theme { get; private set; }

    [ObservableProperty]
    public partial Language Language { get; private set; }

    /// <summary>What a window has to ask for.</summary>
    public ThemeVariant Variant => Theme switch
    {
        Theme.Dark => ThemeVariant.Dark,
        Theme.System => ThemeVariant.Default,
        _ => ThemeVariant.Light,
    };

    public void Choose(Theme theme)
    {
        Theme = theme;
        Write(ThemeFile, theme);
    }

    /// <summary>What is on the screen already does not change by itself, so it has to be made again.</summary>
    public void Choose(Language language)
    {
        Languages.Choose(language);
        Language = language;
        Write(LanguageFile, language);
    }

    /// <returns>The first of the choices as long as nobody has made one.</returns>
    private T Read<T>(string file)
        where T : struct, Enum
    {
        try
        {
            return Enum.TryParse<T>(File.ReadAllText(PathOf(file)), out var choice) && Enum.IsDefined(choice) ? choice : default;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return default;
        }
    }

    private void Write<T>(string file, T choice)
        where T : struct, Enum
    {
        try
        {
            _folder.Create();
            File.WriteAllText(PathOf(file), choice.ToString());
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // The choice still counts until the application closes.
        }
    }

    private string PathOf(string file) => Path.Combine(_folder.Path, file);
}
