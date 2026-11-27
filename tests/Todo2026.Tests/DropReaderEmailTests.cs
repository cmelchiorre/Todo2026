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
