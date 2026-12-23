using System.Security.Cryptography;
using Konscious.Security.Cryptography;
using LocalCashbook.Core.Storage;

namespace LocalCashbook.Core.Tests.Storage;

public class WrappedKeyTests
{
    [Fact]
    public void Argon2id_matches_the_test_vector_in_RFC_9106()
    {
        using var argon2 = new Argon2id(Repeat(1, 32))
        {
            Salt = Repeat(2, 16),
            KnownSecret = Repeat(3, 8),
            AssociatedData = Repeat(4, 12),
            Iterations = 3,
            MemorySize = 32,
            DegreeOfParallelism = 4,
        };

        Assert.Equal(
            "0d640df58d78766c08c037a34a8b53c9d01ef0452d75b65eb52520e96b01e659",
            Convert.ToHexStringLower(argon2.GetBytes(32)));

        static byte[] Repeat(byte value, int count) => [.. Enumerable.Repeat(value, count)];
    }

    [Fact]
    public void Wrapping_the_same_key_twice_gives_different_results()
    {
        var dataKey = RandomNumberGenerator.GetBytes(WrappedKey.DataKeyLength);
        var first = WrappedKey.Wrap(dataKey, "kopi susu tiga gelas", KdfSettings.Default);
        var second = WrappedKey.Wrap(dataKey, "kopi susu tiga gelas", KdfSettings.Default);

        Assert.NotEqual(first.Salt, second.Salt);
        Assert.NotEqual(first.Nonce, second.Nonce);
        Assert.NotEqual(first.Key, second.Key);
        Assert.Equal(dataKey, first.Unwrap("kopi susu tiga gelas", KdfSettings.Default));
        Assert.Equal(dataKey, second.Unwrap("kopi susu tiga gelas", KdfSettings.Default));
    }

    [Fact]
    public void A_changed_byte_is_noticed()
    {
        var wrapped = WrappedKey.Wrap(RandomNumberGenerator.GetBytes(WrappedKey.DataKeyLength), "kopi susu tiga gelas", KdfSettings.Default);
        wrapped.Key[7] ^= 1;

        Assert.Null(wrapped.Unwrap("kopi susu tiga gelas", KdfSettings.Default));
    }

    [Theory]
    [InlineData("argon2d", 65536, 3, 4)]
    [InlineData("argon2id", 1024, 3, 4)]
    [InlineData("argon2id", int.MaxValue, 3, 4)]
    [InlineData("argon2id", 65536, 0, 4)]
    [InlineData("argon2id", 65536, 3, 0)]
    public void Weak_or_excessive_costs_are_refused(string name, int memoryKiB, int iterations, int lanes) =>
        Assert.False(new KdfSettings(name, memoryKiB, iterations, lanes).IsAcceptable);
}
