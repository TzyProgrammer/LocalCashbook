using LocalCashbook.Core.Contracts;
using LocalCashbook.Core.Reporting;

namespace LocalCashbook.Core.Tests.Reporting;

public class ReportTextTests
{
    private static readonly Period February = Period.MonthOf(new DateOnly(2027, 2, 1));

    [Theory]
    [InlineData("2027-02-01", "2027-02-28", "Laporan keuangan Februari 2027", "LocalCashbook 2027-02")]
    [InlineData("2027-01-01", "2027-12-31", "Laporan keuangan tahun 2027", "LocalCashbook 2027")]
    [InlineData("2027-01-25", "2027-02-03", "Laporan keuangan 25 Januari sampai 3 Februari 2027", "LocalCashbook 2027-01-25 sampai 2027-02-03")]
    [InlineData("2026-12-25", "2027-01-03", "Laporan keuangan 25 Desember 2026 sampai 3 Januari 2027", "LocalCashbook 2026-12-25 sampai 2027-01-03")]
    public void A_report_is_named_after_its_period(string from, string to, string title, string fileName)
    {
        var period = new Period(DateOnly.ParseExact(from, "yyyy-MM-dd"), DateOnly.ParseExact(to, "yyyy-MM-dd"));
        Assert.Equal((title, fileName), (ReportText.Title(period), ReportText.FileName(period)));
    }

    [Theory]
    [InlineData(5_000_000, 3_675_000, "Pemasukan bulan ini Rp5.000.000 dan pengeluarannya Rp3.675.000. Sisanya Rp1.325.000, atau 26,5% dari pemasukan.")]
    [InlineData(1_000_000, 1_296_000, "Pemasukan bulan ini Rp1.000.000 dan pengeluarannya Rp1.296.000. Pengeluarannya lebih besar Rp296.000.")]
    [InlineData(750_000, 750_000, "Pemasukan bulan ini Rp750.000 dan pengeluarannya Rp750.000. Keduanya sama, jadi tidak ada sisa.")]
    [InlineData(5_000_000, 0, "Pemasukan bulan ini Rp5.000.000, dan tidak ada pengeluaran.")]
    [InlineData(0, 45_000, "Tidak ada pemasukan bulan ini. Pengeluarannya Rp45.000.")]
    [InlineData(0, 0, "Tidak ada pemasukan maupun pengeluaran bulan ini.")]
    public void The_summary_is_one_readable_sentence_or_two(long income, long expense, string expected) =>
        Assert.Equal(expected, ReportText.Summary(Data(February, February.To, new Totals(income, expense))));

    [Fact]
    public void A_period_that_is_not_over_says_until_when_it_was_counted()
    {
        var totals = new Totals(2_000_000, 500_000);
        Assert.StartsWith("Sampai 18 Februari, pemasukan bulan ini Rp2.000.000", ReportText.Summary(Data(February, new(2027, 2, 18), totals)), StringComparison.Ordinal);
        Assert.StartsWith("Sampai 18 Februari, pemasukan tahun ini", ReportText.Summary(Data(Period.YearOf(February.From), new(2027, 2, 18), totals)), StringComparison.Ordinal);
        Assert.StartsWith("Pemasukan di periode ini", ReportText.Summary(Data(new(new(2027, 1, 25), new(2027, 2, 3)), new(2027, 2, 3), totals)), StringComparison.Ordinal);
        Assert.Equal("1 Februari 2027 sampai 18 Februari 2027", ReportText.Days(Data(February, new(2027, 2, 18), totals)));
    }

    [Fact]
    public void A_report_is_compared_with_the_period_before_it()
    {
        var data = Data(February, February.To, new Totals(5_850_000, 3_675_000));
        Assert.Null(ReportText.Comparison(data));
        Assert.Equal(
            "Dibanding Januari, pemasukan naik 17,0% (Rp850.000) dan pengeluaran sama.",
            Compare(new Totals(5_000_000, 3_675_000)));
        Assert.Equal(
            "Dibanding Januari, pemasukan naik Rp5.850.000 dan pengeluaran turun 8,1% (Rp325.000).",
            Compare(new Totals(0, 4_000_000)));

        string Compare(Totals before) => string.Concat(ComparisonWith(data, before).Select(phrase => phrase.Text));
    }

    /// <summary>More income and fewer expenses are good news, and the other way around.</summary>
    [Fact]
    public void Only_the_change_itself_is_good_or_bad_news()
    {
        var data = Data(February, February.To, new Totals(5_850_000, 3_675_000));
        Assert.Equal([new("naik 17,0%", Trend.Better), new("naik 5,0%", Trend.Worse)], News(new Totals(5_000_000, 3_500_000)));
        Assert.Equal([new("turun 2,5%", Trend.Worse), new("turun 8,1%", Trend.Better)], News(new Totals(6_000_000, 4_000_000)));
        Assert.Empty(News(data.Totals));

        IEnumerable<Phrase> News(Totals before) => ComparisonWith(data, before).Where(phrase => phrase.Trend != Trend.None);
    }

    private static IReadOnlyList<Phrase> ComparisonWith(Dashboard data, Totals before) =>
        ReportText.Comparison(data with { Previous = new Comparison(Period.MonthOf(new(2027, 1, 1)), before) })!;

    private static Dashboard Data(Period period, DateOnly lastDay, Totals totals) => new(period, lastDay, totals, null, [], [], [], [], [], []);
}
