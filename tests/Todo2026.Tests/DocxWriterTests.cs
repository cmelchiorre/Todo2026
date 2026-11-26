using System.IO;
using System.IO.Compression;
using System.IO.Packaging;
using System.Xml.Linq;
using Todo2026.App.Services.Links;
using Todo2026.Core.Links;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

// The empty Word document of "New document" (D-12, D-19, research Pattern 7): [Content_Types].xml, _rels/.rels, word/document.xml
// with an empty body and a section, word/settings.xml with compatibilityMode 15 (no Word Compatibility Mode) and
// word/_rels/document.xml.rels, written with System.IO.Packaging and readable by it again.
[TestClass]
public sealed class DocxWriterTests
{
    private const string MainContentType = "application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml";
    private const string SettingsContentType = "application/vnd.openxmlformats-officedocument.wordprocessingml.settings+xml";
    private const string OfficeDocumentRelationship = "http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument";
    private const string SettingsRelationship = "http://schemas.openxmlformats.org/officeDocument/2006/relationships/settings";
    private static readonly XNamespace W = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";

    private static readonly string[] FiveParts =
        ["[Content_Types].xml", "_rels/.rels", "word/document.xml", "word/settings.xml", "word/_rels/document.xml.rels"];

    private static MemoryStream WriteEmpty()
    {
        var stream = new MemoryStream();
        DocxWriter.WriteEmpty(stream);
        stream.Position = 0;
        return stream;
    }

    private static XDocument ReadPart(Package package, string uri)
    {
        using var part = package.GetPart(new Uri(uri, UriKind.Relative)).GetStream(FileMode.Open, FileAccess.Read);
        return XDocument.Load(part);
    }

    // The zip holds exactly the five parts of the minimal package.
    [TestMethod, TestCategory("Unit")]
    public void TheFile_HoldsTheFiveParts()
    {
        using var stream = WriteEmpty();
        using var zip = new ZipArchive(stream, ZipArchiveMode.Read);

        CollectionAssert.AreEquivalent(FiveParts, zip.Entries.Select(entry => entry.FullName).ToArray());
    }

    // Package.Open reads it back: the document and the settings parts, each with its content type.
    [TestMethod, TestCategory("Unit")]
    public void PackageOpen_ListsTheDocumentAndTheSettings_WithTheirContentTypes()
    {
        using var stream = WriteEmpty();
        using var package = Package.Open(stream, FileMode.Open, FileAccess.Read);

        var parts = package.GetParts()
            .Where(part => !part.Uri.OriginalString.EndsWith(".rels", StringComparison.Ordinal))
            .ToDictionary(part => part.Uri.OriginalString, part => part.ContentType);
        Assert.AreEqual(2, parts.Count, string.Join(", ", parts.Keys));
        Assert.AreEqual(MainContentType, parts["/word/document.xml"]);
        Assert.AreEqual(SettingsContentType, parts["/word/settings.xml"]);
    }

    // The package relationship officeDocument names the main part; the main part's settings relationship names the settings part.
    [TestMethod, TestCategory("Unit")]
    public void TheRelationships_LeadToTheDocument_AndFromItToTheSettings()
    {
        using var stream = WriteEmpty();
        using var package = Package.Open(stream, FileMode.Open, FileAccess.Read);

        var main = package.GetRelationshipsByType(OfficeDocumentRelationship).Single();
        var documentUri = PackUriHelper.ResolvePartUri(new Uri("/", UriKind.Relative), main.TargetUri);
        Assert.AreEqual("/word/document.xml", documentUri.OriginalString);
        Assert.AreEqual(TargetMode.Internal, main.TargetMode);

        var document = package.GetPart(documentUri);
        var settings = document.GetRelationshipsByType(SettingsRelationship).Single();
        Assert.AreEqual("/word/settings.xml", PackUriHelper.ResolvePartUri(document.Uri, settings.TargetUri).OriginalString);
    }

    // word/document.xml: a w:body with one empty paragraph and a section (A4 page, 1 inch margins), nothing else.
    [TestMethod, TestCategory("Unit")]
    public void TheDocument_HasAnEmptyBody_WithOneParagraphAndASection()
    {
        using var stream = WriteEmpty();
        using var package = Package.Open(stream, FileMode.Open, FileAccess.Read);

        var document = ReadPart(package, "/word/document.xml");
        Assert.AreEqual(W + "document", document.Root!.Name);
        var body = document.Root.Element(W + "body") ?? throw new AssertFailedException("no w:body");
        CollectionAssert.AreEqual(
            new[] { W + "p", W + "sectPr" },
            body.Elements().Select(element => element.Name).ToArray());
        Assert.IsFalse(body.Element(W + "p")!.HasElements, "the paragraph is empty");
        var size = body.Element(W + "sectPr")!.Element(W + "pgSz")!;
        Assert.AreEqual("11906", size.Attribute(W + "w")?.Value);
        Assert.AreEqual("16838", size.Attribute(W + "h")?.Value);
        Assert.AreEqual("1440", body.Element(W + "sectPr")!.Element(W + "pgMar")!.Attribute(W + "top")?.Value);
    }

    // word/settings.xml: compatibilityMode 15, so Word opens the note as a current document, not in Compatibility Mode.
    [TestMethod, TestCategory("Unit")]
    public void TheSettings_SetCompatibilityMode15()
    {
        using var stream = WriteEmpty();
        using var package = Package.Open(stream, FileMode.Open, FileAccess.Read);

        var settings = ReadPart(package, "/word/settings.xml");
        Assert.AreEqual(W + "settings", settings.Root!.Name);
        var compat = settings.Root.Element(W + "compat")!.Elements(W + "compatSetting")
            .Single(setting => setting.Attribute(W + "name")?.Value == "compatibilityMode");
        Assert.AreEqual("15", compat.Attribute(W + "val")?.Value);
        Assert.AreEqual("http://schemas.microsoft.com/office/word", compat.Attribute(W + "uri")?.Value);
    }

    // Through the store, as "New document" writes it: the file on disk is closed and Package.Open reads it.
    [TestMethod, TestCategory("Unit")]
    public void AFileCreatedThroughTheStore_IsAClosedReadablePackage()
    {
        using var folder = new TempFolder();
        var store = new ManagedFileStore(folder.Path);

        var relative = store.CreateUnique(ManagedFileKind.Note, "Meeting notes", new DateTime(2026, 11, 26, 14, 15, 0), DocxWriter.WriteEmpty);

        using var file = new FileStream(store.Resolve(relative)!, FileMode.Open, FileAccess.Read, FileShare.None);
        using var package = Package.Open(file, FileMode.Open, FileAccess.Read);
        Assert.IsTrue(package.PartExists(new Uri("/word/document.xml", UriKind.Relative)));
        Assert.IsTrue(package.PartExists(new Uri("/word/settings.xml", UriKind.Relative)));
    }
}
