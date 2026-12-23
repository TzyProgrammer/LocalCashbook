using System.Globalization;
using System.Text.RegularExpressions;

namespace LocalCashbook.Core.Rules;

/// <summary>
/// Reads and writes dates the way people do in Indonesian: 18, Kam 18, 18/3, or 18 Maret 2027.
/// </summary>
public static partial class DateText
{
    private const int ShortLength = 3;

    // Fixed here instead of taken from the id-ID culture, so the result never depends on the operating system.
    private static readonly string[] Months =
    [
        "Januari", "Februari", "Maret", "April", "Mei", "Juni",
        "Juli", "Agustus", "September", "Oktober", "November", "Desember",
    ];

    // In the order of DayOfWeek.
    private static readonly string[] Days = ["Minggu", "Senin", "Selasa", "Rabu", "Kamis", "Jumat", "Sabtu"];

    /// <summary>Kam 18</summary>
    public static string Day(DateOnly date) => Invariant($"{Days[(int)date.DayOfWeek][..ShortLength]} {date.Day}");

    /// <summary>18 Mar 27</summary>
    public static string Compact(DateOnly date) =>
        Invariant($"{date.Day} {Months[date.Month - 1][..ShortLength]} {date.Year % 100:00}");

    /// <summary>Kamis, 18 Maret</summary>
    public static string DayAndMonth(DateOnly date) =>
        Invariant($"{Days[(int)date.DayOfWeek]}, {date.Day} {Months[date.Month - 1]}");

    /// <summary>Maret 2027</summary>
    public static string Month(DateOnly date) => Invariant($"{Months[date.Month - 1]} {date.Year}");

    /// <summary>
    /// A day on its own belongs to the month on the screen. A day with a month, but without a year, is the last
    /// one that has already passed, so 28/12 typed in January means last year.
    /// </summary>
    /// <returns><see langword="null"/> when the text is not an existing date.</returns>
    public static DateOnly? Parse(string? text, DateOnly shownMonth, DateOnly today)
    {
        if (Written().Match((text ?? string.Empty).Trim().ToLowerInvariant()) is not { Success: true } match
            || (match.Groups["weekday"] is { Success: true } weekday && ParseWeekday(weekday.Value) is null))
        {
            return null;
        }

        var day = Number(match.Groups["day"]);
        if (!match.Groups["month"].Success)
        {
            return Create(shownMonth.Year, shownMonth.Month, day);
        }

        var monthText = match.Groups["month"].Value;
        var month = char.IsAsciiDigit(monthText[0]) ? Number(match.Groups["month"]) : ParseMonth(monthText) ?? 0;
        if (match.Groups["year"].Success)
        {
            var year = match.Groups["year"];
            return Create(year.Length == 2 ? 2000 + Number(year) : Number(year), month, day);
        }

        var thisYear = Create(today.Year, month, day);
        return thisYear is null || thisYear > today ? Create(today.Year - 1, month, day) ?? thisYear : thisYear;
    }

    /// <returns>1 for januari, jan, or janu, and <see langword="null"/> for anything that is not a month.</returns>
    public static int? ParseMonth(string word) => Find(Months, word) + 1;

    /// <returns>0 for minggu or min, as in <see cref="DayOfWeek"/>.</returns>
    public static int? ParseWeekday(string word) => Find(Days, word);

    private static int? Find(string[] names, string word)
    {
        var index = word.Length < ShortLength ? -1 : Array.FindIndex(names, name => name.StartsWith(word, StringComparison.OrdinalIgnoreCase));
        return index < 0 ? null : index;
    }

    private static DateOnly? Create(int year, int month, int day) =>
        year is >= 1 and <= 9999 && month is >= 1 and <= 12 && day >= 1 && day <= DateTime.DaysInMonth(year, month)
            ? new DateOnly(year, month, day)
            : null;

    private static int Number(Group digits) => int.Parse(digits.ValueSpan, NumberStyles.None, CultureInfo.InvariantCulture);

    private static string Invariant(FormattableString text) => FormattableString.Invariant(text);

    [GeneratedRegex(@"^(?:(?<weekday>[a-z]+)[\s,]+)?(?<day>\d{1,2})(?:[\s/.-]+(?<month>\d{1,2}|[a-z]+)(?:[\s/.-]+(?<year>\d{4}|\d{2}))?)?$")]
    private static partial Regex Written();
}
