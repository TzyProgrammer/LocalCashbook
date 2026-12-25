using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace LocalCashbook.Core.Reporting;

/// <summary>
/// Locks a PDF with a password. Everything that says something about the owner is encrypted with AES-256, in the way
/// that PDF 2.0 describes (ISO 32000-2, 7.6), so every modern reader can open the file, and only with the password.
/// </summary>
/// <remarks>Only for the files that this application draws, which are simpler than the format allows.</remarks>
internal sealed class PdfLock : IDisposable
{
    private const int KeyLength = 32;
    private const int SaltLength = 8;
    private const int LongestPassword = 127;
    private const int FewestRounds = 64;

    // There is only one password, and whoever knows it may do everything.
    private const int Permissions = -4;

    private readonly byte[] _pdf;
    private readonly byte[] _key = RandomNumberGenerator.GetBytes(KeyLength);
    private readonly Aes _aes = Aes.Create();
    private readonly MemoryStream _locked;

    private PdfLock(byte[] pdf)
    {
        _pdf = pdf;
        _aes.Key = _key;
        _locked = new MemoryStream(pdf.Length + 4096);
    }

    public static byte[] Apply(byte[] pdf, string password)
    {
        using var work = new PdfLock(pdf);
        return work.Apply(password);
    }

    public void Dispose()
    {
        _aes.Dispose();
        _locked.Dispose();
    }

    private byte[] Apply(string password)
    {
        // The last lines say where the table with the objects is, and the table says where every object starts.
        var reader = new PdfReader(_pdf, _pdf.AsSpan().LastIndexOf("startxref"u8));
        reader.Expect("startxref"u8);
        var table = reader.ReadNumber();
        reader = new PdfReader(_pdf, table);
        reader.Expect("xref"u8);
        reader.Expect("0"u8);
        var starts = new int[reader.ReadNumber()];
        for (var i = 0; i < starts.Length; i++)
        {
            starts[i] = reader.ReadNumber();
            reader.ReadNumber();
            reader.ReadWord();
        }

        reader.Expect("trailer"u8);
        var trailer = Encoding.Latin1.GetString(_pdf.AsSpan(reader.Position, _pdf.AsSpan(reader.Position).IndexOf(">>"u8)));

        // The mark after the version tells programs that this is not a text file.
        Write("%PDF-2.0\n%\u00E2\u00E3\u00CF\u00D3\n");
        var newStarts = new long[starts.Length + 1];
        for (var i = 1; i < starts.Length; i++)
        {
            newStarts[i] = _locked.Position;
            CopyObject(starts[i]);
        }

        newStarts[^1] = _locked.Position;
        Write(Invariant($"{starts.Length} 0 obj\n{DescribeLock(password)}\nendobj\n"));

        var newTable = _locked.Position;
        Write(Invariant($"xref\n0 {newStarts.Length}\n0000000000 65535 f \n"));
        foreach (var start in newStarts.Skip(1))
        {
            Write(Invariant($"{start:0000000000} 00000 n \n"));
        }

        var id = Hex(RandomNumberGenerator.GetBytes(16));
        Write("trailer" + trailer.Replace(Invariant($"/Size {starts.Length}"), Invariant($"/Size {newStarts.Length}"), StringComparison.Ordinal));
        Write(Invariant($"\n/Encrypt {starts.Length} 0 R\n/ID [{id} {id}]>>\nstartxref\n{newTable}\n%%EOF\n"));
        return _locked.ToArray();
    }

    /// <summary>Copies an object word by word, with every text and every stream in it encrypted.</summary>
    private void CopyObject(int start)
    {
        var reader = new PdfReader(_pdf, start);
        var (isLength, length) = (false, 0);
        while (true)
        {
            var space = reader.ReadSpace();
            var word = reader.ReadWord();
            _locked.Write(space);
            if (word.SequenceEqual("stream"u8))
            {
                reader.SkipLineEnd();
                Write("stream\n");
                _locked.Write(Encrypt(reader.ReadBytes(length)));
                Write("\n");
                reader.Expect("endstream"u8);
                Write("endstream");
            }
            else if (word[0] == '(')
            {
                Write(Hex(Encrypt(PdfReader.ReadText(word))));
            }
            else if (word[0] == '<' && word is not [(byte)'<', (byte)'<'])
            {
                Write(Hex(Encrypt(Convert.FromHexString(word[1..^1]))));
            }
            else if (isLength)
            {
                // A stream gets a starting value in front of it, and is filled up to whole blocks.
                length = int.Parse(word, NumberStyles.None, CultureInfo.InvariantCulture);
                Write(Invariant($"{_aes.GetCiphertextLengthCbc(length) + (_aes.BlockSize / 8)}"));
            }
            else
            {
                _locked.Write(word);
            }

            isLength = word.SequenceEqual("/Length"u8);
            if (word.SequenceEqual("endobj"u8))
            {
                Write("\n");
                return;
            }
        }
    }

    private byte[] Encrypt(ReadOnlySpan<byte> content)
    {
        var start = RandomNumberGenerator.GetBytes(_aes.BlockSize / 8);
        return [.. start, .. _aes.EncryptCbc(content, start)];
    }

    /// <summary>What a reader needs to check the password, and to find the key with it.</summary>
    private string DescribeLock(string password)
    {
        // The standard asks for this form, so letters that only look different are the same ones in every reader.
        var secret = Encoding.UTF8.GetBytes(password.Normalize(NormalizationForm.FormKC));
        secret = secret[..Math.Min(secret.Length, LongestPassword)];
        var (user, userKey) = LockKey(secret, []);
        var (owner, ownerKey) = LockKey(secret, user);

        byte[] permissions = [.. BitConverter.GetBytes(Permissions), 0xFF, 0xFF, 0xFF, 0xFF, .. "Tadb"u8, .. RandomNumberGenerator.GetBytes(4)];
        return Invariant($"<</Filter /Standard /V 5 /R 6 /Length 256 /P {Permissions}\n")
            + $"/U {Hex(user)}\n/UE {Hex(userKey)}\n/O {Hex(owner)}\n/OE {Hex(ownerKey)}\n/Perms {Hex(_aes.EncryptEcb(permissions, PaddingMode.None))}\n"
            + "/CF <</StdCF <</AuthEvent /DocOpen /CFM /AESV3 /Length 32>>>> /StmF /StdCF /StrF /StdCF>>";
    }

    /// <returns>A value to check the password with, and the key of the file, encrypted with the password.</returns>
    private (byte[] Check, byte[] Key) LockKey(byte[] secret, byte[] user)
    {
        var (checkSalt, keySalt) = (RandomNumberGenerator.GetBytes(SaltLength), RandomNumberGenerator.GetBytes(SaltLength));
        using var aes = Aes.Create();
        aes.Key = Stretch(secret, keySalt, user);
        return ([.. Stretch(secret, checkSalt, user), .. checkSalt, .. keySalt], aes.EncryptCbc(_key, new byte[aes.BlockSize / 8], PaddingMode.None));
    }

    /// <summary>Algorithm 2.B of the standard. How many rounds it takes depends on the outcome of the last one.</summary>
    private static byte[] Stretch(byte[] secret, byte[] salt, byte[] user)
    {
        var key = SHA256.HashData([.. secret, .. salt, .. user]);
        using var aes = Aes.Create();
        for (var round = 1; ; round++)
        {
            byte[] block = [.. secret, .. key, .. user];
            var input = new byte[64 * block.Length];
            for (var i = 0; i < input.Length; i += block.Length)
            {
                block.CopyTo(input, i);
            }

            aes.Key = key[..16];
            var output = aes.EncryptCbc(input, key.AsSpan(16, 16), PaddingMode.None);
            key = (output.Take(16).Sum(one => one) % 3) switch
            {
                0 => SHA256.HashData(output),
                1 => SHA384.HashData(output),
                _ => SHA512.HashData(output),
            };
            if (round >= FewestRounds && output[^1] <= round - 32)
            {
                return key[..KeyLength];
            }
        }
    }

    private void Write(string text) => _locked.Write(Encoding.Latin1.GetBytes(text));

    private static string Hex(byte[] content) => $"<{Convert.ToHexString(content)}>";

    private static string Invariant(FormattableString text) => FormattableString.Invariant(text);
}
