using System.Text.Json;
using System.Text.Json.Serialization;

namespace LocalCashbook.Core.Storage;

/// <summary>
/// keys.json: the name of the current ledger file, and its data key wrapped twice.
/// Nothing in it can be used without the password or the recovery key.
/// </summary>
internal sealed record KeyFile(int Version, string Ledger, KdfSettings Kdf, WrappedKey Password, WrappedKey Recovery)
{
    public const int CurrentVersion = 1;

    /// <returns><see langword="null"/> when the file is missing, damaged, or held by another program.</returns>
    public static KeyFile? Read(string path)
    {
        try
        {
            return Parse(AtomicFile.Read(path));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <returns><see langword="null"/> when this is not the content of a complete key file.</returns>
    public static KeyFile? Parse(byte[] content)
    {
        try
        {
            var keys = JsonSerializer.Deserialize(content, KeyFileJson.Default.KeyFile);
            return keys is { Version: >= 1 }
                && DataFolder.IsLedgerName(keys.Ledger)
                && keys.Kdf.IsAcceptable
                && keys.Password.HasValidLengths
                && keys.Recovery.HasValidLengths
                ? keys
                : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    public void Save(string path) => AtomicFile.Write(path, JsonSerializer.SerializeToUtf8Bytes(this, KeyFileJson.Default.KeyFile));
}

[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    WriteIndented = true,
    RespectNullableAnnotations = true,
    RespectRequiredConstructorParameters = true)]
[JsonSerializable(typeof(KeyFile))]
internal sealed partial class KeyFileJson : JsonSerializerContext;
