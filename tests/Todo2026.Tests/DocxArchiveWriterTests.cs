using System.IO;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Validation;
using DocumentFormat.OpenXml.Wordprocessing;
using Todo2026.App.Services;
using Todo2026.App.Services.Export;
using Todo2026.Core.Domain;

namespace Todo2026.Tests;

// The DOCX export (D-16, D-19): every document is reopened with the SDK and checked by OpenXmlValidator (Office 2019), so Word
// never meets "unreadable content" (research Pitfall 5). Texts are compared through DateText, the formatter the writer uses.
[TestClass]
public sealed class DocxArchiveWriterTests
{
    private const string DataPath = @"C:\Todo2026-Data";

    private static readonly DateOnly From = new(2026, 1, 1);
    private static readonly DateOnly To = new(2026, 11, 30);

    private static readonly string[] SecondThenFirst = ["Second", "First"];
    private static readonly string[] SanitizedHeadings = ["Pay rent", "Done \U0001F600"];

    [TestMethod, TestCategory("Unit")]
    public void Write_OfOneItem_WritesTheTitleTheRangeAndAHeading1PerItem_AndValidates()
    {
        var item = Archived("Pay rent");

        using var docx = Export(item);

        var paragraphs = Paragraphs(docx.Document);
        Assert.IsTrue(paragraphs.Count >= 3, $"expected the title, the range and the ITEM heading; found {paragraphs.Count} paragraph(s)");
        Assert.AreEqual("Todo2026 archive", paragraphs[0].InnerText);
        Assert.AreEqual("Title", StyleOf(paragraphs[0]));
        Assert.AreEqual(DateText.Format(From) + " - " + DateText.Format(To), paragraphs[1].InnerText);
        var heading = paragraphs.Single(p => StyleOf(p) == "Heading1");
        Assert.AreEqual("Pay rent", heading.InnerText);
        AssertValid(docx.Document);
    }

    [TestMethod, TestCategory("Unit")]
    public void Write_OfSeveralItems_WritesOneHeading1PerItemInTheGivenOrder_WithoutPageBreaks()
    {
        using var docx = Export(Archived("Second"), Archived("First"));

        var headings = Paragraphs(docx.Document).Where(p => StyleOf(p) == "Heading1").Select(p => p.InnerText).ToArray();
        CollectionAssert.AreEqual(SecondThenFirst, headings);
        Assert.IsFalse(
            docx.Document.MainDocumentPart!.Document!.Descendants<Break>().Any(b => b.Type?.Value == BreakValues.Page),
            "no page breaks (D-19)");
        AssertValid(docx.Document);
    }

    [TestMethod, TestCategory("Unit")]
    public void Write_OfAnItemWithEveryField_WritesTheMetadataLinesInOrder_ThenLinks_ThenDescription()
    {
        var item = Archived("Pay rent", i =>
        {
            i.Description = "Landlord wants it early.";
            i.Tags = ["a", "b"];
            i.Priority = Priority.High;
            i.Deadline = new DateOnly(2026, 12, 1);
            i.Reminder = new Reminder { Date = new DateOnly(2026, 11, 20), IntervalDays = 3 };
            i.Links =
            [
                new Link { Caption = "Example", Target = "https://example.com" },
                new Link { Caption = "Note", Target = @"Files\2026\11\note-x.docx" },
            ];
        });

        using var docx = Export(item);

        var section = SectionOf(docx.Document, "Pay rent");
        string[] expected =
        [
            "Tags: a, b",
            "Priority: High",
            "Deadline: " + DateText.Format(new DateOnly(2026, 12, 1)),
            "Reminder: " + DateText.Format(new DateOnly(2026, 11, 20)) + ", every 3 days",
            "Created: " + DateText.Format(item.CreatedDate),
            "Archived: " + DateText.Format(item.ArchivedDate!.Value),
            "Links",
            "Example - https://example.com",
            @"Note - C:\Todo2026-Data\Files\2026\11\note-x.docx",
            "Landlord wants it early.",
        ];
        CollectionAssert.AreEqual(expected, section.Select(p => p.InnerText).ToArray());
        Assert.IsTrue(section.Take(9).All(p => StyleOf(p) == "Metadata"), "metadata and Links lines are in the muted style");

        var web = section[7].Descendants<Hyperlink>().Single();
        Assert.AreEqual("https://example.com", web.InnerText);
        Assert.AreEqual(new Uri("https://example.com"), ExternalTarget(docx.Document, web));
        Assert.IsFalse(section[8].Descendants<Hyperlink>().Any(), "a managed file is plain text, never a file: hyperlink");
        AssertValid(docx.Document);
    }

    [TestMethod, TestCategory("Unit")]
    public void Write_OfABareItem_WritesOnlyPriorityCreatedAndArchived()
    {
        var item = Archived("Bare");

        using var docx = Export(item);

        string[] expected =
        [
            "Priority: Medium",
            "Created: " + DateText.Format(item.CreatedDate),
            "Archived: " + DateText.Format(item.ArchivedDate!.Value),
        ];
        CollectionAssert.AreEqual(expected, SectionOf(docx.Document, "Bare").Select(p => p.InnerText).ToArray());
        AssertValid(docx.Document);
    }

    [TestMethod, TestCategory("Unit")]
    public void Write_OfADailyOrOneTimeReminder_UsesTheReminderWording()
    {
        var daily = Archived("Daily", i => i.Reminder = new Reminder { Date = new DateOnly(2026, 11, 20), IntervalDays = 1 });
        var once = Archived("Once", i => i.Reminder = new Reminder { Date = new DateOnly(2026, 11, 21) });

        using var docx = Export(daily, once);

        CollectionAssert.Contains(
            Texts(SectionOf(docx.Document, "Daily")), "Reminder: " + DateText.Format(new DateOnly(2026, 11, 20)) + ", every day");
        CollectionAssert.Contains(Texts(SectionOf(docx.Document, "Once")), "Reminder: " + DateText.Format(new DateOnly(2026, 11, 21)));
        AssertValid(docx.Document);
    }

    [TestMethod, TestCategory("Unit")]
    public void Write_OfAFormattedContentsRun_WritesOneRunWithTheRunPropertiesInSchemaOrder()
    {
        var item = Archived("Styled", i => i.Contents = Doc(
            "<Paragraph><Underline><Run FontWeight=\"Bold\" FontStyle=\"Italic\" Foreground=\"#FFC00000\" Background=\"#FFFFF4D6\">"
            + "styled</Run></Underline></Paragraph>"));

        using var docx = Export(item);

        var paragraph = SectionOf(docx.Document, "Styled").Single(p => p.InnerText == "styled");
        var run = paragraph.Elements<Run>().Single();
        var properties = run.RunProperties!.ChildElements.ToArray();
        CollectionAssert.AreEqual(
            new[] { typeof(Bold), typeof(Italic), typeof(Color), typeof(Underline), typeof(Shading) },
            properties.Select(p => p.GetType()).ToArray());
        Assert.AreEqual("C00000", ((Color)properties[2]).Val?.Value);
        Assert.AreEqual(UnderlineValues.Single, ((Underline)properties[3]).Val?.Value);
        Assert.AreEqual("FFF4D6", ((Shading)properties[4]).Fill?.Value);
        AssertValid(docx.Document);
    }

    [TestMethod, TestCategory("Unit")]
    public void Write_OfLists_WritesIndentedParagraphsWithTheNumberOrBulletPrefix()
    {
        var item = Archived("Lists", i => i.Contents = Doc(
            "<List MarkerStyle=\"Decimal\"><ListItem><Paragraph><Run>One</Run></Paragraph></ListItem>"
            + "<ListItem><Paragraph><Run>Two</Run></Paragraph></ListItem></List>"
            + "<List MarkerStyle=\"Disc\"><ListItem><Paragraph><Run>Dot</Run></Paragraph></ListItem></List>"));

        using var docx = Export(item);

        var section = SectionOf(docx.Document, "Lists");
        var items = section.Where(p => p.InnerText is "1. One" or "2. Two" or "• Dot").ToArray();
        Assert.HasCount(3, items);
        Assert.IsTrue(
            items.All(p => int.Parse(p.ParagraphProperties!.Indentation!.Left!.Value!, System.Globalization.CultureInfo.InvariantCulture) > 0),
            "list items are indented");
        Assert.IsNull(docx.Document.MainDocumentPart!.NumberingDefinitionsPart, "no numbering part (D-19)");
        AssertValid(docx.Document);
    }

    [TestMethod, TestCategory("Unit")]
    public void Write_OfALineBreak_WritesABreakInTheSameParagraph()
    {
        var item = Archived("Break", i => i.Contents = Doc("<Paragraph><Run>a</Run><LineBreak /><Run>b</Run></Paragraph>"));

        using var docx = Export(item);

        var paragraph = SectionOf(docx.Document, "Break").Single(p => p.InnerText == "ab");
        Assert.AreEqual(1, paragraph.Descendants<Break>().Count());
        AssertValid(docx.Document);
    }

    [TestMethod, TestCategory("Unit")]
    [DataRow(@"C:\docs\a.txt")]
    [DataRow("file:///C:/x")]
    [DataRow("http://bad host")]
    [DataRow(@"\\server\share\a.txt")]
    public void Write_OfAnEmbeddedLinkThatIsNotAWebOrMailAddress_WritesTheCaptionAndTheTargetAsPlainText(string target)
    {
        var item = Archived("Local", i => i.Contents = Doc(
            $"<Paragraph><Run>See </Run><Hyperlink NavigateUri=\"{System.Security.SecurityElement.Escape(target)}\"><Run>doc</Run></Hyperlink></Paragraph>"));

        using var docx = Export(item);

        var paragraph = SectionOf(docx.Document, "Local").Single(p => p.InnerText.StartsWith("See ", StringComparison.Ordinal));
        Assert.AreEqual($"See doc ({target})", paragraph.InnerText);
        Assert.IsFalse(paragraph.Descendants<Hyperlink>().Any());
        Assert.AreEqual(0, docx.Document.MainDocumentPart!.HyperlinkRelationships.Count());
        AssertValid(docx.Document);
    }

    [TestMethod, TestCategory("Unit")]
    public void Write_OfAnEmbeddedManagedLink_WritesTheFullPathUnderTheDataPathAsPlainText()
    {
        var item = Archived("Managed", i => i.Contents = Doc(
            "<Paragraph><Hyperlink NavigateUri=\"Files\\2026\\11\\email-1.eml\"><Run>mail</Run></Hyperlink></Paragraph>"));

        using var docx = Export(item);

        CollectionAssert.Contains(Texts(SectionOf(docx.Document, "Managed")), @"mail (C:\Todo2026-Data\Files\2026\11\email-1.eml)");
        Assert.AreEqual(0, docx.Document.MainDocumentPart!.HyperlinkRelationships.Count());
        AssertValid(docx.Document);
    }

    [TestMethod, TestCategory("Unit")]
    [DataRow("mailto:me@example.com")]
    [DataRow("https://example.com/a?b=1&c=2")]
    public void Write_OfAnEmbeddedWebOrMailLink_WritesAHyperlinkWithAnExternalRelationship(string target)
    {
        var item = Archived("Web", i => i.Contents = Doc(
            $"<Paragraph><Hyperlink NavigateUri=\"{System.Security.SecurityElement.Escape(target)}\"><Run>caption</Run></Hyperlink></Paragraph>"));

        using var docx = Export(item);

        var paragraph = SectionOf(docx.Document, "Web").Single(p => p.InnerText == "caption");
        var hyperlink = paragraph.Elements<Hyperlink>().Single();
        Assert.AreEqual(new Uri(target), ExternalTarget(docx.Document, hyperlink));
        AssertValid(docx.Document);
    }

    [TestMethod, TestCategory("Unit")]
    public void Write_OfALinkWithAFileUri_WritesPlainText_NeverAFileHyperlink()
    {
        var item = Archived("Files", i => i.Links = [new Link { Caption = "Spec", Target = "file:///C:/docs/spec.pdf" }]);

        using var docx = Export(item);

        CollectionAssert.Contains(Texts(SectionOf(docx.Document, "Files")), "Spec - file:///C:/docs/spec.pdf");
        Assert.AreEqual(0, docx.Document.MainDocumentPart!.HyperlinkRelationships.Count());
        AssertValid(docx.Document);
    }

    [TestMethod, TestCategory("Unit")]
    public void Write_OfTextWithInvalidXmlCharacters_DropsThem_AndKeepsEmoji()
    {
        var control = Archived("Pay\u0007 rent", i =>
        {
            i.Description = "line\u0001one";
            i.Links = [new Link { Caption = "bad\u0008caption", Target = "https://example.com" }];
            i.Contents = Doc("<Paragraph><Run>ok</Run></Paragraph>");
        });
        var emoji = Archived("Done \U0001F600");

        using var docx = Export(control, emoji);

        var headings = Paragraphs(docx.Document).Where(p => StyleOf(p) == "Heading1").Select(p => p.InnerText).ToArray();
        CollectionAssert.AreEqual(SanitizedHeadings, headings);
        var texts = Texts(SectionOf(docx.Document, "Pay rent"));
        CollectionAssert.Contains(texts, "lineone");
        CollectionAssert.Contains(texts, "badcaption - https://example.com");
        AssertValid(docx.Document);
    }

    [TestMethod, TestCategory("Unit")]
    public void Write_OfMarkupInContents_WritesItAsLiteralText()
    {
        var item = Archived("Markup", i => i.Contents = Doc("<Paragraph><Run>&lt;b&gt;&amp;</Run></Paragraph>"));

        using var docx = Export(item);

        CollectionAssert.Contains(Texts(SectionOf(docx.Document, "Markup")), "<b>&");
        Assert.IsFalse(docx.Document.MainDocumentPart!.Document!.Descendants<Bold>().Any(b => b.Parent is RunProperties));
        AssertValid(docx.Document);
    }

    [TestMethod, TestCategory("Unit")]
    public void Write_OfRefusedContents_WritesItsTextOnly()
    {
        var item = Archived("Refused", i => i.Contents = Doc("<Paragraph><Run Click=\"Boom\" Foreground=\"#FFC00000\">kept text</Run></Paragraph>"));

        using var docx = Export(item);

        var paragraph = SectionOf(docx.Document, "Refused").Single(p => p.InnerText == "kept text");
        Assert.IsFalse(paragraph.Descendants<Color>().Any(), "a refused document is exported as text only");
        AssertValid(docx.Document);
    }

    // ----- helpers -----

    private const string XamlNamespace = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";

    private static string Doc(string body) => $"<FlowDocument xmlns=\"{XamlNamespace}\">{body}</FlowDocument>";

    // The paragraphs of one ITEM's section: after its Heading1, up to the next Heading1 or the end of the body.
    private static List<Paragraph> SectionOf(WordprocessingDocument document, string title) =>
        [.. Paragraphs(document)
            .SkipWhile(p => !(StyleOf(p) == "Heading1" && p.InnerText == title))
            .Skip(1)
            .TakeWhile(p => StyleOf(p) != "Heading1")];

    private static List<string> Texts(IEnumerable<Paragraph> paragraphs) => [.. paragraphs.Select(p => p.InnerText)];

    private static Uri ExternalTarget(WordprocessingDocument document, Hyperlink hyperlink)
    {
        var relationship = document.MainDocumentPart!.HyperlinkRelationships.Single(r => r.Id == hyperlink.Id?.Value);
        Assert.IsTrue(relationship.IsExternal);
        return relationship.Uri;
    }

    private static Item Archived(string title, Action<Item>? configure = null)
    {
        var item = Item.Create(title, "", new DateOnly(2026, 10, 1));
        item.Status = ItemStatus.Archived;
        item.ArchivedDate = new DateOnly(2026, 11, 15);
        configure?.Invoke(item);
        return item;
    }

    private static ExportedDocx Export(params Item[] items)
    {
        var stream = new MemoryStream();
        DocxArchiveWriter.Write(stream, From, To, items, DataPath);
        stream.Position = 0;
        return new ExportedDocx(stream, WordprocessingDocument.Open(stream, isEditable: false));
    }

    private static List<Paragraph> Paragraphs(WordprocessingDocument document) =>
        [.. document.MainDocumentPart!.Document!.Body!.Elements<Paragraph>()];

    private static string? StyleOf(Paragraph paragraph) => paragraph.ParagraphProperties?.ParagraphStyleId?.Val?.Value;

    private static void AssertValid(WordprocessingDocument document)
    {
        var errors = new OpenXmlValidator(DocumentFormat.OpenXml.FileFormatVersions.Office2019).Validate(document).ToList();
        Assert.AreEqual(0, errors.Count, string.Join("; ", errors.Select(e => $"{e.Id}: {e.Description} @ {e.Path?.XPath}")));
    }

    private sealed class ExportedDocx(MemoryStream stream, WordprocessingDocument document) : IDisposable
    {
        public WordprocessingDocument Document { get; } = document;

        public void Dispose()
        {
            Document.Dispose();
            stream.Dispose();
        }
    }
}
