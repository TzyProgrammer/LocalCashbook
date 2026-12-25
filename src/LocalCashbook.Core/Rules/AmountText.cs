using System.Globalization;
using System.Text.RegularExpressions;
using static LocalCashbook.Core.Rules.Languages;

namespace LocalCashbook.Core.Rules;

/// <summary>
/// Reads and writes rupiah the way people type them: 25rb, 1,2jt, 25.000, or Rp 45.000. In English, the point and the
/// comma change places, and 25k and 1.2m are short forms as well.
/// </summary>
public static partial class AmountText
{
    /// <summary>One rupiah below a trillion. Anything larger is a typing mistake.</summary>
    public const long Maximum = 999_999_999_999;

    // Fixed here instead of taken from a culture, so the result never depends on the operating system.
    private static readonly NumberFormatInfo Indonesian = new() { NumberGroupSeparator = ".", NumberDecimalSeparator = "," };

    private static readonly NumberFormatInfo English = new() { NumberGroupSeparator = ",", NumberDecimalSeparator = "." };

    private static NumberFormatInfo Signs => Say(Indonesian, English);

    public static string Format(long amount) => amount.ToString("#,0", Signs);

    /// <summary>Rp45.000</summary>
    public static string Rupiah(long amount) => $"Rp{Format(amount)}";

    /// <summary>500rb, 1,5jt, or 2M for miliar: short enough to stand next to a chart.</summary>
    public static string Abbreviate(long amount)
    {
        return Math.Abs(amount) switch
        {
            >= 1_000_000_000 => In(1_000_000_000, Say("M", "bn")),
            >= 1_000_000 => In(1_000_000, Say("jt", "m")),
            >= 1_000 => In(1_000, Say("rb", "k")),
            _ => Format(amount),
        };

        string In(int unit, string name) => ((decimal)amount / unit).ToString("0.##", Signs) + name;
    }

    /// <summary>Millions without a unit, such as 5,35, for a chart that names the unit in its title.</summary>
    public static string Millions(long amount, int decimals) =>
        amount == 0 ? "0" : ((decimal)amount / 1_000_000).ToString($"F{decimals}", Signs);

    /// <summary>48,9% for 0.489.</summary>
    public static string Percent(decimal fraction, int decimals = 1) => (fraction * 100).ToString($"N{decimals}", Signs) + "%";

    /// <returns>Whole rupiah, zero for an empty text, or <see langword="null"/> when the text cannot be read.</returns>
    public static long? Parse(string? text)
    {
        var compact = Whitespace().Replace(text ?? string.Empty, string.Empty).ToLowerInvariant();
        if (compact.StartsWith("rp", StringComparison.Ordinal))
        {
            compact = compact[2..].TrimStart('.');
        }

        if (compact.Length == 0)
        {
            return 0;
        }

        var amount = Shorthand().Match(compact) is { Success: true } shorthand
            ? ParseShorthand(shorthand.Groups["number"].Value, shorthand.Groups["unit"].Value)
            : ParsePlain(compact);

        return amount is >= 0 and <= Maximum ? amount : null;
    }

    private static long? ParseShorthand(string number, string unit)
    {
        // In Indonesian, "2m" is more likely to mean two miliar, so there it is better not understood than misread.
        var isEnglish = Current == Language.English && unit is "k" or "m";
        if (unit == "m" && !isEnglish)
        {
            return null;
        }

        // "1.500rb" is one and a half million, but "1.125jt" means 1,125 million. Nobody writes thousands of juta.
        var isMillion = unit is "jt" or "juta" or "m";
        var isGrouped = !isMillion && (isEnglish ? GroupedByThousandWithCommas() : GroupedByThousand()).IsMatch(number);
        var normalized = isGrouped
            ? number.Replace(isEnglish ? "," : ".", string.Empty, StringComparison.Ordinal)
            : number.Replace(',', '.');

        return decimal.TryParse(normalized, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var value)
            && value <= Maximum
            ? (long)Math.Round(value * (isMillion ? 1_000_000 : 1_000), MidpointRounding.AwayFromZero)
            : null;
    }

    private static long? ParsePlain(string number)
    {
        // Bank apps copy amounts as 45.000,00 or 45,000.00.
        if (WithCents().Match(number) is { Success: true } cents)
        {
            number = cents.Groups["whole"].Value;
        }

        var isPlain = Digits().IsMatch(number);
        var isGrouped = GroupedByThousand().IsMatch(number) || GroupedByThousandWithCommas().IsMatch(number);
        if (!isPlain && !isGrouped)
        {
            return null;
        }

        var digits = number.Replace(".", string.Empty, StringComparison.Ordinal).Replace(",", string.Empty, StringComparison.Ordinal);
        return long.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out var value) ? value : null;
    }

    [GeneratedRegex(@"\s")]
    private static partial Regex Whitespace();

    [GeneratedRegex(@"^(?<number>\d+(?:[.,]\d+)?|\d{1,3}(?:\.\d{3})+|\d{1,3}(?:,\d{3})+)(?<unit>rb|ribu|k|jt|juta|m)$")]
    private static partial Regex Shorthand();

    [GeneratedRegex(@"^\d+$")]
    private static partial Regex Digits();

    [GeneratedRegex(@"^\d{1,3}(\.\d{3})+$")]
    private static partial Regex GroupedByThousand();

    [GeneratedRegex(@"^\d{1,3}(,\d{3})+$")]
    private static partial Regex GroupedByThousandWithCommas();

    [GeneratedRegex(@"^(?<whole>\d{1,3}(?:\.\d{3})+),00$|^(?<whole>\d{1,3}(?:,\d{3})+)\.00$")]
    private static partial Regex WithCents();
}
