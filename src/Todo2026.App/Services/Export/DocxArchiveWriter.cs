using System.IO;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using Todo2026.Core.Domain;

namespace Todo2026.App.Services.Export;

// The DOCX export of the ARCHIVE (D-16, D-19). Skeleton: an empty document.
public static class DocxArchiveWriter
{
    public static void Write(Stream stream, DateOnly from, DateOnly to, IReadOnlyList<Item> items, string dataPath)
    {
        ArgumentNullException.ThrowIfNull(stream);
        ArgumentNullException.ThrowIfNull(items);
        using var document = WordprocessingDocument.Create(stream, DocumentFormat.OpenXml.WordprocessingDocumentType.Document);
        var main = document.AddMainDocumentPart();
        main.Document = new Document(new Body(new SectionProperties()));
    }
}
