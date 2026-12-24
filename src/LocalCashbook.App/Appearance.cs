using Avalonia.Styling;
using CommunityToolkit.Mvvm.ComponentModel;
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
/// The colours of the whole application. The choice is kept next to the ledger instead of in it, because the lock screen
/// already needs it. It says nothing about the owner, and it is not part of a backup.
/// </summary>
public sealed partial class Appearance : ObservableObject
{
    private readonly DataFolder _folder;

    public Appearance(DataFolder folder)
    {
        ArgumentNullException.ThrowIfNull(folder);
        _folder = folder;
        Theme = Read();
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Variant))]
    public partial Theme Theme { get; private set; }

    /// <summary>What a window has to ask for.</summary>
    public ThemeVariant Variant => Theme switch
    {
        Theme.Dark => ThemeVariant.Dark,
        Theme.System => ThemeVariant.Default,
        _ => ThemeVariant.Light,
    };

    private string FilePath => Path.Combine(_folder.Path, "theme.txt");

    public void Choose(Theme theme)
    {
        Theme = theme;
        try
        {
            _folder.Create();
            File.WriteAllText(FilePath, theme.ToString());
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // The choice still counts until the application closes.
        }
    }

    private Theme Read()
    {
        try
        {
            return Enum.TryParse<Theme>(File.ReadAllText(FilePath), out var theme) && Enum.IsDefined(theme) ? theme : Theme.Light;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // Nobody has chosen yet.
            return Theme.Light;
        }
    }
}
