using System.Globalization;
using System.Text.RegularExpressions;
using LocalCashbook.Core.Contracts;
using static LocalCashbook.Core.Rules.Languages;

namespace LocalCashbook.Core.Rules;

/// <summary>
/// Reads and writes dates the way people do: 18, Kam 18, 18/3, or 18 Maret 2027. The day always comes before the month,
/// also in English.
/// </summary>
public static partial class DateText
{
    private const int ShortLength = 3;

    /// <summary>Anything before this is a typing mistake.</summary>
    private const int FirstYear = 2000;

    // Fixed here instead of taken from a culture, so the result never depends on the operating system.
    private static readonly string[] IndonesianMonths =
    [
        "Januari", "Februari", "Maret", "April", "Mei", "Juni",
        "Juli", "Agustus", "September", "Oktober", "November", "Desember",
    ];

    private static readonly string[] EnglishMonths =
    [
        "January", "February", "March", "April", "May", "June",
        "July", "August", "September", "October", "November", "December",
    ];

    // In the order of DayOfWeek.
    private static readonly string[] IndonesianDays = ["Minggu", "Senin", "Selasa", "Rabu", "Kamis", "Jumat", "Sabtu"];

    private static readonly string[] EnglishDays = ["Sunday", "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday"];

    private static string[] Months => Say(IndonesianMonths, EnglishMonths);

    private static string[] Days => Say(IndonesianDays, EnglishDays);

    /// <summary>Kam 18</summary>
    public static string Day(DateOnly date) => Invariant($"{ShortDay(date.DayOfWeek)} {date.Day}");

    /// <summary>Kam</summary>
    public static string ShortDay(DayOfWeek day) => Days[(int)day][..ShortLength];

    /// <summary>18 Mar 27</summary>
    public static string Compact(DateOnly date) => Invariant($"{DateAndShortMonth(date)} {date.Year % 100:00}");

    /// <summary>Kamis, 18 Maret</summary>
    public static string DayAndMonth(DateOnly date) =>
        Invariant($"{Days[(int)date.DayOfWeek]}, {DateAndMonth(date)}");

    /// <summary>18</summary>
    public static string DayNumber(DateOnly date) => Invariant($"{date.Day}");

    /// <summary>18 Maret</summary>
    public static string DateAndMonth(DateOnly date) => Invariant($"{date.Day} {MonthName(date)}");

    /// <summary>18 Maret 2027</summary>
    public static string Full(DateOnly date) => Invariant($"{DateAndMonth(date)} {date.Year}");

    /// <summary>18 Mar</summary>
    public static string DateAndShortMonth(DateOnly date) => Invariant($"{date.Day} {ShortMonth(date)}");

    /// <summary>Maret 2027</summary>
    public static string Month(DateOnly date) => Invariant($"{MonthName(date)} {date.Year}");

    /// <summary>2027</summary>
    public static string Year(DateOnly date) => Invariant($"{date.Year}");

    /// <summary>Maret</summary>
    public static string MonthName(DateOnly date) => Months[date.Month - 1];

    /// <summary>Mar</summary>
    public static string ShortMonth(DateOnly date) => MonthName(date)[..ShortLength];

    /// <summary>hari ini, pukul 20.15, or kemarin, or Rabu, 17 Maret. The date itself is only left out for these two days.</summary>
    /// <param name="moment">In the time zone that the reader lives in.</param>
    public static string Moment(DateTimeOffset moment, DateOnly today)
    {
        var date = DateOnly.FromDateTime(moment.DateTime);
        var day = (today.DayNumber - date.DayNumber) switch
        {
            0 => Say("hari ini", "today"),
            1 => Say("kemarin", "yesterday"),
            _ => date.Year == today.Year ? DayAndMonth(date) : Full(date),
        };
        return Say(Invariant($"{day}, pukul {moment:HH.mm}"), Invariant($"{day} at {moment:HH:mm}"));
    }

    /// <summary>
    /// Februari, 1 sampai 18 Februari, or 25 Januari sampai 3 Februari. The year is added when it is not the one
    /// that the reader already has in mind.
    /// </summary>
    public static string Range(Period period, int knownYear)
    {
        ArgumentNullException.ThrowIfNull(period);
        var (from, to) = period;
        var (year, until) = (to.Year == knownYear ? string.Empty : Invariant($" {to.Year}"), Say("sampai", "to"));
        return period switch
        {
            { IsYear: true } => Say(Invariant($"tahun {to.Year}"), Year(to)),
            { IsMonth: true } => MonthName(to) + year,
            { Days: 1 } => DateAndMonth(to) + year,
            _ when from.Year != to.Year => $"{Full(from)} {until} {Full(to)}",
            _ when from.Month != to.Month => $"{DateAndMonth(from)} {until} {DateAndMonth(to)}{year}",
            _ => Invariant($"{from.Day} {until} {DateAndMonth(to)}{year}"),
        };
    }

    /// <summary>
    /// A day on its own belongs to the month on the screen. A day with a month, but without a year, is the last
    /// one that has already passed, so 28/12 typed in January means last year. Names are understood in both languages,
    /// whichever one is chosen.
    /// </summary>
    /// <returns><see langword="null"/> when the text is not an existing date.</returns>
    public static DateOnly? Parse(string? text, DateOnly shownMonth, DateOnly today)
    {
        if (Written().Match((text ?? string.Empty).Trim().ToLowerInvariant()) is not { Success: true } match
            || (match.Groups["weekday"] is { Success: true } weekday && Find(IndonesianDays, weekday.Value) is null && Find(EnglishDays, weekday.Value) is null))
        {
            return null;
        }

        var day = Number(match.Groups["day"]);
        if (!match.Groups["month"].Success)
        {
            return Create(shownMonth.Year, shownMonth.Month, day);
        }

        var monthText = match.Groups["month"].Value;
        var month = char.IsAsciiDigit(monthText[0])
            ? Number(match.Groups["month"])
            : (Find(IndonesianMonths, monthText) ?? Find(EnglishMonths, monthText)) + 1 ?? 0;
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
        year is >= FirstYear and <= 9999 && month is >= 1 and <= 12 && day >= 1 && day <= DateTime.DaysInMonth(year, month)
            ? new DateOnly(year, month, day)
            : null;

    private static int Number(Group digits) => int.Parse(digits.ValueSpan, NumberStyles.None, CultureInfo.InvariantCulture);

    private static string Invariant(FormattableString text) => FormattableString.Invariant(text);

    [GeneratedRegex(@"^(?:(?<weekday>[a-z]+)[\s,]+)?(?<day>\d{1,2})(?:[\s/.-]+(?<month>\d{1,2}|[a-z]+)(?:[\s/.-]+(?<year>\d{4}|\d{2}))?)?$")]
    private static partial Regex Written();
}
