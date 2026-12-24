namespace LocalCashbook.Core.Contracts;

/// <summary>Writes the figures of a period to a file for Excel or Word. Those files are not encrypted.</summary>
/// <remarks>
/// Writing a file throws an <see cref="IOException"/> when it fails, and a <see cref="FileInUseException"/> when
/// another program has the old file open. The old file is then still complete.
/// </remarks>
public interface IReports
{
    /// <summary>Reads the figures. Both files are made from the result, so they say the same as the screen.</summary>
    /// <param name="period">Must have started already.</param>
    /// <exception cref="VaultLockedException">The ledger is locked.</exception>
    Task<Report> GetAsync(Period period);

    Task ExportExcelAsync(Report report, string path);

    /// <param name="charts">Shown in this order, after the table with the categories.</param>
    Task ExportWordAsync(Report report, IReadOnlyList<ChartImage> charts, string path);
}
