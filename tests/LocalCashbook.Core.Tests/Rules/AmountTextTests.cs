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
}
