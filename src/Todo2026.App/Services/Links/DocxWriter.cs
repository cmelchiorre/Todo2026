using System.IO;
using System.IO.Packaging;
using System.Text;

namespace Todo2026.App.Services.Links;

// The empty Word document of "New document" (Create FILE and add LINK; ITEM-14, D-12, D-19): the smallest package Word, LibreOffice
// and the Open XML validator accept (research Pattern 7). Parts: [Content_Types].xml and _rels/.rels (written by the package),
// word/document.xml with an empty body (one empty paragraph and a section: A4, 1 inch margins), word/settings.xml and
// word/_rels/document.xml.rels.
//
// Why the settings part (research Pitfall 8): without it Word opens the file in Compatibility Mode (Word 2007, mode 12) and shows
// "[Compatibility Mode]" in its title bar; the compatibility mode 15 makes it a current document.
//
// Why no package (D-12): System.IO.Packaging comes with WindowsBase, which the WPF reference of this project already brings. No
// NuGet package (neither System.IO.Packaging nor DocumentFormat.OpenXml) is needed for five fixed parts, and the DOCX export of a
// later phase makes its own library decision.
public static class DocxWriter
{
    private const string WordNamespace = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";

    private const string MainContentType = "application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml";
    private const string SettingsContentType = "application/vnd.openxmlformats-officedocument.wordprocessingml.settings+xml";
    private const string OfficeDocumentRelationship = "http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument";
    private const string SettingsRelationship = "http://schemas.openxmlformats.org/officeDocument/2006/relationships/settings";

    private const string DocumentXml =
        "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>"
        + "<w:document xmlns:w=\"" + WordNamespace + "\"><w:body><w:p/>"
        + "<w:sectPr><w:pgSz w:w=\"11906\" w:h=\"16838\"/>"
        + "<w:pgMar w:top=\"1440\" w:right=\"1440\" w:bottom=\"1440\" w:left=\"1440\" w:header=\"708\" w:footer=\"708\" w:gutter=\"0\"/>"
        + "</w:sectPr></w:body></w:document>";

    private const string SettingsXml =
        "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>"
        + "<w:settings xmlns:w=\"" + WordNamespace + "\"><w:compat>"
        + "<w:compatSetting w:name=\"compatibilityMode\" w:uri=\"http://schemas.microsoft.com/office/word\" w:val=\"15\"/>"
        + "</w:compat></w:settings>";

    // Writes the empty document into the stream (seekable, readable and writable: a FileStream of the new file). The package is
    // closed here, so everything is in the stream when this returns.
    public static void WriteEmpty(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);
        using var package = Package.Open(stream, FileMode.Create, FileAccess.ReadWrite);

        var document = package.CreatePart(new Uri("/word/document.xml", UriKind.Relative), MainContentType, CompressionOption.Normal);
        Write(document, DocumentXml);
        package.CreateRelationship(document.Uri, TargetMode.Internal, OfficeDocumentRelationship, "rId1");

        var settings = package.CreatePart(new Uri("/word/settings.xml", UriKind.Relative), SettingsContentType, CompressionOption.Normal);
        Write(settings, SettingsXml);
        document.CreateRelationship(settings.Uri, TargetMode.Internal, SettingsRelationship, "rId1");
    }

    private static void Write(PackagePart part, string xml)
    {
        using var output = part.GetStream(FileMode.Create, FileAccess.Write);
        var bytes = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false).GetBytes(xml);
        output.Write(bytes, 0, bytes.Length);
    }
}
