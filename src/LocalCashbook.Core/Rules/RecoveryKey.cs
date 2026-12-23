using System.Security.Cryptography;

namespace LocalCashbook.Core.Rules;

/// <summary>
/// The key that opens the ledger when the password is forgotten: 24 characters, about 119 bits,
/// written as six groups of four.
/// </summary>
public static class RecoveryKey
{
    public const int GroupLength = 4;
    public const int GroupCount = 6;

    // No 0, O, 1, I, or L, because they look alike on paper.
    private const string Alphabet = "ABCDEFGHJKMNPQRSTUVWXYZ23456789";

    public static string Generate() => Join(RandomNumberGenerator.GetString(Alphabet, GroupLength * GroupCount));

    public static IReadOnlyList<string> Groups(string key) => [.. Compact(key).Chunk(GroupLength).Select(g => new string(g))];

    /// <summary>Accepts any case and any separators, as long as all 24 characters are there.</summary>
    public static bool TryNormalize(string? text, out string key)
    {
        var compact = Compact(text ?? string.Empty);
        var isComplete = compact.Length == GroupLength * GroupCount && compact.All(c => Alphabet.Contains(c, StringComparison.Ordinal));
        key = isComplete ? Join(compact) : string.Empty;
        return isComplete;
    }

    private static string Compact(string text) => string.Concat(text.Where(char.IsLetterOrDigit)).ToUpperInvariant();

    private static string Join(string compact) => string.Join('-', compact.Chunk(GroupLength).Select(g => new string(g)));
}
