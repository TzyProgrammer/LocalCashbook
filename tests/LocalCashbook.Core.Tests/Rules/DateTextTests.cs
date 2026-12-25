using LocalCashbook.Core.Contracts;
using LocalCashbook.Core.Rules;

namespace LocalCashbook.Core.Tests.Rules;

public class DateTextTests
{
    private static readonly DateOnly March = new(2027, 3, 1);
    private static readonly DateOnly Today = new(2027, 3, 18);

    [Theory]
    [InlineData("18", "2027-03-18")]
    [InlineData(" 5 ", "2027-03-05")]
    [InlineData("Kam 18", "2027-03-18")]
    [InlineData("kamis, 18", "2027-03-18")]
    [InlineData("28/2", "2027-02-28")]
    [InlineData("28-02-2027", "2027-02-28")]
    [InlineData("28 feb", "2027-02-28")]
    [InlineData("28 Februari 2026", "2026-02-28")]
    [InlineData("28 Feb 26", "2026-02-28")]
    [InlineData("28/12", "2026-12-28")]
    [InlineData("31 des", "2026-12-31")]
    public void Reads_dates_the_way_people_type_them(string text, string expected) =>
        Assert.Equal(DateOnly.Parse(expected, null), DateText.Parse(text, March, Today));

    [Theory]
    [InlineData("")]
    [InlineData("besok")]
    [InlineData("0")]
    [InlineData("32")]
    [InlineData("30/2")]
    [InlineData("29 feb 2027")]
    [InlineData("5/13")]
    [InlineData("5 ma")]
    [InlineData("xyz 18")]
    [InlineData("18 Maret 0000")]
    [InlineData("18 Maret 1999")]
    [InlineData("1/2/3/4")]
    public void Refuses_what_is_not_a_date(string text) => Assert.Null(DateText.Parse(text, March, Today));

    [Fact]
    public void A_day_on_its_own_belongs_to_the_month_on_the_screen()
    {
        var february = new DateOnly(2027, 2, 1);
        Assert.Equal(new DateOnly(2027, 2, 18), DateText.Parse("18", february, Today));
        Assert.Null(DateText.Parse("29", february, Today));
    }

    [Fact]
    public void Writes_dates_in_Indonesian()
    {
        Assert.Equal("Kam 18", DateText.Day(Today));
        Assert.Equal("18 Mar 27", DateText.Compact(Today));
        Assert.Equal("Kamis, 18 Maret", DateText.DayAndMonth(Today));
        Assert.Equal("Maret 2027", DateText.Month(Today));
        Assert.Equal(("18 Maret", "18 Mar"), (DateText.DateAndMonth(Today), DateText.DateAndShortMonth(Today)));
        Assert.Equal(("18", "Maret", "Mar", "2027"), (DateText.DayNumber(Today), DateText.MonthName(Today), DateText.ShortMonth(Today), DateText.Year(Today)));
    }

    [Theory]
    [InlineData("2027-02-01", "2027-02-28", "Februari")]
    [InlineData("2026-12-01", "2026-12-31", "Desember 2026")]
    [InlineData("2027-02-01", "2027-02-18", "1 sampai 18 Februari")]
    [InlineData("2026-12-01", "2026-12-06", "1 sampai 6 Desember 2026")]
    [InlineData("2027-01-25", "2027-02-03", "25 Januari sampai 3 Februari")]
    [InlineData("2026-12-25", "2027-01-03", "25 Desember 2026 sampai 3 Januari 2027")]
    [InlineData("2027-02-18", "2027-02-18", "18 Februari")]
    [InlineData("2026-01-01", "2026-12-31", "tahun 2026")]
    public void Describes_a_period_without_a_year_that_is_already_known(string from, string to, string expected) =>
        Assert.Equal(expected, DateText.Range(new Period(DateOnly.Parse(from, null), DateOnly.Parse(to, null)), knownYear: 2027));

    [Fact]
    public void Writes_dates_in_English_with_the_day_before_the_month()
    {
        Languages.Keep(Language.English);
        Assert.Equal(("Thu 18", "18 Mar 27", "Thursday, 18 March", "March 2027"), (DateText.Day(Today), DateText.Compact(Today), DateText.DayAndMonth(Today), DateText.Month(Today)));
        Assert.Equal(("18 March 2027", "18 March", "18 Mar"), (DateText.Full(Today), DateText.DateAndMonth(Today), DateText.DateAndShortMonth(Today)));
        Assert.Equal(["Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun"], Enumerable.Range(1, 7).Select(day => DateText.ShortDay((DayOfWeek)(day % 7))));
        Assert.Equal(
            ["today at 20:15", "yesterday at 08:05", "Tuesday, 16 March at 00:00", "31 December 2026 at 23:59"],
            ((DateTime[])[new(2027, 3, 18, 20, 15, 0), new(2027, 3, 17, 8, 5, 0), new(2027, 3, 16), new(2026, 12, 31, 23, 59, 0)])
                .Select(moment => DateText.Moment(new DateTimeOffset(moment, TimeSpan.Zero), Today)));
    }

    [Theory]
    [InlineData("2027-02-01", "2027-02-28", "February")]
    [InlineData("2026-12-01", "2026-12-31", "December 2026")]
    [InlineData("2027-02-01", "2027-02-18", "1 to 18 February")]
    [InlineData("2027-01-25", "2027-02-03", "25 January to 3 February")]
    [InlineData("2026-12-25", "2027-01-03", "25 December 2026 to 3 January 2027")]
    [InlineData("2026-01-01", "2026-12-31", "2026")]
    public void Describes_a_period_in_English(string from, string to, string expected)
    {
        Languages.Keep(Language.English);
        Assert.Equal(expected, DateText.Range(new Period(DateOnly.Parse(from, null), DateOnly.Parse(to, null)), knownYear: 2027));
    }

    /// <summary>Somebody who has just changed the language still types the old names now and then.</summary>
    [Theory]
    [InlineData("Thu 18", "2027-03-18")]
    [InlineData("thursday, 18", "2027-03-18")]
    [InlineData("28 december", "2026-12-28")]
    [InlineData("28 dec 26", "2026-12-28")]
    [InlineData("28 desember", "2026-12-28")]
    [InlineData("5 may 2026", "2026-05-05")]
    [InlineData("5 mei 2026", "2026-05-05")]
    [InlineData("17 aug 2026", "2026-08-17")]
    [InlineData("17 agu 2026", "2026-08-17")]
    public void Understands_the_names_of_both_languages_in_either_one(string text, string expected)
    {
        foreach (var language in Enum.GetValues<Language>())
        {
            Languages.Keep(language);
            Assert.Equal(DateOnly.Parse(expected, null), DateText.Parse(text, March, Today));
        }
    }

    [Theory]
    [InlineData(Language.Indonesian)]
    [InlineData(Language.English)]
    public void Every_day_can_be_read_back_from_what_is_written(Language language)
    {
        Languages.Keep(language);
        for (var date = new DateOnly(2026, 1, 1); date <= Today; date = date.AddDays(1))
        {
            var month = new DateOnly(date.Year, date.Month, 1);
            Assert.Equal(date, DateText.Parse(DateText.Day(date), month, Today));
            Assert.Equal(date, DateText.Parse(DateText.Compact(date), March, Today));
            Assert.Equal(date, DateText.Parse(DateText.Full(date), March, Today));
        }
    }
}
