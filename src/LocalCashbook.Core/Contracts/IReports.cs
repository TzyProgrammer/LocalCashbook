namespace LocalCashbook.Core.Contracts;

/// <summary>Writes the figures of a period to a file for Excel, or the pages about them to a PDF.</summary>
/// <remarks>
/// Writing a file throws an <see cref="IOException"/> when it fails, and a <see cref="FileInUseException"/> when
/// another program has the old file open. The old file is then still complete. With a password, the content never
/// reaches the disk without being encrypted. Without one, everybody can read the file.
/// </remarks>
public interface IReports
{
    /// <summary>Reads the figures. Both files are made from the result, so they say the same as the screen.</summary>
    /// <param name="period">Must have started already.</param>
    /// <exception cref="VaultLockedException">The ledger is locked.</exception>
    Task<Report> GetAsync(Period period);

    Task ExportExcelAsync(Report report, string path, string? password = null);

    /// <param name="pages">The complete PDF, because only the user interface knows how to draw one.</param>
    Task ExportPdfAsync(byte[] pages, string path, string? password = null);
}
