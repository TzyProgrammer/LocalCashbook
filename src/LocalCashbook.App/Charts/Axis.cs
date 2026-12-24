namespace LocalCashbook.App.Charts;

/// <summary>Chooses the round amounts along the side of a chart.</summary>
internal static class Axis
{
    private static readonly long[] Digits = [1, 2, 5];

    /// <returns>Zero and its multiples, for example 0, 500.000, and 1.000.000. At least two steps fit in the range.</returns>
    public static IReadOnlyList<long> Ticks(long lowest, long highest)
    {
        var range = highest - lowest;
        var step = 1L;
        for (var power = 1L; power <= range; power *= 10)
        {
            step = Digits.Select(digit => power * digit).LastOrDefault(candidate => 2 * candidate <= range, step);
        }

        var ticks = new List<long>();
        for (var tick = lowest / step * step; tick <= highest; tick += step)
        {
            ticks.Add(tick);
        }

        return ticks;
    }
}
