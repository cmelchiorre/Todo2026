using System.Globalization;
using System.IO;
using System.Text;
using System.Xml;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using Todo2026.Core.Backlog;
using Todo2026.Core.Contents;
using Todo2026.Core.Domain;
using Todo2026.Core.Links;

namespace Todo2026.App.Services.Export;

// The DOCX export of the ARCHIVE (system-use-cases *Export ARCHIVE*, D-19): a document to read. A title paragraph "Todo2026
// archive" and the date range, then one section per ITEM in the given order (the caller passes them ArchivedDate descending): the
// Title as Heading 1; one muted line per set field ("Tags: a, b", "Priority: High", "Deadline: <date>", "Reminder: <date>, every
// N days", "Created: <date>", "Archived: <date>"); "Links" and one line per LINK (caption, then target); the Description; the
// Contents. Unset fields are omitted, dates use the USER's short date format (DateText), and there are no page breaks.
//
// Why the Open XML SDK (D-16): the export needs styles, headings, runs with colour and shading and external hyperlink
// relationships, which the hand-written DocxWriter of the empty note (System.IO.Packaging, five fixed parts) does not do. The SDK
// writes them through a typed object model, and its OpenXmlValidator lets every test prove the package is schema-valid: Word
// refuses a malformed package with "unreadable content", and the schema enforces details such as the child order of run
// properties (research Pitfall 5) that hand-written XML gets wrong silently. The SDK is referenced by the App project only:
// Core may reference only LiteDB and YamlDotNet (research Pitfall 4).
//
// The Contents come from ContentsWalker, the same walk as the JSON export (arch 1.4): bold, italic, underline, text colour and
// background colour (run shading) are kept; a list item is an indented paragraph with its "•" or "n." prefix (no numbering
// part); a line break is a Break in the same paragraph. All text goes through Sanitize, so a control character in a Title or a
// caption cannot crash the save (research Pitfall 14), and it is written as text, never as markup.
//
// Links (D-19, research Pitfall 16): only http, https and mailto targets that parse as absolute URIs become clickable hyperlinks
// (an external relationship). Every other target is plain text after its caption: a document meant to be shared never carries
// a file: hyperlink to the USER's disk. A managed target (Files\...) is written as its full path under the Data Path.
public static class DocxArchiveWriter
{
    public const string DocumentTitle = "Todo2026 archive";

    private const string TitleStyle = "Title";
    private const string Heading1Style = "Heading1";
    private const string MetadataStyle = "Metadata";

    // The application's text-secondary colour for the metadata lines and its accent colour for hyperlinks (Tokens.xaml).
    private const string MutedColour = "6B7694";
    private const string AccentColour = "3F4FA0";

    // The left indent of a list item per nesting level, in twentieths of a point (a quarter inch).
    private const int ListIndentPerLevel = 360;

    private static readonly HashSet<string> HyperlinkSchemes = new(StringComparer.OrdinalIgnoreCase)
    {
        Uri.UriSchemeHttp,
        Uri.UriSchemeHttps,
        Uri.UriSchemeMailto,
    };

    // Writes the document into the stream (writable and seekable; a MemoryStream or the FileStream of the temporary file).
    // dataPath is the fully qualified Data Path that managed LINK targets resolve against.
    public static void Write(Stream stream, DateOnly from, DateOnly to, IReadOnlyList<Item> items, string dataPath)
    {
        ArgumentNullException.ThrowIfNull(stream);
        ArgumentNullException.ThrowIfNull(items);
        ArgumentException.ThrowIfNullOrEmpty(dataPath);

        using var document = WordprocessingDocument.Create(stream, WordprocessingDocumentType.Document);
        var main = document.AddMainDocumentPart();
        AddStyles(main);
        AddSettings(main);

        var writer = new SectionWriter(main, dataPath);
        writer.Styled(TitleStyle, DocumentTitle);
        writer.Styled(MetadataStyle, DateText.Format(from) + " - " + DateText.Format(to));

        foreach (var item in items)
        {
            ArgumentNullException.ThrowIfNull(item, nameof(items));
            writer.Item(item);
        }

        // A4 with 1 inch margins, the page of the empty note (DocxWriter).
        writer.Body.Append(new SectionProperties(
            new PageSize { Width = 11906U, Height = 16838U },
            new PageMargin { Top = 1440, Right = 1440U, Bottom = 1440, Left = 1440U, Header = 708U, Footer = 708U, Gutter = 0U }));
        main.Document = new Document(writer.Body);
    }

    // The text without the characters XML 1.0 cannot hold (control characters other than tab, CR and LF; lone surrogates;
    // U+FFFE and U+FFFF). A valid surrogate pair (an emoji) is kept. Research Pitfall 14: one such character in a Title made the
    // SDK throw "hexadecimal value 0x07, is an invalid character" when the package was saved.
    public static string Sanitize(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        StringBuilder? clean = null;
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (XmlConvert.IsXmlChar(c))
            {
                clean?.Append(c);
                continue;
            }

            if (char.IsHighSurrogate(c) && i + 1 < text.Length && XmlConvert.IsXmlSurrogatePair(text[i + 1], c))
            {
                clean?.Append(c).Append(text[i + 1]);
                i++;
                continue;
            }

            clean ??= new StringBuilder(text, 0, i, text.Length);
        }

        return clean?.ToString() ?? text;
    }

    // The http, https or mailto URI of a target, or false: such a target becomes a clickable hyperlink, anything else is text.
    private static bool TryWebUri(string target, out Uri? uri) =>
        Uri.TryCreate(target, UriKind.Absolute, out uri) && HyperlinkSchemes.Contains(uri.Scheme);

    // Builds the body paragraph by paragraph; owns the hyperlink relationships of the main part.
    private sealed class SectionWriter(MainDocumentPart main, string dataPath)
    {
        public Body Body { get; } = new();

        public void Styled(string styleId, string text) =>
            Body.Append(new Paragraph(Style(styleId), TextRun(text)));

        public void Item(Item item)
        {
            Styled(Heading1Style, item.Title);
            Metadata(item);
            Links(item.Links);
            PlainText(item.Description);
            Contents(item.Contents);
        }

        // One muted line per set field, in the D-19 order. Priority always has a value, so its line is always written.
        private void Metadata(Item item)
        {
            if (item.Tags.Count > 0)
            {
                Styled(MetadataStyle, "Tags: " + string.Join(", ", item.Tags));
            }

            Styled(MetadataStyle, "Priority: " + item.Priority.ToString());
            if (item.Deadline is { } deadline)
            {
                Styled(MetadataStyle, "Deadline: " + DateText.Format(deadline));
            }

            if (item.Reminder is { } reminder)
            {
                // The Reminder control's wording (ui-ux-specs 1.11): ", every day" or ", every N days" when recurring.
                Styled(MetadataStyle, "Reminder: " + DateText.FormatReminder(new ReminderDraft(reminder.Date, reminder.IntervalDays)));
            }

            Styled(MetadataStyle, "Created: " + DateText.Format(item.CreatedDate));
            if (item.ArchivedDate is { } archived)
            {
                Styled(MetadataStyle, "Archived: " + DateText.Format(archived));
            }
        }

        // "Links", then one line per LINK: the caption, " - ", the target (a hyperlink when it is a web or mail address).
        private void Links(List<Link> links)
        {
            if (links.Count == 0)
            {
                return;
            }

            Styled(MetadataStyle, "Links");
            foreach (var link in links)
            {
                var paragraph = new Paragraph(Style(MetadataStyle));
                if (link.Caption.Length > 0)
                {
                    paragraph.Append(TextRun(link.Caption + " - "));
                }

                if (TryWebUri(link.Target, out var uri))
                {
                    paragraph.Append(Hyperlink(uri!, [TextRun(link.Target, LinkProperties())]));
                }
                else
                {
                    paragraph.Append(TextRun(DisplayTarget(link.Target)));
                }

                Body.Append(paragraph);
            }
        }

        // One paragraph per line of a plain text field (Description): the USER's line breaks become paragraphs.
        private void PlainText(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return;
            }

            foreach (var line in text.ReplaceLineEndings("\n").Split('\n'))
            {
                Body.Append(line.Length == 0 ? new Paragraph() : new Paragraph(TextRun(line)));
            }
        }

        // One paragraph per block of the walk; a list item is indented per level and starts with its marker.
        private void Contents(string contents)
        {
            foreach (var block in ContentsWalker.Walk(contents).Blocks)
            {
                var paragraph = new Paragraph();
                if (block.Kind == ContentsBlockKind.ListItem)
                {
                    var indent = (ListIndentPerLevel * Math.Max(1, block.ListLevel)).ToString(CultureInfo.InvariantCulture);
                    paragraph.Append(new ParagraphProperties(new Indentation { Left = indent }));
                    if (block.Marker is { } marker)
                    {
                        paragraph.Append(TextRun(marker + " "));
                    }
                }

                AppendRuns(paragraph, block.Runs);
                Body.Append(paragraph);
            }
        }

        // Consecutive runs with the same link target form one link: a hyperlink around them for a web or mail address, else the
        // runs followed by " (<target>)" as plain text.
        private void AppendRuns(Paragraph paragraph, IReadOnlyList<ContentsRun> runs)
        {
            var i = 0;
            while (i < runs.Count)
            {
                var target = runs[i].LinkTarget;
                if (target is null)
                {
                    AppendRun(paragraph, runs[i], link: false);
                    i++;
                    continue;
                }

                var end = i;
                while (end < runs.Count && runs[end].LinkTarget == target)
                {
                    end++;
                }

                var group = runs.Skip(i).Take(end - i).ToList();
                if (TryWebUri(target, out var uri))
                {
                    var linkRuns = group.Select(run => BuildRun(run, link: true)).OfType<OpenXmlElement>().ToArray();
                    paragraph.Append(Hyperlink(uri!, linkRuns));
                }
                else
                {
                    foreach (var run in group)
                    {
                        AppendRun(paragraph, run, link: false);
                    }

                    paragraph.Append(TextRun(" (" + DisplayTarget(target) + ")"));
                }

                i = end;
            }
        }

        private static void AppendRun(Paragraph paragraph, ContentsRun run, bool link)
        {
            if (BuildRun(run, link) is { } built)
            {
                paragraph.Append(built);
            }
        }

        // A Contents run with its formatting. RunProperties children are appended in the schema order of w:rPr (RunStyle, Bold,
        // Italic, Color, Underline, Shading; research Pitfall 5): any other order fails validation and Word's reading. A run inside
        // a hyperlink is underlined and takes the accent colour unless it has its own. Null for text that sanitizes to nothing.
        private static Run? BuildRun(ContentsRun run, bool link)
        {
            if (run.IsLineBreak)
            {
                return new Run(new Break());
            }

            var text = Sanitize(run.Text);
            if (text.Length == 0)
            {
                return null;
            }

            var properties = new RunProperties();
            if (run.Bold)
            {
                properties.Append(new Bold());
            }

            if (run.Italic)
            {
                properties.Append(new Italic());
            }

            if ((HexOf(run.Foreground) ?? (link ? AccentColour : null)) is { } colour)
            {
                properties.Append(new Color { Val = colour });
            }

            if (run.Underline || link)
            {
                properties.Append(new Underline { Val = UnderlineValues.Single });
            }

            if (HexOf(run.Background) is { } fill)
            {
                properties.Append(new Shading { Val = ShadingPatternValues.Clear, Color = "auto", Fill = fill });
            }

            var result = new Run();
            if (properties.HasChildren)
            {
                result.Append(properties);
            }

            result.Append(TextOf(text));
            return result;
        }

        private Hyperlink Hyperlink(Uri uri, OpenXmlElement[] runs)
        {
            var relationship = main.AddHyperlinkRelationship(uri, isExternal: true);
            return new Hyperlink(runs) { Id = relationship.Id, History = true };
        }

        // A target written as text: a managed target as its full path under the Data Path, anything else as stored.
        private string DisplayTarget(string target) =>
            ManagedPath.TryResolve(dataPath, target.Trim(), out var full) ? full : target;

        private static RunProperties LinkProperties() =>
            new(new Color { Val = AccentColour }, new Underline { Val = UnderlineValues.Single });

        // "#RRGGBB" (the walker's form) as the "RRGGBB" of w:color and w:shd.
        private static string? HexOf(string? colour) => colour is { Length: 7 } ? colour[1..] : null;
    }

    private static ParagraphProperties Style(string styleId) => new(new ParagraphStyleId { Val = styleId });

    private static Run TextRun(string text, RunProperties? properties = null)
    {
        var run = new Run();
        if (properties is not null)
        {
            run.Append(properties);
        }

        run.Append(TextOf(text));
        return run;
    }

    // Every Text of the document is built here: sanitized, spaces preserved, written by the SDK as escaped character data.
    private static Text TextOf(string text) => new(Sanitize(text)) { Space = SpaceProcessingModeValues.Preserve };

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
