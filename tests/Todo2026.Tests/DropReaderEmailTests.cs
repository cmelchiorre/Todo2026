using System.IO;
using System.Text;
using System.Windows;
using Todo2026.App.Services.Drops;
using Todo2026.App.Services.Email;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

// The email rule of the drop reader (ITEM-12, ITEM-13, D-09, D-18, D-21; research Patterns 1-2, Pitfalls 3, 4, 13). The drags are
// FakeDataObject imitations: no clipboard, no OLE drag, no Outlook (D-11). FakeDataObject records every FileContents request, so a
// refused drag is proven never to have asked the source for a mail.
[TestClass]
public sealed class DropReaderEmailTests
{
    private const string UrlW = "UniformResourceLocatorW";

    // A small RFC 822 message as another mail client would hand it over (a virtual .eml).
    internal static readonly byte[] PlainEml = Encoding.ASCII.GetBytes(
        "From: Ann Example <ann@example.com>\r\n" +
        "To: Bob Example <bob@example.com>\r\n" +
        "Subject: Note from Ann\r\n" +
        "Message-ID: <note-1@example.com>\r\n" +
        "Date: Thu, 26 Nov 2026 10:00:00 +0000\r\n" +
        "MIME-Version: 1.0\r\n" +
        "Content-Type: text/plain; charset=us-ascii\r\n" +
        "\r\n" +
        "Hello Bob.\r\n");

    private static byte[] RtfMsg() => EmailConverterTests.Fixture("outlook-rtf.msg");

    // Pitfall 3, T-5-37: a browser link drag carries a virtual "<page>.url" internet shortcut next to the URL formats. A .url entry
    // is never an email: the URL rules decide, and its FileContents is never requested.
    [TestMethod, TestCategory("Unit")]
    public void ABrowserLinkDrag_WithAVirtual_url_File_IsAUrl_NeverAnEmail()
    {
        var drag = new FakeDataObject()
            .WithGroup("Example Domain.url")
            .WithContents(0, FakeDataObject.TymedHGlobal, Encoding.ASCII.GetBytes("[InternetShortcut]\r\nURL=https://example.com\r\n"))
            .With(UrlW, DropReaderTests.Utf16("https://example.com\0"));

        Assert.AreEqual(DropCheck.Acceptable, DropReader.Inspect(drag));
        Assert.AreEqual(new DropResult.Url("https://example.com", "Example Domain"), DropReader.Read(drag));
        Assert.AreEqual(0, drag.ContentRequests.Count);
        Assert.AreEqual(0, drag.ContentQueries.Count);
    }

    // ITEM-12, D-18: several mails are a recognisable drag that is refused (Rejectable), and the drop is refused as several items
    // BEFORE any FileContents is asked for (research Pattern 2: a slow Outlook would render every mail).
    [TestMethod, TestCategory("Unit")]
    public void TwoMails_AreRefusedAsSeveral_WithoutAskingForTheirContents()
    {
        var drag = new FakeDataObject()
            .WithGroup("First.msg", "Second.msg")
            .WithContents(0, FakeDataObject.TymedIStorage, RtfMsg())
            .WithContents(1, FakeDataObject.TymedIStorage, RtfMsg());

        Assert.AreEqual(DropCheck.Rejectable, DropReader.Inspect(drag));
        Assert.AreEqual(new DropResult.Rejected(DropRejection.NotSingle), DropReader.Read(drag));
        Assert.AreEqual(0, drag.ContentRequests.Count, "FileContents is never requested");
        Assert.AreEqual(0, drag.ContentQueries.Count, "FileContents is not even queried");
    }

    // A mail next to another virtual file is a multiple drop too.
    [TestMethod, TestCategory("Unit")]
    public void AMailWithAnotherVirtualFile_IsRefusedAsSeveral()
    {
        var drag = new FakeDataObject().WithGroup("Report.msg", "Budget.xlsx").WithContents(0, FakeDataObject.TymedIStorage, RtfMsg());

        Assert.AreEqual(new DropResult.Rejected(DropRejection.NotSingle), DropReader.Read(drag));
        Assert.AreEqual(0, drag.ContentRequests.Count);
    }

    // Research Pattern 2: other mail clients hand a virtual .eml over as a stream (left positioned at its end by the fake) or as a
    // memory block. Both are read in full, byte for byte, as a standard message.
    [TestMethod, TestCategory("Unit")]
    [DataRow(FakeDataObject.TymedIStream, DisplayName = "IStream")]
    [DataRow(FakeDataObject.TymedHGlobal, DisplayName = "HGLOBAL")]
    public void AVirtual_eml_File_IsReadAsAStandardMessage(int tymed)
    {
        var drag = FakeDataObject.Mail("note.eml", PlainEml, tymed);

        Assert.AreEqual(DropCheck.Acceptable, DropReader.Inspect(drag));
        var email = DropReader.Read(drag) as DropResult.Email ?? throw new AssertFailedException("Not an email.");

        Assert.AreEqual("note.eml", email.Name);
        Assert.AreEqual(EmailFormat.Eml, email.Format);
        CollectionAssert.AreEqual(PlainEml, email.Bytes);
    }

    // D-30, Phase 5 IN-02: a memory block can be larger than the message it carries. When the descriptor declares the size
    // (FD_FILESIZE), exactly that many bytes are the message and nothing after them reaches the stored .eml.
    [TestMethod, TestCategory("Unit")]
    public void AMemoryBlock_WithJunkAfterTheMessage_IsCutToTheDescriptorSize()
    {
        byte[] block = [.. PlainEml, .. Enumerable.Repeat((byte)0xAB, 16)];
        var drag = new FakeDataObject()
            .WithSizedGroup("note.eml", PlainEml.Length)
            .WithContents(0, FakeDataObject.TymedHGlobal, block);

        var email = DropReader.Read(drag) as DropResult.Email ?? throw new AssertFailedException("Not an email.");

        Assert.AreEqual(PlainEml.Length, email.Bytes.Length);
        CollectionAssert.AreEqual(PlainEml, email.Bytes);
    }

    // D-30, IN-02: without a declared size the trailing NUL bytes of an .eml memory block are padding and are removed; a block that
    // does not end in NUL bytes is returned unchanged.
    [TestMethod, TestCategory("Unit")]
    public void AnEmlMemoryBlock_WithoutADeclaredSize_LosesItsTrailingNuls()
    {
        byte[] padded = [.. PlainEml, .. new byte[16]];

        var withPadding = DropReader.Read(FakeDataObject.Mail("note.eml", padded, FakeDataObject.TymedHGlobal)) as DropResult.Email;
        var without = DropReader.Read(FakeDataObject.Mail("note.eml", PlainEml, FakeDataObject.TymedHGlobal)) as DropResult.Email;

        CollectionAssert.AreEqual(PlainEml, withPadding?.Bytes);
        CollectionAssert.AreEqual(PlainEml, without?.Bytes);
    }

    // D-30, IN-02: a .msg is a compound file whose zero padding belongs to the format, and its bytes feed the converter (06-19), so
    // without a declared size it is returned as it is, trailing NUL bytes included.
    [TestMethod, TestCategory("Unit")]
    public void AMsgMemoryBlock_WithoutADeclaredSize_IsNeverTrimmed()
    {
        byte[] block = [.. RtfMsg(), .. new byte[16]];

        var email = DropReader.Read(FakeDataObject.Mail("Invoice.msg", block, FakeDataObject.TymedHGlobal)) as DropResult.Email;

        Assert.AreEqual(EmailFormat.Msg, email?.Format);
        CollectionAssert.AreEqual(block, email?.Bytes);
    }

    // D-30, IN-02: a declared size does not lift the cap; a block above it is still refused before any copy.
    [TestMethod, TestCategory("Unit")]
    public void AnOversizedMemoryBlock_WithADeclaredSize_IsStillRefused()
    {
        var drag = new FakeDataObject()
            .WithSizedGroup("Huge.eml", DropReader.MaxEmailBytes + 1)
            .WithOversizedContents(0, FakeDataObject.TymedHGlobal, DropReader.MaxEmailBytes + 1);

        Assert.AreEqual(new DropResult.Rejected(DropRejection.TooLarge), DropReader.Read(drag));
    }

    // The name rule is case-insensitive (Outlook keeps the subject's case, the extension may be upper case).
    [TestMethod, TestCategory("Unit")]
    public void TheMailExtension_IsMatchedInAnyCase()
    {
        var email = DropReader.Read(FakeDataObject.Mail("Invoice.MSG", RtfMsg())) as DropResult.Email;

        Assert.AreEqual(EmailFormat.Msg, email?.Format);
    }

    // T-5-35: a FileContents above the cap is refused as too large (flow 5a); the size is read from the medium before its bytes are
    // copied, so nothing of that size is copied into managed memory.
    [TestMethod, TestCategory("Unit")]
    [DataRow(FakeDataObject.TymedHGlobal, DisplayName = "HGLOBAL")]
    [DataRow(FakeDataObject.TymedIStream, DisplayName = "IStream")]
    public void AMailAboveTheSizeCap_IsRefusedAsTooLarge(int tymed)
    {
        var drag = new FakeDataObject().WithGroup("Huge.eml").WithOversizedContents(0, tymed, DropReader.MaxEmailBytes + 1);

        Assert.AreEqual(new DropResult.Rejected(DropRejection.TooLarge), DropReader.Read(drag));
    }

    // Code review WR-03, T-5-35: a dragged .msg storage above the cap is refused BEFORE its streams are copied into this process. The
    // size is the sum of the declared stream sizes of the storage tree (its directory); the stream data is never read.
    [TestMethod, TestCategory("Unit")]
    public void AStorageAboveTheSizeCap_IsRefusedBeforeItsStreamsAreCopied()
    {
        var drag = new FakeDataObject()
            .WithGroup("Huge.msg")
            .WithOversizedContents(0, FakeDataObject.TymedIStorage, DropReader.MaxEmailBytes + 1);

        Assert.AreEqual(new DropResult.Rejected(DropRejection.TooLarge), DropReader.Read(drag));
        Assert.IsTrue(
            drag.StorageBytesRead < 4 * 1024 * 1024,
            $"only the directory is read, not the {DropReader.MaxEmailBytes + 1} bytes of the stream (read {drag.StorageBytesRead})");
    }

    // WR-03: the size pre-check walks every sub-storage (recipients, attachments, an attached message) and lets a message within the
    // cap through: the copy is the same Outlook message.
    [TestMethod, TestCategory("Unit")]
    [DataRow("outlook-rtf.msg")]
    [DataRow("outlook-attachment.msg")]
    [DataRow("outlook-nested.msg")]
    public void AStorageWithinTheCap_WithSubStorages_IsCopiedAsTheSameMessage(string fixture)
    {
        var original = EmailConverterTests.Fixture(fixture);
        var email = DropReader.Read(FakeDataObject.Mail("Mail.msg", original)) as DropResult.Email
            ?? throw new AssertFailedException("Not an email.");

        var converter = new MsgEmailConverter();
        Assert.AreEqual(converter.ReadSubject(original, EmailFormat.Msg), converter.ReadSubject(email.Bytes, EmailFormat.Msg));
    }

    // 5a: a source that offers FileContents but cannot render it, and a lone mail entry with no FileContents at all, are a mail that
    // cannot be read; never a crash, never a partial copy.
    [TestMethod, TestCategory("Unit")]
    public void AMailTheSourceCannotRender_IsUnreadable()
    {
        var failing = FakeDataObject.Mail("Quarterly report.msg", RtfMsg());
        failing.RenderFailure = unchecked((int)0x80004005);
        var missing = new FakeDataObject().WithGroup("Quarterly report.msg");

        Assert.AreEqual(new DropResult.Rejected(DropRejection.EmailUnreadable), DropReader.Read(failing));
        Assert.AreEqual(new DropResult.Rejected(DropRejection.EmailUnreadable), DropReader.Read(missing));
        Assert.AreEqual(DropCheck.Rejectable, DropReader.Inspect(missing));
    }

    // D-21, research Pattern 1: the new Outlook is reported to drag only a JSON description of the mail ("Chromium Web Custom MIME
    // Data Format"). That is a mail that cannot be read: a recognisable drag (so Drop fires and the notice is shown), refused as
    // flow 5a, never a crash.
    [TestMethod, TestCategory("Unit")]
    public void TheNewOutlooksChromiumFormatAlone_IsAnUnreadableMail()
    {
        var drag = new FakeDataObject().With(
            "Chromium Web Custom MIME Data Format", Encoding.UTF8.GetBytes("{\"type\":\"mail\",\"id\":\"AAMkAD\"}"));

        Assert.AreEqual(DropCheck.Rejectable, DropReader.Inspect(drag));
        Assert.AreEqual(new DropResult.Rejected(DropRejection.EmailUnreadable), DropReader.Read(drag));
    }

    // D-21: a mail client that drags a message as a real file puts it in the temp folder and deletes it later. A single .eml or .msg
    // file inside Path.GetTempPath() is therefore read like a dragged mail (its bytes, never its path).
    [TestMethod, TestCategory("Unit")]
    public void AnEmlOrMsgFileInTheTempFolder_IsAnEmail()
    {
        using var temp = new TempFolder();
        var eml = temp.Combine("Note from Ann.eml");
        File.WriteAllBytes(eml, PlainEml);
        var msg = temp.Combine("Quarterly report.msg");
        File.WriteAllBytes(msg, RtfMsg());
        StringAssert.StartsWith(eml, Path.GetTempPath(), StringComparison.OrdinalIgnoreCase);

        Assert.AreEqual(DropCheck.Acceptable, DropReader.Inspect(DropReaderTests.FileDrop(eml)));
        var fromEml = DropReader.Read(DropReaderTests.FileDrop(eml)) as DropResult.Email ?? throw new AssertFailedException("Not an email.");
        var fromMsg = DropReader.Read(DropReaderTests.FileDrop(msg)) as DropResult.Email ?? throw new AssertFailedException("Not an email.");

        Assert.AreEqual(("Note from Ann.eml", EmailFormat.Eml), (fromEml.Name, fromEml.Format));
        CollectionAssert.AreEqual(PlainEml, fromEml.Bytes);
        Assert.AreEqual(EmailFormat.Msg, fromMsg.Format);
        CollectionAssert.AreEqual(RtfMsg(), fromMsg.Bytes);
    }

    // D-21, the spec's Additional Information: every other .eml or .msg file (here the committed fixture next to the test binaries)
    // is a file the USER keeps, and becomes a plain file LINK with its absolute path.
    [TestMethod, TestCategory("Unit")]
    public void AnEmlOrMsgFileOutsideTheTempFolder_IsAPlainFile()
    {
        var fixture = Path.Combine(AppContext.BaseDirectory, "Fixtures", "Email", "outlook-rtf.msg");
        if (fixture.StartsWith(Path.GetTempPath(), StringComparison.OrdinalIgnoreCase))
        {
            Assert.Inconclusive("The test binaries are inside the temp folder; the rule cannot be told apart here.");
        }

        Assert.AreEqual(new DropResult.LocalItem(fixture, false), DropReader.Read(DropReaderTests.FileDrop(fixture)));
    }

    // Code review WR-05 (regression guard): a mail dropped under its 8.3 short path is still a temporary mail, copied and named by
    // its long name (Path.GetFullPath expands the short names of existing folders on .NET, and the rule compares real paths too).
    [TestMethod, TestCategory("Unit")]
    public void ATemporaryMailFile_GivenByItsShortPath_IsStillAnEmail()
    {
        using var temp = new TempFolder();
        var eml = temp.Combine("Note from Ann with a long name.eml");
        File.WriteAllBytes(eml, PlainEml);
        var shortPath = ShortPathOf(eml);
        if (shortPath is null || string.Equals(shortPath, eml, StringComparison.OrdinalIgnoreCase))
        {
            Assert.Inconclusive("The volume of the temp folder has no 8.3 short names.");
            return;
        }

        var email = DropReader.Read(DropReaderTests.FileDrop(shortPath)) as DropResult.Email
            ?? throw new AssertFailedException("Not an email: " + shortPath);

        Assert.AreEqual("Note from Ann with a long name.eml", email.Name);
        CollectionAssert.AreEqual(PlainEml, email.Bytes);
    }

    // WR-05: besides the USER's temp folder, the folders where mail clients put a dragged or opened message are temporary too: the
    // per-app folders of packaged apps (%LOCALAPPDATA%\Packages\<app>\..., where the new Outlook and other Store mail clients keep
    // their virtualised temp files) and classic Outlook's secure temp folder (INetCache\Content.Outlook). Anything else is not.
    [TestMethod, TestCategory("Unit")]
    public void TheMailClientTempFolders_AreTemporary_AndNothingElse()
    {
        var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

        Assert.IsTrue(DropReader.IsTemporaryMailLocation(Path.Combine(Path.GetTempPath(), "x", "a.eml")));
        Assert.IsTrue(DropReader.IsTemporaryMailLocation(
            Path.Combine(local, "Packages", "Microsoft.OutlookForWindows_8wekyb3d8bbwe", "AC", "Temp", "a.eml")));
        Assert.IsTrue(DropReader.IsTemporaryMailLocation(
            Path.Combine(local, "Microsoft", "Windows", "INetCache", "Content.Outlook", "AB12CD34", "a.msg")));
        Assert.IsFalse(DropReader.IsTemporaryMailLocation(Path.Combine(local, "PackagesArchive", "a.eml")), "a sibling folder");
        Assert.IsFalse(DropReader.IsTemporaryMailLocation(Path.Combine(local, "Mail archive", "a.eml")));
        Assert.IsFalse(DropReader.IsTemporaryMailLocation(@"D:\Mail\a.eml"));
    }

    // The 8.3 short form of an existing path, or null when it cannot be read.
    private static string? ShortPathOf(string path)
    {
        var buffer = new char[1024];
        var length = GetShortPathNameW(path, buffer, (uint)buffer.Length);
        return length is > 0 and < 1024 ? new string(buffer, 0, (int)length) : null;
    }

    [System.Runtime.InteropServices.DllImport("kernel32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode, ExactSpelling = true)]
    [System.Runtime.InteropServices.DefaultDllImportSearchPaths(System.Runtime.InteropServices.DllImportSearchPath.System32)]
    private static extern uint GetShortPathNameW(string longPath, [System.Runtime.InteropServices.Out] char[] shortPath, uint length);

    // T-5-35: a temporary mail file above the cap is refused before it is read.
    [TestMethod, TestCategory("Unit")]
    public void ATemporaryMailFileAboveTheCap_IsRefusedAsTooLarge()
    {
        using var temp = new TempFolder();
        var huge = temp.Combine("Huge.eml");
        using (var file = new FileStream(huge, FileMode.CreateNew))
        {
            file.SetLength(DropReader.MaxEmailBytes + 1);
        }

        Assert.AreEqual(new DropResult.Rejected(DropRejection.TooLarge), DropReader.Read(DropReaderTests.FileDrop(huge)));
    }

    // A temporary mail file that vanished between the drag and the drop (the mail client cleaned up) is unreadable, never a crash.
    [TestMethod, TestCategory("Unit")]
    public void ATemporaryMailFileThatIsGone_IsUnreadable()
    {
        using var temp = new TempFolder();
        var gone = temp.Combine("Gone.eml");

        Assert.AreEqual(new DropResult.Rejected(DropRejection.EmailUnreadable), DropReader.Read(DropReaderTests.FileDrop(gone)));
    }

    // D-09: the email rule comes first. A drag that carries a mail AND another format (Outlook also offers text) is the mail.
    [TestMethod, TestCategory("Unit")]
    public void AMailWithText_IsTheMail()
    {
        var drag = FakeDataObject.Mail("Quarterly report.msg", RtfMsg()).With(DataFormats.UnicodeText, "From\tSubject\tReceived");

        Assert.IsInstanceOfType<DropResult.Email>(DropReader.Read(drag));
    }
}
