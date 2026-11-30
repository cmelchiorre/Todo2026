using System.IO;
using System.Text.Json;
using System.Windows.Documents;
using Todo2026.App.Services;
using Todo2026.Core.Domain;
using Todo2026.Core.Export;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

// The JSON export of the ARCHIVE (ARCH-06, D-18): the envelope, every data field of an ITEM, and the Contents as "text" and
// "html" from the one Contents walker (D-17). Files are parsed back with JsonDocument: the text of the file is never compared
// literally where System.Text.Json may escape (research Pitfall 15).
[TestClass]
public sealed class JsonArchiveWriterTests
{
    private const string LinkTarget = "https://example.com/a?b=1&c=2";

    private static readonly DateTimeOffset ExportedAt = new(2026, 11, 27, 10, 0, 0, TimeSpan.FromHours(1));
    private static readonly DateOnly From = new(2026, 1, 1);
    private static readonly DateOnly To = new(2026, 11, 27);

    // The stored Contents of "Pay rent": a Bold run and an embedded link, written by XamlWriter exactly as the editor stores it.
    private static string RentContents() => WpfTestHost.Run(() =>
    {
        var paragraph = new Paragraph();
        paragraph.Inlines.Add(new Run("Rent is "));
        paragraph.Inlines.Add(new Bold(new Run("due")));
        paragraph.Inlines.Add(new Run(", pay at the "));
        paragraph.Inlines.Add(new Hyperlink(new Run("bank")) { NavigateUri = new Uri(LinkTarget) });
        return ContentsCodec.Serialize(new FlowDocument(paragraph));
    });

    private static Item ArchivedItem(string title, string contents = "") => new()
    {
        Id = Guid.CreateVersion7(),
        Title = title,
        Description = "Monthly",
        Contents = contents,
        Status = ItemStatus.Archived,
        CreatedDate = new DateOnly(2026, 10, 1),
        LastModifiedDate = new DateOnly(2026, 10, 30),
        ArchivedDate = new DateOnly(2026, 10, 31),
    };

    private static byte[] WriteToFile(TempFolder folder, IReadOnlyList<Item> items)
    {
        var path = folder.Combine("archive.json");
        using (var stream = File.Create(path))
        {
            JsonArchiveWriter.Write(stream, ExportedAt, From, To, items);
        }

        return File.ReadAllBytes(path);
    }

    [TestMethod, TestCategory("Unit")]
    public void Write_OfAFormattedItem_WritesItsContentsAsTextAndHtml_InUtf8WithoutBom()
    {
        using var folder = new TempFolder();
        var bytes = WriteToFile(folder, [ArchivedItem("Pay rent", RentContents())]);

        Assert.AreEqual((byte)'{', bytes[0], "the file starts with '{': UTF-8 without a byte order mark");
        using var json = JsonDocument.Parse(bytes);
        var contents = json.RootElement.GetProperty("items")[0].GetProperty("contents");
        var text = contents.GetProperty("text").GetString()!;
        var html = contents.GetProperty("html").GetString()!;

        StringAssert.Contains(text, "due");
        StringAssert.Contains(text, "bank", "the plain text includes the link caption (arch 1.4)");
        StringAssert.Contains(html, "<b>due</b>");
        StringAssert.Contains(html, "<a href=\"https://example.com/a?b=1&amp;c=2\">bank</a>");
    }

    [TestMethod, TestCategory("Unit")]
    public void Write_WritesTheEnvelope_FormatVersionRangeCountAndExportTimeWithOffset()
    {
        using var folder = new TempFolder();
        var bytes = WriteToFile(folder, [ArchivedItem("Pay rent"), ArchivedItem("Call Anna")]);

        using var json = JsonDocument.Parse(bytes);
        var root = json.RootElement;
        Assert.AreEqual("Todo2026 archive export", root.GetProperty("format").GetString());
        Assert.AreEqual(1, root.GetProperty("formatVersion").GetInt32());
        Assert.AreEqual("2026-11-27T10:00:00+01:00", root.GetProperty("exportedAt").GetString());
        Assert.AreEqual("2026-01-01", root.GetProperty("from").GetString());
        Assert.AreEqual("2026-11-27", root.GetProperty("to").GetString());
        Assert.AreEqual(2, root.GetProperty("itemCount").GetInt32());
        Assert.AreEqual(2, root.GetProperty("items").GetArrayLength());
    }
}
