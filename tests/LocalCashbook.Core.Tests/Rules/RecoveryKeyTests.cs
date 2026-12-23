using LocalCashbook.Core.Rules;

namespace LocalCashbook.Core.Tests.Rules;

public class RecoveryKeyTests
{
    [Fact]
    public void A_new_key_has_six_groups_without_characters_that_look_alike()
    {
        for (var i = 0; i < 200; i++)
        {
            Assert.Matches("^[A-HJ-KM-NP-Z2-9]{4}(-[A-HJ-KM-NP-Z2-9]{4}){5}$", RecoveryKey.Generate());
        }
    }

    [Fact]
    public void Two_new_keys_are_different() => Assert.NotEqual(RecoveryKey.Generate(), RecoveryKey.Generate());

    [Theory]
    [InlineData("K7QD-2MXF-9RTA-4HWN-8CPE-3VJB")]
    [InlineData("k7qd 2mxf 9rta 4hwn 8cpe 3vjb")]
    [InlineData(" K7QD2MXF9RTA4HWN8CPE3VJB\n")]
    public void Spaces_dashes_and_case_do_not_matter(string typed)
    {
        Assert.True(RecoveryKey.TryNormalize(typed, out var key));
        Assert.Equal("K7QD-2MXF-9RTA-4HWN-8CPE-3VJB", key);
        Assert.Equal(["K7QD", "2MXF", "9RTA", "4HWN", "8CPE", "3VJB"], RecoveryKey.Groups(key));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("K7QD-2MXF-9RTA-4HWN-8CPE")]
    [InlineData("K7QD-2MXF-9RTA-4HWN-8CPE-3VJB-AAAA")]
    [InlineData("K7QD-2MXF-9RTA-4HWN-8CPE-3VJ0")]
    public void An_incomplete_key_is_refused(string? typed) => Assert.False(RecoveryKey.TryNormalize(typed, out _));
}
