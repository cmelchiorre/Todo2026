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

    // ----- helpers -----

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
