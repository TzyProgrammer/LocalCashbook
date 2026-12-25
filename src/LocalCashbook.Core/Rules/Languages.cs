namespace LocalCashbook.Core.Rules;

public enum Language
{
    Indonesian,
    English,
}

/// <summary>
/// The language of the screens, of the reports, and of the names that the application makes up. Every text stands in
/// the code in both languages, next to each other, so neither of them can be forgotten.
/// </summary>
public static class Languages
{
    private static readonly AsyncLocal<Language?> Kept = new();

    private static volatile Language _chosen;

    public static Language Current => Kept.Value ?? _chosen;

    public static void Choose(Language language) => _chosen = language;

    public static T Say<T>(T indonesian, T english) => Current == Language.English ? english : indonesian;

    /// <summary>
    /// Whatever the calling method still does stays in this language, whichever one is chosen on the screen in the
    /// meantime. A file with half of its words in another language would add up the wrong lines.
    /// </summary>
    internal static void Keep(Language language) => Kept.Value = language;
}
