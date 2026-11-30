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

    private static readonly string[] ItemFields =
    [
        "title", "description", "contents", "tags", "priority", "deadline", "reminder", "links", "createdDate", "archivedDate",
        "lastModifiedDate",
    ];

    private static readonly string[] TwoTags = ["home", "money"];

    private static readonly string[] GivenOrder = ["c", "a", "b"];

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

    // ----- the edge rows of ARCH-06 -----

    [TestMethod, TestCategory("Unit")]
    public void Write_OfAnItemWithEveryField_WritesThemCamelCase_WithoutIdOrStatus()
    {
        var item = ArchivedItem("Pay rent");
        item.Tags = ["home", "money"];
        item.Priority = Priority.High;
        item.Deadline = new DateOnly(2026, 12, 1);
        item.Reminder = new Reminder { Date = new DateOnly(2026, 11, 28), IntervalDays = 7 };
        item.Links = [new Link { Caption = "Bank", Target = "https://bank.example" }, new Link { Caption = "Note", Target = @"Files\n.docx" }];
        using var folder = new TempFolder();

        using var json = JsonDocument.Parse(WriteToFile(folder, [item]));
        var written = json.RootElement.GetProperty("items")[0];

        CollectionAssert.AreEqual(
            ItemFields,
            written.EnumerateObject().Select(p => p.Name).ToArray(),
            "D-18 fields in order; no id, no status");
        Assert.AreEqual("Pay rent", written.GetProperty("title").GetString());
        Assert.AreEqual("Monthly", written.GetProperty("description").GetString());
        CollectionAssert.AreEqual(TwoTags, written.GetProperty("tags").EnumerateArray().Select(t => t.GetString()).ToArray());
        Assert.AreEqual("High", written.GetProperty("priority").GetString());
        Assert.AreEqual("2026-12-01", written.GetProperty("deadline").GetString());
        Assert.AreEqual("2026-11-28", written.GetProperty("reminder").GetProperty("date").GetString());
        Assert.AreEqual(7, written.GetProperty("reminder").GetProperty("intervalDays").GetInt32());
        var links = written.GetProperty("links");
        Assert.AreEqual("Bank", links[0].GetProperty("caption").GetString());
        Assert.AreEqual("https://bank.example", links[0].GetProperty("target").GetString());
        Assert.AreEqual(@"Files\n.docx", links[1].GetProperty("target").GetString());
        Assert.AreEqual("2026-10-01", written.GetProperty("createdDate").GetString());
        Assert.AreEqual("2026-10-31", written.GetProperty("archivedDate").GetString());
        Assert.AreEqual("2026-10-30", written.GetProperty("lastModifiedDate").GetString());
    }

    [TestMethod, TestCategory("Unit")]
    public void Write_OfABareItem_WritesEmptyContentsEmptyListsAndNulls()
    {
        using var folder = new TempFolder();

        using var json = JsonDocument.Parse(WriteToFile(folder, [ArchivedItem("Bare")]));
        var written = json.RootElement.GetProperty("items")[0];

        Assert.AreEqual("", written.GetProperty("contents").GetProperty("text").GetString());
        Assert.AreEqual("", written.GetProperty("contents").GetProperty("html").GetString());
        Assert.AreEqual(0, written.GetProperty("tags").GetArrayLength());
        Assert.AreEqual(0, written.GetProperty("links").GetArrayLength());
        Assert.AreEqual(JsonValueKind.Null, written.GetProperty("deadline").ValueKind);
        Assert.AreEqual(JsonValueKind.Null, written.GetProperty("reminder").ValueKind);
    }

    [TestMethod, TestCategory("Unit")]
    public void Write_OfAReminderWithoutInterval_WritesIntervalDaysNull()
    {
        var item = ArchivedItem("Once");
        item.Reminder = new Reminder { Date = new DateOnly(2026, 11, 28) };
        using var folder = new TempFolder();

        using var json = JsonDocument.Parse(WriteToFile(folder, [item]));

        Assert.AreEqual(
            JsonValueKind.Null,
            json.RootElement.GetProperty("items")[0].GetProperty("reminder").GetProperty("intervalDays").ValueKind);
    }

    [TestMethod, TestCategory("Unit")]
    public void Write_OfNoItems_WritesItemCountZeroAndAnEmptyArray()
    {
        using var folder = new TempFolder();

        using var json = JsonDocument.Parse(WriteToFile(folder, []));

        Assert.AreEqual(0, json.RootElement.GetProperty("itemCount").GetInt32());
        Assert.AreEqual(JsonValueKind.Array, json.RootElement.GetProperty("items").ValueKind);
        Assert.AreEqual(0, json.RootElement.GetProperty("items").GetArrayLength());
    }

    [TestMethod, TestCategory("Unit")]
    public void Write_KeepsTheOrderOfTheItems()
    {
        using var folder = new TempFolder();

        using var json = JsonDocument.Parse(WriteToFile(folder, [ArchivedItem("c"), ArchivedItem("a"), ArchivedItem("b")]));

        CollectionAssert.AreEqual(
            GivenOrder,
            json.RootElement.GetProperty("items").EnumerateArray().Select(i => i.GetProperty("title").GetString()).ToArray());
    }

    // Pitfall 15: the file is compared by deserializing it; only BMP text is asserted literally.
    [TestMethod, TestCategory("Unit")]
    public void Write_RoundTripsMarkupQuotesEmojiAndControlCharacters_AndWritesBmpTextLiterally()
    {
        const string title = "Caffè <b>&\"x\" 😀 \u0007";
        using var folder = new TempFolder();

        var bytes = WriteToFile(folder, [ArchivedItem(title)]);

        using var json = JsonDocument.Parse(bytes);
        Assert.AreEqual(title, json.RootElement.GetProperty("items")[0].GetProperty("title").GetString());
        StringAssert.Contains(System.Text.Encoding.UTF8.GetString(bytes), "Caffè <b>&", "non-ASCII BMP text and markup are not escaped");
    }

    [TestMethod, TestCategory("Unit")]
    public void Write_OfARefusedContents_ExportsItsPlainText()
    {
        var hostile = "<FlowDocument xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\">"
            + "<Paragraph><Button Content=\"x\" />visible <Bold>text</Bold></Paragraph></FlowDocument>";
        using var folder = new TempFolder();

        using var json = JsonDocument.Parse(WriteToFile(folder, [ArchivedItem("Tampered", hostile)]));
        var contents = json.RootElement.GetProperty("items")[0].GetProperty("contents");

        Assert.AreEqual("visible text", contents.GetProperty("text").GetString());
        Assert.AreEqual("<p>visible text</p>", contents.GetProperty("html").GetString());
    }
}
