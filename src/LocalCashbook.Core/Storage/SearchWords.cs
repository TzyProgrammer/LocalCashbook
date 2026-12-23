using System.Globalization;
using System.Text.RegularExpressions;
using LocalCashbook.Core.Rules;

namespace LocalCashbook.Core.Storage;

/// <summary>
/// Turns the text in the search box into SQL. Every word has to be found in the line, either in its text or in
/// its date, so "kopi maret" finds the coffee of March and "18/3" everything on that day.
/// </summary>
internal static partial class SearchWords
{
    /// <summary>A condition on the columns "words" and "date", with the values it needs.</summary>
    public static (string Condition, List<(string Name, object? Value)> Values) ToSql(string? text)
    {
        var conditions = new List<string>();
        var values = new List<(string Name, object? Value)>();
        foreach (var word in (text ?? string.Empty).ToLowerInvariant().Split([' ', ','], StringSplitOptions.RemoveEmptyEntries))
        {
            var i = conditions.Count.ToString(CultureInfo.InvariantCulture);
            conditions.Add($@"(words LIKE $word{i} ESCAPE '\' OR date LIKE $date{i} OR strftime('%w', date) = $weekday{i})");
            values.Add(($"$word{i}", $"%{LikeWildcards().Replace(word, @"\$0")}%"));
            values.Add(($"$date{i}", DatePattern(word)));
            values.Add(($"$weekday{i}", DateText.ParseWeekday(word)?.ToString(CultureInfo.InvariantCulture)));
        }

        return (conditions.Count == 0 ? "TRUE" : string.Join(" AND ", conditions), values);
    }

    /// <summary>A LIKE pattern in which every unknown digit is an underscore: 18 becomes ____-__-18.</summary>
    private static string? DatePattern(string word)
    {
        if (DateText.ParseMonth(word) is { } month)
        {
            return $"____-{TwoDigits(month)}-__";
        }

        if (Year().IsMatch(word))
        {
            return $"{word}-__-__";
        }

        if (NumericDate().Match(word) is not { Success: true } match)
        {
            return null;
        }

        var year = match.Groups["year"].Value;
        return $"{(year.Length == 2 ? "20" + year : year.PadLeft(4, '_'))}-{match.Groups["month"].Value.PadLeft(2, match.Groups["month"].Success ? '0' : '_')}-{match.Groups["day"].Value.PadLeft(2, '0')}";
    }

    private static string TwoDigits(int number) => number.ToString("00", CultureInfo.InvariantCulture);

    [GeneratedRegex(@"[\\%_]")]
    private static partial Regex LikeWildcards();

    [GeneratedRegex(@"^\d{4}$")]
    private static partial Regex Year();

    [GeneratedRegex(@"^(?<day>\d{1,2})(?:[/-](?<month>\d{1,2})(?:[/-](?<year>\d{4}|\d{2}))?)?$")]
    private static partial Regex NumericDate();
}
