using Avalonia;
using Avalonia.Controls;
using Avalonia.Skia.Helpers;
using SkiaSharp;

namespace LocalCashbook.App;

/// <summary>Draws pages of A4 paper that are on the screen into a PDF. The text stays text, and the charts stay sharp at any size.</summary>
internal static class PdfPrinter
{
    /// <summary>A PDF is measured in points of 1/72 inch, and the screen in units of 1/96 inch.</summary>
    private const float PointsPerUnit = 72f / 96;

    private static readonly SKSize A4 = new(595.28f, 841.89f);

    public static async Task<byte[]> PrintAsync(string title, IEnumerable<Control> pages)
    {
        using var content = new MemoryStream();
        using (var document = SKDocument.CreatePdf(content, new SKDocumentPdfMetadata(rasterDpi: 300) { Title = title, Author = CommonStrings.AppName }))
        {
            foreach (var page in pages)
            {
                using var drawing = await DrawAsync(page);
                using var canvas = document.BeginPage(A4.Width, A4.Height);
                canvas.Scale(PointsPerUnit);
                canvas.DrawPicture(drawing);
                document.EndPage();
            }

            document.Close();
        }

        return content.ToArray();
    }

    /// <summary>Remembers every line and letter first, because Avalonia itself does not draw any smaller than on the screen.</summary>
    private static async Task<SKPicture> DrawAsync(Control page)
    {
        var size = page.Bounds.Size;
        using var recorder = new SKPictureRecorder();
        using var canvas = recorder.BeginRecording(new SKRect(0, 0, (float)size.Width, (float)size.Height));
        await DrawingContextHelper.RenderAsync(canvas, page, new Rect(size), new Vector(96, 96));
        return recorder.EndRecording();
    }
}
