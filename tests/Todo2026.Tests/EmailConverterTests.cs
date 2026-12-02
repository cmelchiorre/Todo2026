using System.IO;
using System.Text;
using MimeKit;
using Todo2026.App.Services.Email;

namespace Todo2026.Tests;

// MsgEmailConverter on real Outlook-authored messages (ITEM-13, D-20). The fixtures and their expected content are recorded in
// Fixtures/Email/README.md.
[TestClass]
public sealed class EmailConverterTests
{
    private const string RtfSubject = "RtfSampleEmail";

    private static readonly string[] TwoReferences = ["r1@x", "r2@x"];

    [TestMethod, TestCategory("Unit")]
    public void ToEml_RealOutlookRtfMessage_ParsesBackWithSubjectSenderRecipientsAndBody()
    {
        var converter = new MsgEmailConverter();
        var msg = Fixture("outlook-rtf.msg");

        var eml = converter.ToEml(msg, EmailFormat.Msg);

        var parsed = Parse(eml);
        Assert.AreEqual(RtfSubject, parsed.Subject);
        Assert.AreEqual(converter.ReadSubject(msg, EmailFormat.Msg), parsed.Subject);
        Assert.AreEqual("Chris.Wilson@leeds.gov.uk", parsed.From.Mailboxes.Single().Address);
        Assert.AreEqual("Chris.Wilson@leeds.gov.uk", parsed.To.Mailboxes.Single().Address);
        Assert.IsFalse(string.IsNullOrWhiteSpace(parsed.TextBody ?? parsed.HtmlBody), "The .eml must carry a body.");
    }

    [TestMethod, TestCategory("Unit")]
    public void ToEml_RealOutlookRtfMessage_KeepsTheOriginalMessageIdAndDate()
    {
        var parsed = Parse(new MsgEmailConverter().ToEml(Fixture("outlook-rtf.msg"), EmailFormat.Msg));

        Assert.AreEqual("6BA412B7BBD2FD42861293C22F31BF8F1AECAB67@pifmbx04.Leeds.gov.uk", parsed.MessageId);
        Assert.AreEqual(new DateTimeOffset(2017, 10, 23, 7, 31, 9, TimeSpan.Zero), parsed.Date.ToUniversalTime());
    }

    [TestMethod, TestCategory("Unit")]
    public void ReadSubject_RealOutlookRtfMessage_ReadsTheSubject()
    {
        // The RTF body of this sample is Windows-1252: MsgReader needs the code-page provider, which the converter registers itself
        // (research Pitfall 1). No test registers it.
        Assert.AreEqual(RtfSubject, new MsgEmailConverter().ReadSubject(Fixture("outlook-rtf.msg"), EmailFormat.Msg));
    }

    [TestMethod, TestCategory("Unit")]
    public void Converter_RegistersTheWindowsCodePagesInItsTypeInitializer()
    {
        System.Runtime.CompilerServices.RuntimeHelpers.RunClassConstructor(typeof(MsgEmailConverter).TypeHandle);

        Assert.IsNotNull(typeof(MsgEmailConverter).TypeInitializer, "The registration belongs in the static constructor.");
        Assert.AreEqual(1252, Encoding.GetEncoding("Windows-1252").CodePage);
    }

    [TestMethod, TestCategory("Unit")]
    public void ToEml_MessageWithAttachments_KeepsTheAttachmentAndTheInlineImageAsLinkedResource()
    {
        var parsed = Parse(new MsgEmailConverter().ToEml(Fixture("outlook-attachment.msg"), EmailFormat.Msg));

        Assert.AreEqual("This is the subject", parsed.Subject);
        var attachment = parsed.Attachments.OfType<MimePart>().Single();
        Assert.AreEqual("peterpan.jpg", attachment.FileName);
        Assert.AreEqual(39150, Decoded(attachment).Length);

        var inline = parsed.BodyParts.OfType<MimePart>().Single(p => p.ContentId == "tinkerbell.jpg");
        Assert.AreEqual(49353, Decoded(inline).Length);
        Assert.IsFalse(inline.IsAttachment, "An inline image with a Content-Id stays a linked resource of the HTML body.");
        Assert.IsNotNull(parsed.HtmlBody);
    }

    [TestMethod, TestCategory("Unit")]
    public void ToEml_MessageWithAttachments_KeepsToCcAndBcc()
    {
        var parsed = Parse(new MsgEmailConverter().ToEml(Fixture("outlook-attachment.msg"), EmailFormat.Msg));

        Assert.AreEqual("peterpan@neverland.com", parsed.From.Mailboxes.Single().Address);
        Assert.AreEqual("crocodile@neverland.com", parsed.To.Mailboxes.Single().Address);
        Assert.AreEqual("tinkerbel@neverland.com", parsed.Cc.Mailboxes.Single().Address);
        Assert.AreEqual("wendy@neverland.com", parsed.Bcc.Mailboxes.Single().Address);
    }

    [TestMethod, TestCategory("Unit")]
    public void ToEml_MessageWithAttachedMessage_BecomesAMessagePartWithTheInnerSubject()
    {
        var parsed = Parse(new MsgEmailConverter().ToEml(Fixture("outlook-nested.msg"), EmailFormat.Msg));

        Assert.AreEqual("FW: Msg Attachment Test", parsed.Subject);
        var nested = parsed.Attachments.OfType<MessagePart>().Single().Message;
        Assert.IsNotNull(nested);
        Assert.AreEqual("Msg Attachment Test", nested.Subject);
        Assert.AreEqual("d.triendl@cp-solutions.at", nested.From.Mailboxes.Single().Address);
    }

    [TestMethod, TestCategory("Unit")]
    public void ToEml_AttachedOutlookItemThatIsNotAnEmail_StaysAnOutlookFile()
    {
        var msg = WithStringProperty(Fixture("outlook-nested.msg"), MessageClassStream, "IPM.Contact", NestedMessageStorage);

        var parsed = Parse(new MsgEmailConverter().ToEml(msg, EmailFormat.Msg));

        Assert.AreEqual(0, parsed.Attachments.OfType<MessagePart>().Count());
        var item = parsed.Attachments.OfType<MimePart>().Single();
        Assert.AreEqual("Msg Attachment Test.msg", item.FileName);
        Assert.AreEqual("application/vnd.ms-outlook", item.ContentType.MimeType);
        Assert.IsTrue(Decoded(item).Length > 0);
    }

    [TestMethod, TestCategory("Unit")]
    public void BodyHtmlOf_OnlyRtf_ConvertsTheRtfToHtml()
    {
        var html = MsgEmailConverter.BodyHtmlOf(null, "", @"{\rtf1\ansi {\b bold} caf\'e8}");

        Assert.IsNotNull(html);
        StringAssert.Matches(html, new System.Text.RegularExpressions.Regex("<(b|strong)>bold</(b|strong)>"));
        StringAssert.Contains(System.Net.WebUtility.HtmlDecode(html), "cafè");
    }

    [TestMethod, TestCategory("Unit")]
    public void BodyHtmlOf_WithAnHtmlBody_ReturnsItUnchanged()
    {
        const string Html = "<p>Hello</p>";

        Assert.AreSame(Html, MsgEmailConverter.BodyHtmlOf(Html, "Hello", @"{\rtf1\ansi Hello}"));
    }

    [TestMethod, TestCategory("Unit")]
    public void BodyHtmlOf_WithATextBody_KeepsTheTextAndAddsNoHtml()
    {
        Assert.IsNull(MsgEmailConverter.BodyHtmlOf(null, "Hello", @"{\rtf1\ansi Hello}"));
    }

    [TestMethod, TestCategory("Unit")]
    public void Convert_BytesThatAreNotAnOutlookMessage_AreNotConvertible()
    {
        var converter = new MsgEmailConverter();
        var garbage = Encoding.ASCII.GetBytes("This is not a compound file.");

        AssertCause(Assert.ThrowsExactly<EmailNotConvertibleException>(() => converter.ToEml(garbage, EmailFormat.Msg)));
        AssertCause(Assert.ThrowsExactly<EmailNotConvertibleException>(() => converter.ReadSubject(garbage, EmailFormat.Msg)));
        AssertCause(Assert.ThrowsExactly<EmailNotConvertibleException>(() => converter.ToEml([], EmailFormat.Msg)));
    }

    [TestMethod, TestCategory("Unit")]
    [DataRow("IPM.Contact")]
    [DataRow("IPM.Appointment")]
    [DataRow("IPM.Task")]
    [DataRow("IPM.StickyNote")]
    public void Convert_OutlookItemThatIsNotAnEmail_IsNotConvertible(string messageClass)
    {
        var converter = new MsgEmailConverter();
        var item = WithStringProperty(Fixture("outlook-attachment.msg"), MessageClassStream, messageClass);

        AssertCause(Assert.ThrowsExactly<EmailNotConvertibleException>(() => converter.ToEml(item, EmailFormat.Msg)));
        AssertCause(Assert.ThrowsExactly<EmailNotConvertibleException>(() => converter.ReadSubject(item, EmailFormat.Msg)));
    }

    [TestMethod, TestCategory("Unit")]
    [DataRow("IPM.Note.SMIME")]
    [DataRow("IPM.Note.SMIME.MultipartSigned")]
    public void Convert_EncryptedOrSignedEmail_IsNotConvertible(string messageClass)
    {
        var converter = new MsgEmailConverter();
        var secured = WithStringProperty(Fixture("outlook-attachment.msg"), MessageClassStream, messageClass);

        AssertCause(Assert.ThrowsExactly<EmailNotConvertibleException>(() => converter.ToEml(secured, EmailFormat.Msg)));
    }

    [TestMethod, TestCategory("Unit")]
    public void Convert_MessageLargerThanTheCap_IsNotConvertible()
    {
        var converter = new MsgEmailConverter();
        var huge = new byte[MsgEmailConverter.MaxEmailBytes + 1];

        AssertCause(Assert.ThrowsExactly<EmailNotConvertibleException>(() => converter.ToEml(huge, EmailFormat.Msg)));
        AssertCause(Assert.ThrowsExactly<EmailNotConvertibleException>(() => converter.ReadSubject(huge, EmailFormat.Eml)));
        AssertCause(Assert.ThrowsExactly<EmailNotConvertibleException>(() => converter.ToEml(huge, EmailFormat.Eml)));
    }

    [TestMethod, TestCategory("Unit")]
    public void ToEml_MessageWithoutMessageId_GetsAnIdThatNamesNoMachineAndNoUser()
    {
        var eml = new MsgEmailConverter().ToEml(Fixture("outlook-attachment.msg"), EmailFormat.Msg);

        var parsed = Parse(eml);
        StringAssert.EndsWith(parsed.MessageId, "@todo2026.invalid");
        var text = Encoding.UTF8.GetString(eml);
        Assert.IsFalse(text.Contains(Environment.MachineName, StringComparison.OrdinalIgnoreCase), "The .eml names this machine.");
        Assert.IsFalse(text.Contains(Environment.UserName, StringComparison.OrdinalIgnoreCase), "The .eml names this user.");
    }

    // D-30, Phase 5 COVERAGE "msg:message-ids": the thread headers of the message are copied like the Message-Id. Outlook keeps
    // the ids with or without angle brackets; the copy holds the bare ids in MimeKit (which adds the brackets) in the stored order.
    [TestMethod, TestCategory("Unit")]
    public void CopyThreadHeaders_SetsInReplyToAndReferences_InTheirStoredOrder()
    {
        var mime = new MimeMessage();

        MsgEmailConverter.CopyThreadHeaders(mime, "<a@x>", "<r1@x> <r2@x>");

        Assert.AreEqual("a@x", mime.InReplyTo);
        CollectionAssert.AreEqual(TwoReferences, mime.References.ToArray());
        var written = Written(mime);
        StringAssert.Contains(written, "In-Reply-To: <a@x>");
        StringAssert.Contains(written, "References: <r1@x> <r2@x>");
    }

    [TestMethod, TestCategory("Unit")]
    [DataRow("a@x", "r1@x  r2@x", DisplayName = "bare ids, extra spaces")]
    [DataRow("  <a@x> ", "<r1@x>\r\n <r2@x>", DisplayName = "surrounding blanks, a folded list")]
    public void CopyThreadHeaders_AcceptsBareIdsAndFoldedLists(string inReplyTo, string references)
    {
        var mime = new MimeMessage();

        MsgEmailConverter.CopyThreadHeaders(mime, inReplyTo, references);

        Assert.AreEqual("a@x", mime.InReplyTo);
        CollectionAssert.AreEqual(TwoReferences, mime.References.ToArray());
    }

    [TestMethod, TestCategory("Unit")]
    [DataRow(null, null)]
    [DataRow("", "")]
    [DataRow("   ", "\t \r\n")]
    [DataRow("<>", "< >")]
    public void CopyThreadHeaders_BlankValues_SetNeitherHeader(string? inReplyTo, string? references)
    {
        var mime = new MimeMessage();

        MsgEmailConverter.CopyThreadHeaders(mime, inReplyTo, references);

        Assert.IsNull(mime.InReplyTo);
        Assert.AreEqual(0, mime.References.Count);
        var written = Written(mime);
        Assert.IsFalse(written.Contains("In-Reply-To", StringComparison.OrdinalIgnoreCase));
        Assert.IsFalse(written.Contains("References", StringComparison.OrdinalIgnoreCase));
    }

    // A message without the headers (all three fixtures) converts as before: neither header appears.
    [TestMethod, TestCategory("Unit")]
    [DataRow("outlook-rtf.msg")]
    [DataRow("outlook-attachment.msg")]
    public void ToEml_RealMessageWithoutThreadHeaders_HasNeitherHeader(string fixture)
    {
        var parsed = Parse(new MsgEmailConverter().ToEml(Fixture(fixture), EmailFormat.Msg));

        Assert.IsNull(parsed.InReplyTo);
        Assert.AreEqual(0, parsed.References.Count);
    }

    // D-30: a real message that carries both headers (the forwarded reply of outlook-nested.msg) keeps them in the .eml.
    [TestMethod, TestCategory("Unit")]
    public void ToEml_RealMessageWithThreadHeaders_KeepsInReplyToAndReferences()
    {
        const string Id = "DU2P193MB2002BFDF69BC4B02DF594370B35CA@DU2P193MB2002.EURP193.PROD.OUTLOOK.COM";
        var eml = new MsgEmailConverter().ToEml(Fixture("outlook-nested.msg"), EmailFormat.Msg);

        var parsed = Parse(eml);

        Assert.AreEqual(Id, parsed.InReplyTo);
        Assert.AreEqual(1, parsed.References.Count);
        Assert.AreEqual(Id, parsed.References[0]);
        var text = Encoding.UTF8.GetString(eml);
        StringAssert.Contains(text, "In-Reply-To: <" + Id + ">");
        StringAssert.Contains(text, "References: <" + Id + ">");
    }

    private static string Written(MimeMessage mime)
    {
        using var stream = new MemoryStream();
        mime.WriteTo(stream);
        return Encoding.UTF8.GetString(stream.ToArray());
    }

    [TestMethod, TestCategory("Unit")]
    public void ToEml_EmlInput_IsKeptByteForByte()
    {
        var eml = Encoding.ASCII.GetBytes("From: a@example.com\r\nSubject: Hello\r\n\r\nBody\r\n");

        CollectionAssert.AreEqual(eml, new MsgEmailConverter().ToEml(eml, EmailFormat.Eml));
    }

    [TestMethod, TestCategory("Unit")]
    public void ReadSubject_EmlWithAnEncodedSubject_DecodesIt()
    {
        const string Subject = "Préventif 日本";
        var encoded = "=?UTF-8?B?" + Convert.ToBase64String(Encoding.UTF8.GetBytes(Subject)) + "?=";
        var eml = Encoding.ASCII.GetBytes($"From: a@example.com\r\nSubject: {encoded}\r\n\r\nBody\r\n");

        Assert.AreEqual(Subject, new MsgEmailConverter().ReadSubject(eml, EmailFormat.Eml));
    }

    [TestMethod, TestCategory("Unit")]
    public void ReadSubject_EmlWithoutSubject_IsEmpty()
    {
        var eml = Encoding.ASCII.GetBytes("From: a@example.com\r\n\r\nBody\r\n");

        Assert.AreEqual("", new MsgEmailConverter().ReadSubject(eml, EmailFormat.Eml));
    }

    [TestMethod, TestCategory("Unit")]
    public void ReadSubject_MsgWithoutSubject_IsEmpty()
    {
        var converter = new MsgEmailConverter();
        var msg = WithStringProperty(Fixture("outlook-attachment.msg"), SubjectStream, null);

        Assert.AreEqual("", converter.ReadSubject(msg, EmailFormat.Msg));
        Assert.AreEqual("", Parse(converter.ToEml(msg, EmailFormat.Msg)).Subject ?? "");
    }

    [TestMethod, TestCategory("Unit")]
    public void ReadSubject_EmptyEml_IsNotConvertible()
    {
        AssertCause(Assert.ThrowsExactly<EmailNotConvertibleException>(() => new MsgEmailConverter().ReadSubject([], EmailFormat.Eml)));
    }

    // MAPI string properties of an Outlook message live in streams named after the property tag and type (001F: UTF-16).
    private const string MessageClassStream = "__substg1.0_001A001F";
    private const string SubjectStream = "__substg1.0_0037001F";

    // Where Outlook stores the first attachment and, for an attached item, the item itself (PR_ATTACH_DATA_OBJ).
    private static readonly string[] NestedMessageStorage = ["__attach_version1.0_#00000000", "__substg1.0_3701000D"];

    // A copy of a real message with one string property replaced (or removed when value is null), in the message itself or in a
    // storage below it: turns the email (or an attached one) into another Outlook item type without another fixture.
    private static byte[] WithStringProperty(byte[] msg, string streamName, string? value, params string[] storagePath)
    {
        using var copy = new MemoryStream();
        copy.Write(msg);
        copy.Position = 0;
        using (var root = OpenMcdf.RootStorage.Open(copy, OpenMcdf.StorageModeFlags.LeaveOpen))
        {
            OpenMcdf.Storage storage = root;
            foreach (var name in storagePath)
            {
                storage = storage.OpenStorage(name);
            }

            if (value is null)
            {
                storage.Delete(streamName);
            }
            else
            {
                using var stream = storage.OpenStream(streamName);
                stream.SetLength(0);
                stream.Write(Encoding.Unicode.GetBytes(value));
            }

            root.Flush(consolidate: false);
        }

        return copy.ToArray();
    }

    // Flow 5a shows the cause to the USER, so it must be stated.
    private static void AssertCause(EmailNotConvertibleException error)
    {
        Assert.IsFalse(string.IsNullOrWhiteSpace(error.Message), "The cause must be stated.");
    }

    private static byte[] Decoded(MimePart part)
    {
        using var output = new MemoryStream();
        Assert.IsNotNull(part.Content);
        part.Content.DecodeTo(output);
        return output.ToArray();
    }

    // Code review WR-04: a recipient with no SMTP address keeps its Exchange legacy DN as its address (MsgReader falls back to
    // PR_EMAIL_ADDRESS), which is no internet address. The message still converts: the recipient keeps its display name as an empty
    // group ("Wilson, Chris": ;), the DN is never written, and the sender without an SMTP address has no From (the existing rule).
    [TestMethod, TestCategory("Unit")]
    public void ToEml_ARecipientWithAnExchangeDnOnly_StillConverts_KeepingTheDisplayName()
    {
        var msg = WithoutSmtpAddresses(Fixture("outlook-rtf.msg"));

        var eml = new MsgEmailConverter().ToEml(msg, EmailFormat.Msg);

        var parsed = Parse(eml);
        Assert.AreEqual(RtfSubject, parsed.Subject);
        var recipient = parsed.To.Single() as GroupAddress ?? throw new AssertFailedException("The recipient is not a named group.");
        Assert.AreEqual("Wilson, Chris", recipient.Name);
        Assert.AreEqual(0, recipient.Members.Count);
        Assert.AreEqual(0, parsed.From.Count);
        Assert.IsFalse(Encoding.ASCII.GetString(eml).Contains("/O=EXCHANGE", StringComparison.OrdinalIgnoreCase), "no DN in the copy");
    }

    // WR-04: the address rule on its own. Only local@domain is an address; anything else is no mailbox (no made-up address).
    [TestMethod, TestCategory("Unit")]
    [DataRow("Ann Example", "ann@example.com", "Ann Example", DisplayName = "an SMTP address")]
    [DataRow(null, " ann@example.com ", "", DisplayName = "an SMTP address without a name")]
    public void MailboxOf_KeepsAnInternetAddress(string? name, string email, string expectedName)
    {
        var mailbox = MsgEmailConverter.MailboxOf(name, email) ?? throw new AssertFailedException("No mailbox.");

        Assert.AreEqual(expectedName, mailbox.Name ?? "");
        Assert.AreEqual("ann@example.com", mailbox.Address);
    }

    [TestMethod, TestCategory("Unit")]
    [DataRow("John Doe", "john doe", DisplayName = "an unresolved draft recipient")]
    [DataRow("Wilson, Chris", "/O=EXCHANGELABS/OU=X/CN=RECIPIENTS/CN=CW", DisplayName = "an Exchange DN without spaces")]
    [DataRow("Wilson, Chris", "/O=EXCHANGE/OU=EXCHANGE ADMINISTRATIVE GROUP (FYDIBOHF23SPDLT)/CN=RECIPIENTS/CN=CW", DisplayName = "an Exchange DN")]
    [DataRow("Ann", "ann@", DisplayName = "no domain")]
    [DataRow("Ann", null, DisplayName = "no address")]
    public void MailboxOf_IsNull_ForAnythingButAnInternetAddress(string? name, string? email) =>
        Assert.IsNull(MsgEmailConverter.MailboxOf(name, email));

    // WR-04: a recipient without an internet address keeps its display name as an empty group; without a name it is left out.
    [TestMethod, TestCategory("Unit")]
    public void RecipientOf_FallsBackToTheDisplayName_ElseNothing()
    {
        Assert.AreEqual("bob@example.com", (MsgEmailConverter.RecipientOf("Bob", "bob@example.com") as MailboxAddress)?.Address);
        var named = MsgEmailConverter.RecipientOf(" John Doe ", "john doe") as GroupAddress;
        Assert.AreEqual("John Doe", named?.Name);
        Assert.AreEqual(0, named?.Members.Count);
        Assert.IsNull(MsgEmailConverter.RecipientOf(null, "/O=EXCHANGELABS/OU=X/CN=RECIPIENTS/CN=CW"));
        Assert.IsNull(MsgEmailConverter.RecipientOf(" ", null));
    }

    // The fixture with every SMTP address property removed (the sender's PR_SENDER_SMTP_ADDRESS, PR_SENT_REPRESENTING_SMTP_ADDRESS
    // and 0x5D09, the recipient's PR_SMTP_ADDRESS): what a message from an Exchange setup that stored no SMTP address looks like.
    private static byte[] WithoutSmtpAddresses(byte[] msg)
    {
        using var stream = new MemoryStream();
        stream.Write(msg);
        using (var root = OpenMcdf.RootStorage.Open(stream, OpenMcdf.StorageModeFlags.LeaveOpen))
        {
            foreach (var name in new[] { "__substg1.0_5D01001F", "__substg1.0_5D02001F", "__substg1.0_5D09001F" })
            {
                root.Delete(name);
            }

            root.OpenStorage("__recip_version1.0_#00000000").Delete("__substg1.0_39FE001F");
        }

        return stream.ToArray();
    }

    internal static byte[] Fixture(string name) =>
        File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Email", name));

    internal static MimeMessage Parse(byte[] eml)
    {
        using var stream = new MemoryStream(eml);
        return MimeMessage.Load(stream);
    }
}
