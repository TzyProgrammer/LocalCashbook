using Avalonia.Controls;

namespace LocalCashbook.App.Controls;

/// <summary>
/// A grid with the seven columns of the ledger. The headings, the yellow line, every transaction, and the totals
/// all use it, so they line up at any width.
/// </summary>
public sealed class LedgerLine : Grid
{
    public LedgerLine()
    {
        ColumnDefinitions.AddRange(
        [
            new ColumnDefinition(96, GridUnitType.Pixel),
            Column(18, 120),
            Column(23, 150),
            Column(16, 112),
            Column(11, 104),
            Column(11, 104),
            Column(12, 110),
        ]);
    }

    protected override Type StyleKeyOverride => typeof(Grid);

    // Below its smallest width, a column would cut off an amount in the millions.
    private static ColumnDefinition Column(double share, double smallest) => new(share, GridUnitType.Star) { MinWidth = smallest };
}
