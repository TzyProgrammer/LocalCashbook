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
            new ColumnDefinition(116, GridUnitType.Pixel),
            Column(17.5, 120),
            Column(21.5, 126),
            Column(15, 104),
            Column(12, 116),
            Column(12, 116),
            Column(13, 118),
        ]);
    }

    protected override Type StyleKeyOverride => typeof(Grid);

    // Below its smallest width, a column would cut off an amount in the hundreds of millions.
    private static ColumnDefinition Column(double share, double smallest) => new(share, GridUnitType.Star) { MinWidth = smallest };
}
