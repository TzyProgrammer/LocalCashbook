using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using OpenMcdf;
using Folder = OpenMcdf.Storage;

namespace LocalCashbook.Core.Reporting;

/// <summary>
/// Locks a workbook with a password, in the way that Excel itself has used since 2013: AES-256, with a key that takes
/// a hundred thousand rounds of SHA-512 to make from the password. Microsoft describes the format in [MS-OFFCRYPTO],
/// where it is called agile encryption.
/// </summary>
internal static class ExcelLock
{
    private const int Rounds = 100_000;
    private const int SaltLength = 16;
    private const int KeyLength = 32;
    private const int SegmentLength = 4096;

    // The format numbers the purposes for which it makes a key or a starting value.
    private static ReadOnlySpan<byte> ForVerifier => [0xFE, 0xA7, 0xD2, 0x76, 0x3B, 0x4B, 0x9E, 0x79];

    private static ReadOnlySpan<byte> ForVerifierHash => [0xD7, 0xAA, 0x0F, 0x6D, 0x30, 0x61, 0x34, 0x4E];

    private static ReadOnlySpan<byte> ForKey => [0x14, 0x6E, 0x0B, 0xE7, 0xAB, 0xAC, 0xD0, 0xD6];

    private static ReadOnlySpan<byte> ForIntegrityKey => [0x5F, 0xB2, 0xAD, 0x01, 0x0C, 0xB9, 0xE1, 0xF6];

    private static ReadOnlySpan<byte> ForIntegrityValue => [0xA0, 0x67, 0x7F, 0x02, 0xB2, 0x2C, 0x84, 0x33];

    /// <param name="workbook">A complete .xlsx file.</param>
    /// <param name="stream">Must be readable too, because the container is not written from the beginning to the end.</param>
    public static void Write(ReadOnlySpan<byte> workbook, string password, Stream stream)
    {
        var key = RandomNumberGenerator.GetBytes(KeyLength);
        var salt = RandomNumberGenerator.GetBytes(SaltLength);
        var package = Encrypt(workbook, key, salt);
        var info = Describe(package, key, salt, password);

        using var root = RootStorage.Create(stream, OpenMcdf.Version.V3, StorageModeFlags.LeaveOpen);
        AddDataSpaces(root);
        Add(root, "EncryptionInfo", info);
        Add(root, "EncryptedPackage", package);
    }

    /// <summary>Encrypts the workbook in pieces, so that Excel can read it in pieces, with its length in front.</summary>
    private static byte[] Encrypt(ReadOnlySpan<byte> workbook, byte[] key, byte[] salt)
    {
        using var aes = CreateAes(key);
        using var package = new MemoryStream(workbook.Length + SegmentLength);
        package.Write(BitConverter.GetBytes((long)workbook.Length));
        for (var (i, start) = (0, 0); start < workbook.Length; i++, start += SegmentLength)
        {
            var segment = workbook[start..Math.Min(start + SegmentLength, workbook.Length)];
            package.Write(aes.EncryptCbc(segment, StartingValue(salt, BitConverter.GetBytes(i)), PaddingMode.Zeros));
        }

        return package.ToArray();
    }

    /// <summary>Everything that is needed to open the package with the password, and to notice when somebody has changed it.</summary>
    private static byte[] Describe(byte[] package, byte[] key, byte[] salt, string password)
    {
        var passwordSalt = RandomNumberGenerator.GetBytes(SaltLength);
        var passwordHash = Stretch(password, passwordSalt);
        var verifier = RandomNumberGenerator.GetBytes(SaltLength);

        using var aes = CreateAes(key);
        var integrityKey = RandomNumberGenerator.GetBytes(SHA512.HashSizeInBytes);
        var integrity = HMACSHA512.HashData(integrityKey, package);

        const string method = """saltSize="16" blockSize="16" keyBits="256" hashSize="64" cipherAlgorithm="AES" cipherChaining="ChainingModeCBC" hashAlgorithm="SHA512" """;
        var info =
            $"""
            <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
            <encryption xmlns="http://schemas.microsoft.com/office/2006/encryption" xmlns:p="http://schemas.microsoft.com/office/2006/keyEncryptor/password">
            <keyData {method}saltValue="{Text(salt)}"/>
            <dataIntegrity encryptedHmacKey="{Text(Lock(integrityKey, ForIntegrityKey))}"
             encryptedHmacValue="{Text(Lock(integrity, ForIntegrityValue))}"/>
            <keyEncryptors>
            <keyEncryptor uri="http://schemas.microsoft.com/office/2006/keyEncryptor/password">
            <p:encryptedKey spinCount="{Rounds}" {method}saltValue="{Text(passwordSalt)}"
             encryptedVerifierHashInput="{Text(LockWithPassword(verifier, ForVerifier))}"
             encryptedVerifierHashValue="{Text(LockWithPassword(SHA512.HashData(verifier), ForVerifierHash))}"
             encryptedKeyValue="{Text(LockWithPassword(key, ForKey))}"/>
            </keyEncryptor>
            </keyEncryptors>
            </encryption>
            """;

        // Version 4.4, and the flag for agile encryption. Excel itself writes everything on one line too.
        return [4, 0, 4, 0, 0x40, 0, 0, 0, .. Encoding.UTF8.GetBytes(info.ReplaceLineEndings(string.Empty))];

        byte[] Lock(byte[] value, ReadOnlySpan<byte> purpose) => aes.EncryptCbc(value, StartingValue(salt, purpose), PaddingMode.None);

        byte[] LockWithPassword(byte[] value, ReadOnlySpan<byte> purpose)
        {
            using var own = CreateAes(SHA512.HashData([.. passwordHash, .. purpose])[..KeyLength]);
            return own.EncryptCbc(value, passwordSalt, PaddingMode.None);
        }
    }

    /// <summary>Makes every guess cost a hundred thousand rounds, for whoever wants to try many passwords.</summary>
    private static byte[] Stretch(string password, byte[] salt)
    {
        Span<byte> buffer = stackalloc byte[sizeof(int) + SHA512.HashSizeInBytes];
        SHA512.HashData([.. salt, .. Encoding.Unicode.GetBytes(password)], buffer[sizeof(int)..]);
        for (var i = 0; i < Rounds; i++)
        {
            BinaryPrimitives.WriteInt32LittleEndian(buffer, i);
            SHA512.HashData(buffer, buffer[sizeof(int)..]);
        }

        return buffer[sizeof(int)..].ToArray();
    }

    private static byte[] StartingValue(byte[] salt, ReadOnlySpan<byte> purpose) => SHA512.HashData([.. salt, .. purpose])[..SaltLength];

    private static Aes CreateAes(byte[] key)
    {
        var aes = Aes.Create();
        aes.Key = key;
        return aes;
    }

    /// <summary>
    /// Says in a general way, which other kinds of locked documents share, that the package is encrypted with a password.
    /// The content is always the same.
    /// </summary>
    private static void AddDataSpaces(RootStorage root)
    {
        const string space = "StrongEncryptionDataSpace";
        const string transform = "StrongEncryptionTransform";
        var spaces = root.CreateStorage("\u0006DataSpaces");
        Add(spaces, "Version", [.. Name("Microsoft.Container.DataSpaces"), .. Numbers(1, 1, 1)]);

        byte[] entry = [.. Numbers(1, 0), .. Name("EncryptedPackage"), .. Name(space)];
        Add(spaces, "DataSpaceMap", [.. Numbers(8, 1, entry.Length + sizeof(int)), .. entry]);
        Add(spaces.CreateStorage("DataSpaceInfo"), space, [.. Numbers(8, 1), .. Name(transform)]);

        byte[] id = [.. Numbers(1), .. Name("{FF9A3F03-56EF-4613-BDD5-5A41C1D07246}")];
        Add(
            spaces.CreateStorage("TransformInfo").CreateStorage(transform),
            "\u0006Primary",
            [.. Numbers(id.Length + sizeof(int)), .. id, .. Name("Microsoft.Container.EncryptionTransform"), .. Numbers(1, 1, 1), .. Numbers(0, 0, 0, 4)]);
    }

    private static void Add(Folder folder, string name, byte[] content)
    {
        using var stream = folder.CreateStream(name);
        stream.Write(content);
    }

    /// <summary>The length in bytes, the letters, and what is missing for a multiple of four.</summary>
    private static byte[] Name(string text)
    {
        var letters = Encoding.Unicode.GetBytes(text);
        return [.. Numbers(letters.Length), .. letters, .. new byte[-letters.Length & 3]];
    }

    private static byte[] Numbers(params int[] numbers) => [.. numbers.SelectMany(BitConverter.GetBytes)];

    private static string Text(byte[] value) => Convert.ToBase64String(value);
}
