using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace LocalCashbook.Core.Storage;

/// <summary>
/// A .lcbackup file is a ZIP file with the encrypted ledger, the keys that opened it at that moment, and a manifest
/// with a checksum of both. Nothing in it can be read without the password or the recovery key, apart from when it
/// was made and how many transactions it has.
/// </summary>
internal static class BackupFile
{
    public const string Extension = ".lcbackup";

    private const string LedgerEntry = "ledger.db";
    private const string KeysEntry = "keys.json";
    private const string ManifestEntry = "manifest.json";

    /// <summary>The two small files in a backup are never larger than this, unless someone wants to fill the memory.</summary>
    private const int LargestText = 64 * 1024;

    /// <param name="ledgerPath">A complete copy of the ledger that nothing else is using.</param>
    public static void Write(string path, string ledgerPath, byte[] keys, BackupManifest manifest)
    {
        AtomicFile.WriteElsewhere(path, stream =>
        {
            using var zip = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true);

            // Encrypted data does not get any smaller.
            zip.CreateEntryFromFile(ledgerPath, LedgerEntry, CompressionLevel.NoCompression);
            WriteText(zip, KeysEntry, keys);
            using var ledger = File.OpenRead(ledgerPath);
            WriteText(zip, ManifestEntry, JsonSerializer.SerializeToUtf8Bytes(
                manifest with { LedgerSha256 = Convert.ToHexStringLower(SHA256.HashData(ledger)), KeysSha256 = HashOf(keys) },
                BackupManifestJson.Default.BackupManifest));
        });
    }

    /// <returns><see langword="null"/> when the file is missing, damaged, or something else than a backup.</returns>
    /// <remarks>Everything that reads a backup throws an <see cref="IOException"/> when the disk gives up halfway.</remarks>
    public static BackupManifest? ReadManifest(string path) => Read(path, ReadManifest);

    /// <summary>Reads the keys that belong to the ledger in the backup.</summary>
    /// <returns><see langword="null"/> when the file is damaged.</returns>
    public static KeyFile? ReadKeys(string path) => Read(path, zip =>
        ReadManifest(zip) is { } manifest && ReadText(zip, KeysEntry) is { } keys && HashOf(keys) == manifest.KeysSha256 ? KeyFile.Parse(keys) : null);

    /// <summary>Unpacks the ledger, which is still encrypted.</summary>
    /// <returns>Whether every byte is still the same as when the backup was made.</returns>
    public static bool Extract(string path, string ledgerPath) => Read(path, zip =>
    {
        if (ReadManifest(zip) is not { } manifest || zip.GetEntry(LedgerEntry) is not { } entry)
        {
            return null;
        }

        using var source = entry.Open();
        using var target = new FileStream(ledgerPath, FileMode.Create, FileAccess.ReadWrite, FileShare.None);
        source.CopyTo(target);
        target.Flush(flushToDisk: true);
        target.Position = 0;
        return Convert.ToHexStringLower(SHA256.HashData(target)) == manifest.LedgerSha256 ? manifest : null;
    }) is not null;

    /// <summary>Reads a backup from beginning to end, to see whether the disk or the USB stick kept all of it.</summary>
    public static bool IsIntact(string path) => ReadKeys(path) is not null && Read(path, zip =>
    {
        if (ReadManifest(zip) is not { } manifest || zip.GetEntry(LedgerEntry) is not { } entry)
        {
            return null;
        }

        using var ledger = entry.Open();
        return Convert.ToHexStringLower(SHA256.HashData(ledger)) == manifest.LedgerSha256 ? manifest : null;
    }) is not null;

    public static string HashOf(byte[] content) => Convert.ToHexStringLower(SHA256.HashData(content));

    private static T? Read<T>(string path, Func<ZipArchive, T?> read)
        where T : class
    {
        try
        {
            using var zip = ZipFile.OpenRead(path);
            return read(zip);
        }
        catch (Exception e) when (e is InvalidDataException or JsonException or FileNotFoundException or DirectoryNotFoundException)
        {
            return null;
        }
    }

    private static BackupManifest? ReadManifest(ZipArchive zip) => ReadText(zip, ManifestEntry) is { } text
        && JsonSerializer.Deserialize(text, BackupManifestJson.Default.BackupManifest) is { Version: >= 1 } manifest
        ? manifest
        : null;

    private static byte[]? ReadText(ZipArchive zip, string name)
    {
        if (zip.GetEntry(name) is not { } entry)
        {
            return null;
        }

        using var stream = entry.Open();
        var text = new byte[LargestText];
        var length = stream.ReadAtLeast(text, LargestText, throwOnEndOfStream: false);
        return length < LargestText ? text[..length] : null;
    }

    private static void WriteText(ZipArchive zip, string name, byte[] content)
    {
        using var stream = zip.CreateEntry(name).Open();
        stream.Write(content);
    }
}

/// <param name="Revision">See <see cref="SettingsTable.ReadRevision"/>.</param>
internal sealed record BackupManifest(
    int Version,
    string Application,
    DateTimeOffset CreatedAt,
    int Transactions,
    string Revision,
    string LedgerSha256,
    string KeysSha256)
{
    public const int CurrentVersion = 1;
}

[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    WriteIndented = true,
    RespectNullableAnnotations = true,
    RespectRequiredConstructorParameters = true)]
[JsonSerializable(typeof(BackupManifest))]
internal sealed partial class BackupManifestJson : JsonSerializerContext;
