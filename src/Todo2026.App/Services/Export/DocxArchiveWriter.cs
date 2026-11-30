using System.IO;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using Todo2026.Core.Domain;

namespace Todo2026.App.Services.Export;

// The DOCX export of the ARCHIVE (system-use-cases *Export ARCHIVE*, D-19): a document to read, with a title paragraph, the date
// range, and one section per ITEM in the given order (the caller passes them ArchivedDate descending).
//
// Why the Open XML SDK (D-16): the export needs styles, headings, runs with colour and shading and external hyperlink
// relationships, which the hand-written DocxWriter of the empty note (System.IO.Packaging, five fixed parts) does not do. The SDK
// writes them through a typed object model, and its OpenXmlValidator lets every test prove the package is schema-valid: Word
// refuses a malformed package with "unreadable content", and the schema enforces details such as the child order of run
// properties (research Pitfall 5) that hand-written XML gets wrong silently. The SDK is referenced by the App project only:
// Core may reference only LiteDB and YamlDotNet (research Pitfall 4).
public static class DocxArchiveWriter
{
    public const string DocumentTitle = "Todo2026 archive";

    private const string TitleStyle = "Title";
    private const string Heading1Style = "Heading1";
    private const string MetadataStyle = "Metadata";

    // The application's text-secondary colour for the metadata lines.
    private const string MutedColour = "6B7694";

    // Writes the document into the stream (writable and seekable; a MemoryStream or the FileStream of the temporary file).
    public static void Write(Stream stream, DateOnly from, DateOnly to, IReadOnlyList<Item> items, string dataPath)
    {
        ArgumentNullException.ThrowIfNull(stream);
        ArgumentNullException.ThrowIfNull(items);
        ArgumentException.ThrowIfNullOrEmpty(dataPath);

        using var document = WordprocessingDocument.Create(stream, WordprocessingDocumentType.Document);
        var main = document.AddMainDocumentPart();
        AddStyles(main);
        AddSettings(main);

        var body = new Body();
        body.Append(StyledParagraph(TitleStyle, DocumentTitle));
        body.Append(StyledParagraph(MetadataStyle, DateText.Format(from) + " - " + DateText.Format(to)));

        foreach (var item in items)
        {
            ArgumentNullException.ThrowIfNull(item, nameof(items));
            body.Append(StyledParagraph(Heading1Style, item.Title));
            AppendPlainText(body, item.Description);
        }

        // A4 with 1 inch margins, the page of the empty note (DocxWriter).
        body.Append(new SectionProperties(
            new PageSize { Width = 11906U, Height = 16838U },
            new PageMargin { Top = 1440, Right = 1440U, Bottom = 1440, Left = 1440U, Header = 708U, Footer = 708U, Gutter = 0U }));
        main.Document = new Document(body);
    }

    // One paragraph per line of a plain text field (Description): the USER's line breaks become paragraphs.
    private static void AppendPlainText(Body body, string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return;
        }

        foreach (var line in text.ReplaceLineEndings("\n").Split('\n'))
        {
            body.Append(line.Length == 0 ? new Paragraph() : new Paragraph(TextRun(line)));
        }
    }

    private static Paragraph StyledParagraph(string styleId, string text) =>
        new(new ParagraphProperties(new ParagraphStyleId { Val = styleId }), TextRun(text));

    private static Run TextRun(string text) => new(new Text(text) { Space = SpaceProcessingModeValues.Preserve });

    // Normal (the default paragraph style), Title, Heading 1 and the muted Metadata style. The style names are Word's built-in
    // names ("heading 1", "Title"), so Word lists the headings in its navigation pane.
    private static void AddStyles(MainDocumentPart main)
    {
        var part = main.AddNewPart<StyleDefinitionsPart>();
        part.Styles = new Styles(
            new DocDefaults(
                new RunPropertiesDefault(new RunPropertiesBaseStyle(
                    new RunFonts { Ascii = "Calibri", HighAnsi = "Calibri", EastAsia = "Calibri", ComplexScript = "Calibri" },
                    new FontSize { Val = "22" },
                    new FontSizeComplexScript { Val = "22" })),
                new ParagraphPropertiesDefault(new ParagraphPropertiesBaseStyle(
                    new SpacingBetweenLines { After = "120", Line = "264", LineRule = LineSpacingRuleValues.Auto }))),
            new Style(new StyleName { Val = "Normal" }, new PrimaryStyle())
            {
                Type = StyleValues.Paragraph,
                StyleId = "Normal",
                Default = true,
            },
            new Style(
                new StyleName { Val = "Title" },
                new BasedOn { Val = "Normal" },
                new NextParagraphStyle { Val = "Normal" },
                new PrimaryStyle(),
                new StyleParagraphProperties(new SpacingBetweenLines { After = "60" }),
                new StyleRunProperties(new Bold(), new FontSize { Val = "40" }, new FontSizeComplexScript { Val = "40" }))
            {
                Type = StyleValues.Paragraph,
                StyleId = TitleStyle,
            },
            new Style(
                new StyleName { Val = "heading 1" },
                new BasedOn { Val = "Normal" },
                new NextParagraphStyle { Val = "Normal" },
                new PrimaryStyle(),
                new StyleParagraphProperties(
                    new KeepNext(),
                    new SpacingBetweenLines { Before = "360", After = "120" },
                    new OutlineLevel { Val = 0 }),
                new StyleRunProperties(new Bold(), new FontSize { Val = "32" }, new FontSizeComplexScript { Val = "32" }))
            {
                Type = StyleValues.Paragraph,
                StyleId = Heading1Style,
            },
            new Style(
                new StyleName { Val = "Metadata" },
                new BasedOn { Val = "Normal" },
                new PrimaryStyle(),
                new StyleParagraphProperties(new SpacingBetweenLines { After = "0" }),
                new StyleRunProperties(new Color { Val = MutedColour }, new FontSize { Val = "20" }, new FontSizeComplexScript { Val = "20" }))
            {
                Type = StyleValues.Paragraph,
                StyleId = MetadataStyle,
                CustomStyle = true,
            });
    }

    // Compatibility mode 15, as the empty note (DocxWriter, research Pitfall 8 of Phase 5): without it Word opens the export in
    // Compatibility Mode.
    private static void AddSettings(MainDocumentPart main)
    {
        var part = main.AddNewPart<DocumentSettingsPart>();
        part.Settings = new Settings(new Compatibility(new CompatibilitySetting
        {
            Name = CompatSettingNameValues.CompatibilityMode,
            Uri = "http://schemas.microsoft.com/office/word",
            Val = "15",
        }));
    }
}
