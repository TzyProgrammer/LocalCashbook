using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Serialization;
using Konscious.Security.Cryptography;

namespace LocalCashbook.Core.Storage;

/// <summary>The data key, encrypted with a password or with a recovery key.</summary>
internal sealed record WrappedKey(byte[] Salt, byte[] Nonce, byte[] Key, byte[] Tag)
{
    public const int DataKeyLength = 32;

    private const int SaltLength = 16;
    private const int NonceLength = 12;
    private const int TagLength = 16;

    /// <summary>Only filled in for the recovery key.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public DateOnly? CreatedOn { get; init; }

    [JsonIgnore]
    public bool HasValidLengths =>
        Salt.Length == SaltLength && Nonce.Length == NonceLength && Key.Length == DataKeyLength && Tag.Length == TagLength;

    public static WrappedKey Wrap(ReadOnlySpan<byte> dataKey, string secret, KdfSettings kdf)
    {
        var wrapped = new WrappedKey(
            RandomNumberGenerator.GetBytes(SaltLength),
            RandomNumberGenerator.GetBytes(NonceLength),
            new byte[DataKeyLength],
            new byte[TagLength]);

        var wrappingKey = DeriveKey(secret, wrapped.Salt, kdf);
        using var aes = new AesGcm(wrappingKey, TagLength);
        CryptographicOperations.ZeroMemory(wrappingKey);
        aes.Encrypt(wrapped.Nonce, dataKey, wrapped.Key, wrapped.Tag);
        return wrapped;
    }

    /// <returns>The data key, or <see langword="null"/> when the secret is wrong.</returns>
    public byte[]? Unwrap(string secret, KdfSettings kdf)
    {
        if (secret.Length == 0)
        {
            return null;
        }

        var wrappingKey = DeriveKey(secret, Salt, kdf);
        using var aes = new AesGcm(wrappingKey, TagLength);
        CryptographicOperations.ZeroMemory(wrappingKey);

        var dataKey = new byte[DataKeyLength];
        try
        {
            aes.Decrypt(Nonce, Key, Tag, dataKey);
            return dataKey;
        }
        catch (AuthenticationTagMismatchException)
        {
            return null;
        }
    }

    private static byte[] DeriveKey(string secret, byte[] salt, KdfSettings kdf)
    {
        // The same password can be typed as different Unicode sequences, depending on the keyboard and the system.
        var secretBytes = Encoding.UTF8.GetBytes(secret.Normalize(NormalizationForm.FormKC));
        try
        {
            using var argon2 = new Argon2id(secretBytes)
            {
                Salt = salt,
                MemorySize = kdf.MemoryKiB,
                Iterations = kdf.Iterations,
                DegreeOfParallelism = kdf.Lanes,
            };
            return argon2.GetBytes(DataKeyLength);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(secretBytes);
        }
    }
}
