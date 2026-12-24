using System.Globalization;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using LocalCashbook.Core.Contracts;
using LocalCashbook.Core.Rules;
using A = DocumentFormat.OpenXml.Drawing;
using Pictures = DocumentFormat.OpenXml.Drawing.Pictures;
using Wordprocessing = DocumentFormat.OpenXml.Drawing.Wordprocessing;

namespace LocalCashbook.Core.Reporting;

/// <summary>
/// A document on A4 paper: the totals, the categories, the charts, and the largest expenses. It is made with the
/// styles for headings that Word knows, so it can be changed there like any other document.
/// </summary>
internal sealed class WordReport
{
    private const string Ink = "17203A";
    private const string MutedInk = "55607C";
    private const string Rule = "CFDAEC";
    private const string Blue = "2A3FB5";
    private const string Red = "BE1E2D";

    private const string TitleStyle = "Heading1";
    private const string HeadingStyle = "Heading2";
    private const string SmallStyle = "Caption";

    // In twentieths of a point, the unit that Word uses. A4 with margins of two centimetres leaves 9638.
    private const int PaperWidth = 11906;
    private const int PaperHeight = 16838;
    private const int Margin = 1134;
    private const int TextWidth = PaperWidth - (2 * Margin);

    // Pictures are measured in yet another unit.
    private const long UnitsPerPixel = 9525;

    private const string TableTextSize = "20";
    private const string NoBreakSpace = "\u00A0";
    private const int LongestBar = 150;
    private const int BarHeight = 9;

    /// <summary>One red pixel. Stretched to the right length, it is a bar in the table that every program can show.</summary>
    private const string RedPixel = "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAIAAACQd1PeAAAADElEQVR42mPYJ6cLAAKnAQqEjdA1AAAAAElFTkSuQmCC";

    private readonly Report _report;
    private readonly MainDocumentPart _main;
    private readonly Body _body = new();

    private uint _pictures;

    private WordReport(Report report, MainDocumentPart main) => (_report, _main) = (report, main);

    private Dashboard Data => _report.Dashboard;

    public static void Write(Report report, IReadOnlyList<ChartImage> charts, DateOnly today, Stream stream)
    {
        using var file = WordprocessingDocument.Create(stream, WordprocessingDocumentType.Document);
        file.PackageProperties.Title = ReportText.Title(report.Dashboard.Period);
        file.PackageProperties.Creator = "LocalCashbook";
        new WordReport(report, file.AddMainDocumentPart()).Write(charts, today);
    }

    private void Write(IReadOnlyList<ChartImage> charts, DateOnly today)
    {
        AddStyles();
        AddParagraph(ReportText.Title(Data.Period), TitleStyle);
        AddParagraph(ReportText.Summary(Data));
        if (ReportText.Comparison(Data) is { } comparison)
        {
            AddParagraph(comparison);
        }

        AddTotals();
        AddCategories();
        foreach (var chart in charts)
        {
            AddChart(chart);
        }

        AddLargest();
        _body.Append(CreatePage(today));
        _main.Document = new Document(_body);
        _main.Document.Save();
    }

    private void AddTotals() => AddTable(
        [(7000, false), (TextWidth - 7000, true)],
        [
            [new(ReportText.Income), new(AmountText.Format(Data.Totals.Income), Blue, IsBold: true)],
            [new(ReportText.Expense), new(AmountText.Format(Data.Totals.Expense), Red, IsBold: true)],
            [new(ReportText.Difference, IsBold: true), new(AmountText.Format(Data.Totals.Difference), IsBold: true, IsTotal: true)],
            [new(ReportText.SavingsRate), new(ReportText.SavingsRateOf(Data.Totals))],
            [new(ReportText.AveragePerDay), new(AmountText.Format(Data.AveragePerDay))],
        ],
        hasHeader: false,
        hasTotal: false);

    private void AddCategories()
    {
        AddParagraph(ReportText.ExpensePerCategory, HeadingStyle);
        if (Data.Categories is not [var largest, ..])
        {
            AddParagraph(ReportText.NoExpense);
            return;
        }

        AddTable(
            [(3600, false), (2438, false), (2200, true), (1400, true)],
            [
                [new(ReportText.Category), new(string.Empty), new(ReportText.Amount), new(ReportText.Share)],
                .. Data.Categories.Select(category => (IReadOnlyList<Cell>)
                [
                    new(category.Name),
                    new(string.Empty, Bar: (double)category.Expense / largest.Expense),
                    new(AmountText.Format(category.Expense)),
                    new(AmountText.Percent((decimal)category.Expense / Data.Totals.Expense), MutedInk),
                ]),
                [new(ReportText.Total), new(string.Empty), new(AmountText.Format(Data.Totals.Expense), IsTotal: true), new(AmountText.Percent(1, 0))],
            ],
            hasHeader: true,
            hasTotal: true);
    }

    private void AddChart(ChartImage chart)
    {
        AddParagraph(chart.Title, HeadingStyle);
        if (chart.Summary.Length > 0)
        {
            AddParagraph(chart.Summary, SmallStyle);
        }

        var image = _main.AddImagePart(ImagePartType.Png);
        using (var content = new MemoryStream(chart.Png.ToArray()))
        {
            image.FeedData(content);
        }

        _body.Append(new Paragraph(CreatePicture(_main.GetIdOfPart(image), chart.Width, chart.Height, chart.Description)));
    }

    private void AddLargest()
    {
        if (Data.Largest.Count == 0)
        {
            return;
        }

        AddParagraph(ReportText.LargestTitle(Data), HeadingStyle);
        AddTable(
            [(3900, false), (2600, false), (1500, false), (TextWidth - 8000, true)],
            [
                [new(ReportText.Note), new(ReportText.Category), new(ReportText.Date), new(ReportText.Amount)],
                .. Data.Largest.Select(one => (IReadOnlyList<Cell>)
                [
                    new(one.Title), new(one.Category, MutedInk), new(DateText.Compact(one.Date), MutedInk), new(AmountText.Format(one.Amount)),
                ]),
            ],
            hasHeader: true,
            hasTotal: false);
    }

    private void AddParagraph(string text, string? style = null)
    {
        var paragraph = new Paragraph(CreateRun(text));
        if (style is not null)
        {
            paragraph.PrependChild(new ParagraphProperties(new ParagraphStyleId { Val = style }));
        }

        _body.Append(paragraph);
    }

    /// <summary>Only has lines between its rows, like the tables on the screen. Amounts are on the right.</summary>
    private void AddTable(IReadOnlyList<(int Width, bool IsAmount)> columns, IReadOnlyList<IReadOnlyList<Cell>> rows, bool hasHeader, bool hasTotal)
    {
        var table = new Table(
            new TableProperties(
                new TableWidth { Width = Text(columns.Sum(column => column.Width)), Type = TableWidthUnitValues.Dxa },
                new TableBorders(
                    new BottomBorder { Val = BorderValues.Single, Size = 4, Color = Rule },
                    new InsideHorizontalBorder { Val = BorderValues.Single, Size = 4, Color = Rule }),
                new TableLayout { Type = TableLayoutValues.Fixed },
                new TableCellMarginDefault(
                    new TopMargin { Width = "50", Type = TableWidthUnitValues.Dxa },
                    new TableCellLeftMargin { Width = 60, Type = TableWidthValues.Dxa },
                    new BottomMargin { Width = "50", Type = TableWidthUnitValues.Dxa },
                    new TableCellRightMargin { Width = 60, Type = TableWidthValues.Dxa })),
            new TableGrid(columns.Select(column => new GridColumn { Width = Text(column.Width) })));

        for (var i = 0; i < rows.Count; i++)
        {
            var isHeader = hasHeader && i == 0;
            var isTotal = hasTotal && i == rows.Count - 1;
            var properties = new TableRowProperties(new CantSplit());
            if (isHeader)
            {
                properties.Append(new TableHeader());
            }

            var row = new TableRow(properties);
            for (var j = 0; j < columns.Count; j++)
            {
                var cell = isHeader ? rows[i][j] with { Color = MutedInk, IsBold = true } : isTotal ? rows[i][j] with { IsBold = true } : rows[i][j];

                // The heading of a table never stays behind alone at the bottom of a page.
                row.Append(CreateCell(cell, columns[j].Width, columns[j].IsAmount, hasLineAbove: isTotal, staysWithNext: i < 2));
            }

            table.Append(row);
        }

        _body.Append(table);
        _body.Append(new Paragraph(new ParagraphProperties(new SpacingBetweenLines { After = "0", Line = "120", LineRule = LineSpacingRuleValues.Exact })));
    }

    private TableCell CreateCell(Cell cell, int width, bool isAmount, bool hasLineAbove, bool staysWithNext)
    {
        var properties = new TableCellProperties(new TableCellWidth { Width = Text(width), Type = TableWidthUnitValues.Dxa });
        if (hasLineAbove)
        {
            properties.Append(new TableCellBorders(new TopBorder { Val = BorderValues.Single, Size = 12, Color = Ink }));
        }

        properties.Append(new TableCellVerticalAlignment { Val = TableVerticalAlignmentValues.Center });
        var layout = new ParagraphProperties();
        if (staysWithNext)
        {
            layout.Append(new KeepNext());
        }

        layout.Append(new SpacingBetweenLines { Before = "0", After = "0" });
        layout.Append(new Justification { Val = isAmount ? JustificationValues.Right : JustificationValues.Left });

        layout.Append(new ParagraphMarkRunProperties(new FontSize { Val = TableTextSize }));
        var paragraph = new Paragraph(layout);
        if (cell.Bar is { } share)
        {
            paragraph.Append(CreateBar(share));
        }

        // Even without words, there is text next to a bar, so that it stands on the same line as the text in the other cells.
        paragraph.Append(CreateRun(cell.Bar is null ? cell.Text : NoBreakSpace, cell));
        return new TableCell(properties, paragraph);
    }

    private static Run CreateRun(string text, Cell? cell = null)
    {
        var run = new Run();
        if (cell is not null)
        {
            var look = new RunProperties();
            if (cell.IsBold)
            {
                look.Append(new Bold());
            }

            if (cell.Color is { } color)
            {
                look.Append(new Color { Val = color });
            }

            look.Append(new FontSize { Val = TableTextSize });
            if (cell.IsTotal)
            {
                look.Append(new Underline { Val = UnderlineValues.Double });
            }

            run.Append(look);
        }

        run.Append(new Text(ReportText.Clean(text)) { Space = SpaceProcessingModeValues.Preserve });
        return run;
    }

    private Run CreateBar(double share)
    {
        const string id = "RedPixel";
        if (!_main.Parts.Any(part => part.RelationshipId == id))
        {
            using var pixel = new MemoryStream(Convert.FromBase64String(RedPixel));
            _main.AddImagePart(ImagePartType.Png, id).FeedData(pixel);
        }

        // The amount is in the same row, so there is nothing to describe.
        return CreatePicture(id, Math.Max(1, (int)(LongestBar * share)), BarHeight, description: string.Empty);
    }

    private Run CreatePicture(string part, int width, int height, string description)
    {
        var id = ++_pictures;
        var name = string.Create(CultureInfo.InvariantCulture, $"Gambar {id}");
        var (wide, high) = (width * UnitsPerPixel, height * UnitsPerPixel);
        var picture = new Pictures.Picture(
            new Pictures.NonVisualPictureProperties(
                new Pictures.NonVisualDrawingProperties { Id = id, Name = name },
                new Pictures.NonVisualPictureDrawingProperties()),
            new Pictures.BlipFill(new A.Blip { Embed = part }, new A.Stretch(new A.FillRectangle())),
            new Pictures.ShapeProperties(
                new A.Transform2D(new A.Offset { X = 0, Y = 0 }, new A.Extents { Cx = wide, Cy = high }),
                new A.PresetGeometry(new A.AdjustValueList()) { Preset = A.ShapeTypeValues.Rectangle }));
        return new Run(new Drawing(new Wordprocessing.Inline(
            new Wordprocessing.Extent { Cx = wide, Cy = high },
            new Wordprocessing.DocProperties { Id = id, Name = name, Description = ReportText.Clean(description) },
            new A.Graphic(new A.GraphicData(picture) { Uri = "http://schemas.openxmlformats.org/drawingml/2006/picture" }))
        {
            DistanceFromTop = 0,
            DistanceFromBottom = 0,
            DistanceFromLeft = 0,
            DistanceFromRight = 0,
        }));
    }

    private void AddStyles()
    {
        var normal = new Style(new StyleName { Val = "Normal" }, new PrimaryStyle()) { Type = StyleValues.Paragraph, StyleId = "Normal", Default = true };
        var styles = new Styles(
            new DocDefaults(
                new RunPropertiesDefault(new RunPropertiesBaseStyle(
                    new RunFonts { Ascii = "Calibri", HighAnsi = "Calibri", EastAsia = "Calibri", ComplexScript = "Calibri" },
                    new Color { Val = Ink },
                    new FontSize { Val = "22" },
                    new Languages { Val = "id-ID" })),
                new ParagraphPropertiesDefault(new ParagraphPropertiesBaseStyle(new SpacingBetweenLines { After = "120" }))),
            normal,
            CreateStyle(TitleStyle, "heading 1", size: 40, before: 0, after: 80, level: 0),
            CreateStyle(HeadingStyle, "heading 2", size: 26, before: 280, after: 60, level: 1),
            CreateStyle(SmallStyle, "caption", size: 19, before: 0, after: 80, level: null));
        _main.AddNewPart<StyleDefinitionsPart>().Styles = styles;

        // Without this, Word opens the document in compatibility mode.
        _main.AddNewPart<DocumentSettingsPart>().Settings = new Settings(new Compatibility(new CompatibilitySetting
        {
            Name = CompatSettingNameValues.CompatibilityMode,
            Uri = "http://schemas.microsoft.com/office/word",
            Val = "15",
        }));
    }

    /// <param name="level">The level of a heading, or <see langword="null"/> for small text.</param>
    private static Style CreateStyle(string id, string name, int size, int before, int after, int? level)
    {
        var layout = new StyleParagraphProperties(new KeepNext(), new SpacingBetweenLines { Before = Text(before), After = Text(after) });
        var look = new StyleRunProperties();
        if (level is not null)
        {
            layout.Append(new OutlineLevel { Val = level });
            look.Append(new Bold());
        }

        look.Append(new Color { Val = level is null ? MutedInk : Ink }, new FontSize { Val = Text(size) });
        return new Style(new StyleName { Val = name }, new BasedOn { Val = "Normal" }, new NextParagraphStyle { Val = "Normal" }, new PrimaryStyle(), layout, look)
        {
            Type = StyleValues.Paragraph,
            StyleId = id,
        };
    }

    /// <summary>The paper, and the line at the bottom of every page.</summary>
    private SectionProperties CreatePage(DateOnly today)
    {
        var footer = _main.AddNewPart<FooterPart>();
        footer.Footer = new Footer(new Paragraph(
            new ParagraphProperties(
                new ParagraphStyleId { Val = SmallStyle },
                new Tabs(new TabStop { Val = TabStopValues.Right, Position = TextWidth })),
            CreateRun(ReportText.MadeOn(today)),
            new Run(new TabChar()),
            CreateRun("Halaman "),
            new SimpleField(CreateRun("1")) { Instruction = "PAGE" },
            CreateRun(" dari "),
            new SimpleField(CreateRun("1")) { Instruction = "NUMPAGES" }));
        return new SectionProperties(
            new FooterReference { Type = HeaderFooterValues.Default, Id = _main.GetIdOfPart(footer) },
            new PageSize { Width = PaperWidth, Height = PaperHeight },
            new PageMargin { Top = Margin, Bottom = Margin, Left = Margin, Right = Margin, Header = 567, Footer = 567 });
    }

    private static string Text(int number) => number.ToString(CultureInfo.InvariantCulture);

    /// <param name="Color">As in 17203A, or the usual colour when empty.</param>
    /// <param name="IsTotal">Closed with a double line, the way bookkeepers do.</param>
    /// <param name="Bar">The length of a bar from 0 to 1, instead of text.</param>
    private sealed record Cell(string Text, string? Color = null, bool IsBold = false, bool IsTotal = false, double? Bar = null);
}
