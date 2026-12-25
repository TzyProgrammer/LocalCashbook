using LocalCashbook.Core.Rules;

namespace LocalCashbook.Core.Tests.Rules;

public class AmountTextTests
{
    [Theory]
    [InlineData("", 0)]
    [InlineData("0", 0)]
    [InlineData("45000", 45_000)]
    [InlineData("45.000", 45_000)]
    [InlineData("1.250.000", 1_250_000)]
    [InlineData("Rp 45.000", 45_000)]
    [InlineData("Rp. 45.000", 45_000)]
    [InlineData("25rb", 25_000)]
    [InlineData("25 ribu", 25_000)]
    [InlineData("25k", 25_000)]
    [InlineData("2,5rb", 2_500)]
    [InlineData("1.500rb", 1_500_000)]
    [InlineData("2jt", 2_000_000)]
    [InlineData("1,2jt", 1_200_000)]
    [InlineData("1.2 juta", 1_200_000)]
    [InlineData("1.125jt", 1_125_000)]
    [InlineData("999.999.999.999", 999_999_999_999)]
    public void Reads_amounts_the_way_people_type_them(string text, long expected) =>
        Assert.Equal(expected, AmountText.Parse(text));

    [Theory]
    [InlineData("45.000,00")]
    [InlineData("45,000.00")]
    [InlineData("45,000")]
    [InlineData("Rp45.000,00")]
    public void Reads_amounts_copied_from_bank_apps(string text) => Assert.Equal(45_000, AmountText.Parse(text));

    [Theory]
    [InlineData("makan")]
    [InlineData("-5000")]
    [InlineData("1.2.3")]
    [InlineData("45.00")]
    [InlineData("2,5")]
    [InlineData("rb")]
    [InlineData("1jt5")]
    [InlineData("1.000.000.000.000")]
    [InlineData("99999999999999999999999999999999jt")]
    public void Refuses_what_it_cannot_read_with_certainty(string text) => Assert.Null(AmountText.Parse(text));

    [Theory]
    [InlineData(0, "0")]
    [InlineData(950, "950")]
    [InlineData(45_000, "45.000")]
    [InlineData(5_904_000, "5.904.000")]
    [InlineData(-1_296_000, "-1.296.000")]
    public void Writes_amounts_in_Indonesian_format(long amount, string expected) =>
        Assert.Equal(expected, AmountText.Format(amount));

    [Theory]
    [InlineData(0, "0")]
    [InlineData(950, "950")]
    [InlineData(500_000, "500rb")]
    [InlineData(2_500, "2,5rb")]
    [InlineData(1_000_000, "1jt")]
    [InlineData(12_500_000, "12,5jt")]
    [InlineData(-1_500_000, "-1,5jt")]
    [InlineData(2_000_000_000, "2M")]
    public void Writes_round_amounts_in_short(long amount, string expected) => Assert.Equal(expected, AmountText.Abbreviate(amount));

    /// <summary>What was typed in Indonesian is still understood, because fingers do not change language.</summary>
    [Theory]
    [InlineData("25k", 25_000)]
    [InlineData("2.5k", 2_500)]
    [InlineData("1,500k", 1_500_000)]
    [InlineData("1.2m", 1_200_000)]
    [InlineData("2 m", 2_000_000)]
    [InlineData("45,000", 45_000)]
    [InlineData("45.000", 45_000)]
    [InlineData("1,250,000", 1_250_000)]
    [InlineData("Rp 45,000.00", 45_000)]
    [InlineData("25rb", 25_000)]
    [InlineData("1,2jt", 1_200_000)]
    public void Reads_amounts_the_way_people_type_them_in_English(string text, long expected)
    {
        Languages.Keep(Language.English);
        Assert.Equal(expected, AmountText.Parse(text));
    }

    /// <summary>In Indonesian, "2m" can also mean two miliar, which is a thousand times as much.</summary>
    [Fact]
    public void Does_not_guess_what_an_m_means_in_Indonesian() => Assert.Null(AmountText.Parse("2m"));

    [Fact]
    public void Writes_amounts_in_English_format()
    {
        Languages.Keep(Language.English);
        Assert.Equal(("5,904,000", "-1,296,000", "Rp45,000"), (AmountText.Format(5_904_000), AmountText.Format(-1_296_000), AmountText.Rupiah(45_000)));
        Assert.Equal(("500k", "2.5k", "12.5m", "2bn"), (AmountText.Abbreviate(500_000), AmountText.Abbreviate(2_500), AmountText.Abbreviate(12_500_000), AmountText.Abbreviate(2_000_000_000)));
        Assert.Equal(("5.35", "48.9%", "1,250.0%"), (AmountText.Millions(5_350_000, 2), AmountText.Percent(0.48914m), AmountText.Percent(12.5m)));
    }

    /// <summary>Whatever is written for an amount can be typed again, in either language.</summary>
    [Theory]
    [InlineData(Language.Indonesian)]
    [InlineData(Language.English)]
    public void Every_amount_can_be_read_back_from_what_is_written(Language language)
    {
        Languages.Keep(language);
        foreach (var amount in (long[])[0, 7, 950, 1_000, 25_000, 45_500, 999_999, 1_250_000, 12_345_678, 999_999_999_999])
        {
            Assert.Equal(amount, AmountText.Parse(AmountText.Format(amount)));
            Assert.Equal(amount, AmountText.Parse(AmountText.Rupiah(amount)));
        }
    }

    [Fact]
    public void Rounds_millions_and_percentages_away_from_zero()
    {
        Assert.Equal(("5,35", "3,68", "3,7"), (AmountText.Millions(5_350_000, 2), AmountText.Millions(3_675_000, 2), AmountText.Millions(3_650_000, 1)));
        Assert.Equal("0", AmountText.Millions(0, 2));
        Assert.Equal(("48,9%", "74,1%", "-12,3%", "40%"), (AmountText.Percent(0.48914m), AmountText.Percent(0.7408m), AmountText.Percent(-0.1225m), AmountText.Percent(0.4015m, 0)));
        Assert.Equal("1.250,0%", AmountText.Percent(12.5m));
    }
}
