using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using System.Xml.Linq;
using OpenMcdf;

namespace LocalCashbook.Core.Tests.Reporting;

/// <summary>
/// Opens a locked workbook the way that Excel does: everything it needs to know, such as the salts and the number of
/// rounds, comes from the file itself.
/// </summary>
internal static class ExcelKey
{
    /// <returns>The .xlsx file, or <see langword="null"/> when the password is wrong.</returns>
    public static byte[]? Open(string path, string password)
    {
        using var root = RootStorage.OpenRead(path);
        var info = Read(root, "EncryptionInfo");
        Assert.Equal([4, 0, 4, 0, 0x40, 0, 0, 0], info[..8]);
        var document = XDocument.Parse(Encoding.UTF8.GetString(info[8..])).Root!;
        var byPassword = document.Descendants().Single(element => element.Name.LocalName == "encryptedKey");
        var content = document.Elements().Single(element => element.Name.LocalName == "keyData");
        var integrity = document.Elements().Single(element => element.Name.LocalName == "dataIntegrity");
        Assert.All([byPassword, content], element => Assert.Equal(("AES", "ChainingModeCBC", "256", "SHA512"), (Text("cipherAlgorithm"), Text("cipherChaining"), Text("keyBits"), Text("hashAlgorithm"))));

        var passwordSalt = Bytes(byPassword, "saltValue");
        var hash = SHA512.HashData([.. passwordSalt, .. Encoding.Unicode.GetBytes(password)]);
        for (var i = 0; i < int.Parse(byPassword.Attribute("spinCount")!.Value, null); i++)
        {
            hash = SHA512.HashData([.. BitConverter.GetBytes(i), .. hash]);
        }

        var verifier = Unlock("encryptedVerifierHashInput", [0xFE, 0xA7, 0xD2, 0x76, 0x3B, 0x4B, 0x9E, 0x79]);
        if (!SHA512.HashData(verifier).SequenceEqual(Unlock("encryptedVerifierHashValue", [0xD7, 0xAA, 0x0F, 0x6D, 0x30, 0x61, 0x34, 0x4E])))
        {
            return null;
        }

        var key = Unlock("encryptedKeyValue", [0x14, 0x6E, 0x0B, 0xE7, 0xAB, 0xAC, 0xD0, 0xD6]);
        var salt = Bytes(content, "saltValue");
        var package = Read(root, "EncryptedPackage");
        var integrityKey = Decrypt(key, Start(salt, [0x5F, 0xB2, 0xAD, 0x01, 0x0C, 0xB9, 0xE1, 0xF6]), Bytes(integrity, "encryptedHmacKey"));
        Assert.Equal(HMACSHA512.HashData(integrityKey, package), Decrypt(key, Start(salt, [0xA0, 0x67, 0x7F, 0x02, 0xB2, 0x2C, 0x84, 0x33]), Bytes(integrity, "encryptedHmacValue")));

        var length = (int)BinaryPrimitives.ReadInt64LittleEndian(package);
        return [.. package[8..].Chunk(4096).SelectMany((segment, i) => Decrypt(key, Start(salt, BitConverter.GetBytes(i)), segment)).Take(length)];

        string Text(string name) => content.Attribute(name)!.Value;

        byte[] Unlock(string name, byte[] purpose) => Decrypt(SHA512.HashData([.. hash, .. purpose])[..32], passwordSalt, Bytes(byPassword, name));
    }

    private static byte[] Decrypt(byte[] key, byte[] start, byte[] content)
    {
        using var aes = Aes.Create();
        aes.Key = key;
        return aes.DecryptCbc(content, start, PaddingMode.None);
    }

    private static byte[] Start(byte[] salt, byte[] purpose) => SHA512.HashData([.. salt, .. purpose])[..16];

    private static byte[] Bytes(XElement element, string name) => Convert.FromBase64String(element.Attribute(name)!.Value);

    private static byte[] Read(RootStorage root, string name)
    {
        using var stream = root.OpenStream(name);
        using var content = new MemoryStream();
        stream.CopyTo(content);
        return content.ToArray();
    }
}
