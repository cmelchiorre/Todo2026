using System.IO;
using System.Text;
using System.Windows;
using Todo2026.App.Services.Drops;
using Todo2026.Core.Links;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

// Reading a drop on the Links control (Add LINK to ITEM (Drag and Drop); ITEM-12, INTEG-02, D-09, D-18). Drops are real WPF
// DataObjects built in memory: no clipboard, no OLE drag, no network.
[TestClass]
public sealed class DropReaderTests
{
    internal static DataObject FileDrop(params string[] paths)
    {
        var data = new DataObject();
        data.SetData(DataFormats.FileDrop, paths);
        return data;
    }

    // INTEG-02 tracer: the standard Windows file drop is a string[] of full paths; one existing file is a LocalItem with the path
    // normalised by Path.GetFullPath (spaces and non-ASCII characters kept verbatim) and IsFolder false.
    [TestMethod, TestCategory("Unit")]
    public void OneFile_IsALocalItem_WithTheNormalisedFullPath()
    {
        using var temp = new TempFolder();
        Directory.CreateDirectory(temp.Combine("x y"));
        var file = temp.Combine("x y", "Rechnung März.pdf");
        File.WriteAllBytes(file, [1, 2, 3]);
        var written = file.Replace('\\', '/');

        var result = DropReader.Read(FileDrop(written));

        Assert.AreEqual(new DropResult.LocalItem(Path.GetFullPath(written), false), result);
        Assert.AreEqual(DropCheck.Acceptable, DropReader.Inspect(FileDrop(written)));
    }

    internal static DataObject Formats(params (string Format, object Value)[] entries)
    {
        var data = new DataObject();
        foreach (var (format, value) in entries)
        {
            data.SetData(format, value);
        }

        return data;
    }

    // What WPF returns for the URL formats of a real drag: a MemoryStream (research Pattern 4).
    internal static MemoryStream Utf16(string text) => new(Encoding.Unicode.GetBytes(text));

    internal static MemoryStream Ansi(string text) => new(Encoding.ASCII.GetBytes(text));

    // FILEGROUPDESCRIPTORW: UINT cItems, then cItems entries of 592 bytes with the WCHAR[260] file name at offset 72.
    internal static MemoryStream GroupDescriptor(params string[] names) => new(GroupDescriptorBytes(names.Length, names));

    internal static byte[] GroupDescriptorBytes(int count, string[] names)
    {
        var bytes = new byte[4 + (592 * names.Length)];
        BitConverter.GetBytes(count).CopyTo(bytes, 0);
        for (var i = 0; i < names.Length; i++)
        {
            Encoding.Unicode.GetBytes(names[i]).CopyTo(bytes, 4 + (592 * i) + 72);
        }

        return bytes;
    }

    private static readonly string[] InvoiceAndNotes = ["Invoice.msg", "Notes ü.eml"];

    internal const string UrlW = "UniformResourceLocatorW";
    internal const string UrlA = "UniformResourceLocator";
    internal const string MozUrl = "text/x-moz-url";
    internal const string Descriptor = "FileGroupDescriptorW";

    // ITEM-12, D-30 (Phase 5 IN-03, 05-SECURITY R-3): one folder is a LocalItem with its full path. The drop never asks the disk
    // whether a path is a folder (a dead network share would freeze the UI thread), so the LocalItem has no IsFolder; the LINK
    // kind is decided by the text (LinkKinds), and a path without an extension is a folder LINK.
    [TestMethod, TestCategory("Unit")]
    public void OneFolder_IsALocalItem_WithItsPath_AndNoDiskProbe()
    {
        using var temp = new TempFolder();
        var folder = temp.Combine("Steuer 2026");
        Directory.CreateDirectory(folder);

        var result = DropReader.Read(FileDrop(folder)) as DropResult.LocalItem ?? throw new AssertFailedException("Not a local item.");

        Assert.AreEqual(folder, result.FullPath);
        Assert.IsNull(typeof(DropResult.LocalItem).GetProperty("IsFolder"), "the drop does not probe the disk for a folder");
        Assert.AreEqual(LinkKind.Folder, LinkKinds.Of(result.FullPath));
        Assert.AreEqual(DropCheck.Acceptable, DropReader.Inspect(FileDrop(folder)));
    }

    // D-09, 1b: several items, or none, are refused; the drag is recognisable (Copy without highlight).
    [TestMethod, TestCategory("Unit")]
    public void TwoPathsOrNone_AreRejectedAsNotSingle_AndRecognisable()
    {
        var two = FileDrop(@"C:\a.txt", @"C:\b.txt");
        Assert.AreEqual(new DropResult.Rejected(DropRejection.NotSingle), DropReader.Read(two));
        Assert.AreEqual(DropCheck.Rejectable, DropReader.Inspect(two));

        var none = FileDrop();
        Assert.AreEqual(new DropResult.Rejected(DropRejection.NotSingle), DropReader.Read(none));
        Assert.AreEqual(DropCheck.Rejectable, DropReader.Inspect(none));
    }

    // ITEM-12 encoding edge: UniformResourceLocatorW is UTF-16 with a trailing NUL; the NUL goes, the URL stays verbatim (spaces
    // and percent-escapes kept), with no title.
    [TestMethod, TestCategory("Unit")]
    public void AUnicodeUrl_LosesItsTrailingNul_AndKeepsItsTextVerbatim()
    {
        var data = Formats((UrlW, Utf16("https://example.com/a b?x=%20\0")));

        Assert.AreEqual(new DropResult.Url("https://example.com/a b?x=%20", null), DropReader.Read(data));
        Assert.AreEqual(DropCheck.Acceptable, DropReader.Inspect(data));
    }

    // The title only from what the source supplies: the second line of text/x-moz-url.
    [TestMethod, TestCategory("Unit")]
    public void AMozillaUrl_GivesTheTitle_FromItsSecondLine()
    {
        var data = Formats((MozUrl, Utf16("https://example.com\nExample Domain")));

        Assert.AreEqual(new DropResult.Url("https://example.com", "Example Domain"), DropReader.Read(data));
    }

    // Chromium: the .url virtual file is named after the page; its name is the title when no x-moz-url says otherwise.
    [TestMethod, TestCategory("Unit")]
    public void TheNameOfAUrlVirtualFile_IsTheTitle_WhenNoMozillaUrlIsPresent()
    {
        var data = Formats((Descriptor, GroupDescriptor("Example Domain.url")), (UrlW, Utf16("https://example.com\0")));

        Assert.AreEqual(new DropResult.Url("https://example.com", "Example Domain"), DropReader.Read(data));
        Assert.AreEqual(DropCheck.Acceptable, DropReader.Inspect(data));
    }

    [TestMethod, TestCategory("Unit")]
    public void TheMozillaTitle_WinsOverTheVirtualFileName()
    {
        var data = Formats(
            (Descriptor, GroupDescriptor("Other.url")),
            (UrlW, Utf16("https://example.com\0")),
            (MozUrl, Utf16("https://example.com\nExample Domain")));

        Assert.AreEqual(new DropResult.Url("https://example.com", "Example Domain"), DropReader.Read(data));
    }

    // UniformResourceLocator is in the system ANSI code page with a trailing NUL.
    [TestMethod, TestCategory("Unit")]
    public void AnAnsiUrl_IsDecoded()
    {
        var data = Formats((UrlA, Ansi("https://example.com/x\0")));

        Assert.AreEqual(new DropResult.Url("https://example.com/x", null), DropReader.Read(data));
    }

    // A mailto address is a web address of the entity model (2.3) in the URL formats.
    [TestMethod, TestCategory("Unit")]
    public void AMailtoUrl_IsAccepted()
    {
        var data = Formats((UrlW, Utf16("mailto:anna@example.com\0")));

        Assert.AreEqual(new DropResult.Url("mailto:anna@example.com", null), DropReader.Read(data));
    }

    // Plain text that is exactly one http or https address (trimmed) is a URL.
    [TestMethod, TestCategory("Unit")]
    public void TextThatIsOneWebAddress_IsAUrl()
    {
        var data = Formats((DataFormats.UnicodeText, " https://example.com "));

        Assert.AreEqual(new DropResult.Url("https://example.com", null), DropReader.Read(data));
        Assert.AreEqual(DropCheck.Acceptable, DropReader.Inspect(data));
    }

    // D-09, T-5-19: other text, a refused scheme, mailto as plain text, whitespace and empty text are refused, and recognisable.
    [TestMethod, TestCategory("Unit")]
    [DataRow("hello")]
    [DataRow("javascript:alert(1)")]
    [DataRow("mailto:anna@example.com")]
    [DataRow("https://example.com and more")]
    [DataRow("   ")]
    [DataRow("")]
    public void OtherText_IsRejectedAsUnsupported(string text)
    {
        var data = Formats((DataFormats.UnicodeText, text));

        Assert.AreEqual(new DropResult.Rejected(DropRejection.Unsupported), DropReader.Read(data));
        Assert.AreEqual(DropCheck.Rejectable, DropReader.Inspect(data));
    }

    // T-5-21: a text address is at most 2048 characters.
    [TestMethod, TestCategory("Unit")]
    public void AnOverlongTextAddress_IsRejected()
    {
        var data = Formats((DataFormats.UnicodeText, "https://example.com/" + new string('a', 2048)));

        Assert.AreEqual(new DropResult.Rejected(DropRejection.Unsupported), DropReader.Read(data));
    }

    [TestMethod, TestCategory("Unit")]
    [DataRow("javascript:x\0")]
    [DataRow("file:///C:/x.txt\0")]
    [DataRow("\0")]
    [DataRow("")]
    public void AUrlFormatWithARefusedOrNoAddress_IsRejectedAsUnsupported(string url)
    {
        var data = Formats((UrlW, Utf16(url)));

        Assert.AreEqual(new DropResult.Rejected(DropRejection.Unsupported), DropReader.Read(data));
        Assert.AreEqual(DropCheck.Rejectable, DropReader.Inspect(data));
    }

    // A FileDrop path wins over the URL formats of the same data object.
    [TestMethod, TestCategory("Unit")]
    public void AFileDrop_WinsOverUrlFormats()
    {
        using var temp = new TempFolder();
        var file = temp.Combine("a.txt");
        File.WriteAllBytes(file, [1]);
        var data = FileDrop(file);
        data.SetData(UrlW, Utf16("https://example.com\0"));

        Assert.AreEqual(new DropResult.LocalItem(file, false), DropReader.Read(data));
    }

    // D-18: no known format is no drop at all (None); a virtual mail alone, without the FileContents to read it from, is
    // recognisable and refused as an email that cannot be read (flow 5a, plan 05-13).
    [TestMethod, TestCategory("Unit")]
    public void AnEmptyDrag_IsNothing_AndAVirtualFileAlone_IsRejectable()
    {
        Assert.AreEqual(DropCheck.Nothing, DropReader.Inspect(new DataObject()));
        Assert.AreEqual(DropCheck.Nothing, DropReader.Inspect(Formats(("Todo2026.Unknown", "not a known format"))));
        Assert.AreEqual(new DropResult.Rejected(DropRejection.Unsupported), DropReader.Read(new DataObject()));

        var mail = Formats((Descriptor, GroupDescriptor("Invoice.msg")));
        Assert.AreEqual(DropCheck.Rejectable, DropReader.Inspect(mail));
        Assert.AreEqual(new DropResult.Rejected(DropRejection.EmailUnreadable), DropReader.Read(mail));
    }

    // FILEGROUPDESCRIPTORW parsing (plan 05-13 reuses it); a count that does not fit the stream gives no names and never throws
    // (T-5-21).
    [TestMethod, TestCategory("Unit")]
    public void TheVirtualFileNames_AreReadFromTheGroupDescriptor()
    {
        CollectionAssert.AreEqual(
            InvoiceAndNotes,
            DropReader.VirtualFileNames(Formats((Descriptor, GroupDescriptor("Invoice.msg", "Notes ü.eml")))).ToArray());

        var corrupt = Formats((Descriptor, new MemoryStream(GroupDescriptorBytes(1000, ["a.msg"]))));
        Assert.AreEqual(0, DropReader.VirtualFileNames(corrupt).Count);
        Assert.AreEqual(0, DropReader.VirtualFileNames(Formats((Descriptor, new MemoryStream(new byte[] { 1, 2 })))).Count);
        Assert.AreEqual(0, DropReader.VirtualFileNames(new DataObject()).Count);
    }
}
