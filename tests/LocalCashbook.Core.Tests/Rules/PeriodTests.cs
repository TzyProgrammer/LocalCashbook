using LocalCashbook.Core.Contracts;

namespace LocalCashbook.Core.Tests.Rules;

public class PeriodTests
{
    [Theory]

    // A running month is compared up to the same day, or up to the end of a shorter month.
    [InlineData("2027-03-01", "2027-03-31", "2027-03-18", "2027-02-01", "2027-02-18")]
    [InlineData("2027-03-01", "2027-03-31", "2027-03-30", "2027-02-01", "2027-02-28")]
    [InlineData("2027-01-01", "2027-01-31", "2027-01-06", "2026-12-01", "2026-12-06")]

    // A month that is over is compared with a complete month, also when that one is longer.
    [InlineData("2027-02-01", "2027-02-28", "2027-02-28", "2027-01-01", "2027-01-31")]
    [InlineData("2027-02-01", "2027-02-28", "2027-03-18", "2027-01-01", "2027-01-31")]

    // The same goes for years, and 29 February becomes the last day of February.
    [InlineData("2027-01-01", "2027-12-31", "2027-03-18", "2026-01-01", "2026-03-18")]
    [InlineData("2028-01-01", "2028-12-31", "2028-02-29", "2027-01-01", "2027-02-28")]
    [InlineData("2026-01-01", "2026-12-31", "2027-03-18", "2025-01-01", "2025-12-31")]

    // Any other stretch is compared with as many days right before it, of which only the ones that passed count.
    [InlineData("2027-03-11", "2027-03-15", "2027-03-18", "2027-03-06", "2027-03-10")]
    [InlineData("2027-03-11", "2027-03-31", "2027-03-18", "2027-03-03", "2027-03-10")]
    public void Every_period_is_compared_with_the_one_before(string from, string to, string today, string previousFrom, string previousTo) =>
        Assert.Equal(new Period(Date(previousFrom), Date(previousTo)), new Period(Date(from), Date(to)).Previous(Date(today)));

    [Fact]
    public void Months_and_years_are_recognized_by_their_days()
    {
        var day = new DateOnly(2028, 2, 14);
        Assert.Equal((29, true, false), (Period.MonthOf(day).Days, Period.MonthOf(day).IsMonth, Period.MonthOf(day).IsYear));
        Assert.Equal((366, false, true), (Period.YearOf(day).Days, Period.YearOf(day).IsMonth, Period.YearOf(day).IsYear));
        Assert.False(Period.MonthOf(day).Until(day).IsMonth);
    }

    private static DateOnly Date(string text) => DateOnly.Parse(text, null);
}
