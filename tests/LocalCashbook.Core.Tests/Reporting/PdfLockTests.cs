using System.Text;
using LocalCashbook.Core.Reporting;
using UglyToad.PdfPig;
using UglyToad.PdfPig.Exceptions;

namespace LocalCashbook.Core.Tests.Reporting;

public class PdfLockTests
{
    private const string Password = "teh manis 2027";

    [Theory]
    [InlineData("teh manis 2027")]
    [InlineData("k\u00E9but\u00FChan \u2615 rahasia")]
    [InlineData("a very long password that somebody has made with the help of a password manager, because it can, and that has more than 127 characters")]
    public void Another_program_opens_the_file_with_the_password(string password)
    {
        var locked = PdfLock.Apply(CreatePdf("Gaji 5.000.000"), password);
        using var file = PdfDocument.Open(locked, new ParsingOptions { Password = password });
        Assert.True(file.IsEncrypted);
        Assert.Equal("Gaji 5.000.000", file.GetPage(1).Text);
        Assert.Equal("Laporan (Maret) \\ 2027", file.Information.Title);
    }

    /// <summary>A reader turns wide digits, or one letter for "fi", into the normal ones before it tries a password.</summary>
    [Fact]
    public void Letters_that_only_look_different_are_the_same()
    {
        var locked = PdfLock.Apply(CreatePdf("Gaji 5.000.000"), "kop\uFB01 \uFF11\uFF12\uFF13");
        using var file = PdfDocument.Open(locked, new ParsingOptions { Password = "kopfi 123" });
        Assert.Equal(1, file.NumberOfPages);
    }

    [Theory]
    [InlineData("")]
    [InlineData("teh manis 2026")]
    [InlineData("Teh manis 2027")]
    public void Without_the_password_it_stays_closed(string password)
    {
        var locked = PdfLock.Apply(CreatePdf("Gaji 5.000.000"), Password);
        Assert.Throws<PdfDocumentEncryptedException>(() => PdfDocument.Open(locked, new ParsingOptions { Password = password }));
    }

    [Fact]
    public void Nothing_about_the_owner_can_be_read_in_the_file_itself()
    {
        var locked = Encoding.Latin1.GetString(PdfLock.Apply(CreatePdf("Gaji 5.000.000"), Password));
        Assert.All((string[])["Gaji", "Laporan", "4C61706F72616E", Password], secret => Assert.DoesNotContain(secret, locked, StringComparison.OrdinalIgnoreCase));

        // The structure of the file is not a secret.
        Assert.StartsWith("%PDF-2.0", locked, StringComparison.Ordinal);
        Assert.Contains("/CFM /AESV3", locked, StringComparison.Ordinal);
    }

    [Fact]
    public void The_same_file_never_looks_the_same_twice()
    {
        var pdf = CreatePdf("Gaji 5.000.000");
        Assert.NotEqual(PdfLock.Apply(pdf, Password), PdfLock.Apply(pdf, Password));
    }

    [Fact]
    public void A_file_that_was_made_in_another_way_is_refused()
    {
        var pdf = Encoding.Latin1.GetBytes(Encoding.Latin1.GetString(CreatePdf("Halo")).Replace("xref\n0", "xref\n1", StringComparison.Ordinal));
        Assert.Throws<InvalidDataException>(() => PdfLock.Apply(pdf, Password));
    }

    /// <summary>Written by hand, with every kind of word that can be in a PDF from the drawing engine.</summary>
    private static byte[] CreatePdf(string text)
    {
        var content = $"BT /F1 24 Tf 72 700 Td ({text}) Tj ET";
        string[] objects =
        [
            @"<</Title (Laporan \(Maret\) \\ 20\0627)" + "\n/Author <4C6F63616C>>>",
            "<</Type /Catalog\n/Pages 3 0 R>>",
            "<</Type /Pages\n/Count 1\n/Kids [4 0 R]>>",
            "<</Type /Page\n/Parent 3 0 R\n/MediaBox [0 0 595.5 842.25]\n/Resources <</Font <</F1 6 0 R>>>>\n/Contents 5 0 R>>",
            $"<</Length {content.Length}>> stream\n{content}\nendstream",
            "<</Type /Font\n/Subtype /Type1\n/BaseFont /Helvetica>>",
        ];
        var (pdf, table) = ("%PDF-1.4\n%\u00D3\u00EB\u00E9\u00E1\n", $"xref\n0 {objects.Length + 1}\n0000000000 65535 f \n");
        foreach (var (one, i) in objects.Select((one, i) => (one, i)))
        {
            table += $"{pdf.Length:0000000000} 00000 n \n";
            pdf += $"{i + 1} 0 obj\n{one}\nendobj\n";
        }

        return Encoding.Latin1.GetBytes($"{pdf}{table}trailer\n<</Size {objects.Length + 1}\n/Root 2 0 R\n/Info 1 0 R>>\nstartxref\n{pdf.Length}\n%%EOF");
    }
}
