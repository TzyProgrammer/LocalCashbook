using System.Text.Json.Serialization;

namespace LocalCashbook.Core.Storage;

/// <summary>
/// The cost of turning a password into a key. It is stored in keys.json, so it can be raised later
/// without breaking files made today.
/// </summary>
internal sealed record KdfSettings(
    string Name,
    [property: JsonPropertyName("memoryKiB")] int MemoryKiB,
    int Iterations,
    int Lanes)
{
    private const string Argon2id = "argon2id";

    /// <summary>The second option recommended by RFC 9106, section 4.</summary>
    public static KdfSettings Default { get; } = new(Argon2id, 64 * 1024, 3, 4);

    /// <summary>Refuses values that would make the key weak, or use up the memory of the computer.</summary>
    [JsonIgnore]
    public bool IsAcceptable =>
        Name == Argon2id
        && MemoryKiB is >= 64 * 1024 and <= 1024 * 1024
        && Iterations is >= 3 and <= 20
        && Lanes is >= 1 and <= 16;
}
