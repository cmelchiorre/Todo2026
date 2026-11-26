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

    internal static byte[] Fixture(string name) =>
        File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Email", name));

    internal static MimeMessage Parse(byte[] eml)
    {
        using var stream = new MemoryStream(eml);
        return MimeMessage.Load(stream);
    }
}
