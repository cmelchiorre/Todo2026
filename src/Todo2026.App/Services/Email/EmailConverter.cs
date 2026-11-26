using System.IO;
using System.Text;
using MimeKit;
using MsgReader.Outlook;

namespace Todo2026.App.Services.Email;

// The two message formats a dropped email can arrive in: an Outlook message (compound file) or a standard RFC 822 message.
public enum EmailFormat
{
    Msg,
    Eml,
}

// The message cannot become the .eml copy (Add LINK to ITEM (Drag and Drop), flow 5a). The message is the plain cause.
public sealed class EmailNotConvertibleException(string cause) : Exception(cause);

// Turns a dropped email into the .eml copy the spec requires (D-20). The page reads the subject at the drop, for the caption, and
// builds the .eml only at Confirm (D-22). Two implementations exist: the converter and the test fake.
public interface IEmailConverter
{
    // The subject of the message ("" when it has none), without building the .eml.
    string ReadSubject(byte[] message, EmailFormat format);

    // The bytes of the .eml copy.
    byte[] ToEml(byte[] message, EmailFormat format);
}

// The one place that knows the message formats (D-20): MsgReader reads the Outlook message, MimeKitLite writes the .eml.
public sealed class MsgEmailConverter : IEmailConverter
{
    public const long MaxEmailBytes = 100L * 1024 * 1024;

    // Outlook writes RTF bodies in Windows code pages (Windows-1252 and others). .NET has none of them until this provider is
    // registered, and MsgReader's RTF reader then fails its type initializer for the rest of the process (research Pitfall 1:
    // 11 of 12 real Outlook messages failed without it). The provider is part of the shared framework.
    static MsgEmailConverter() => Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

    public string ReadSubject(byte[] message, EmailFormat format)
    {
        using var msg = OpenMsg(message);
        return msg.Subject ?? "";
    }

    public byte[] ToEml(byte[] message, EmailFormat format)
    {
        using var msg = OpenMsg(message);
        var mime = Build(msg);
        using var output = new MemoryStream();
        mime.WriteTo(output);
        return output.ToArray();
    }

    public static string? BodyHtmlOf(string? html, string? text, string? rtf) => throw new NotImplementedException();

    private static Storage.Message OpenMsg(byte[] message) =>
        new(new MemoryStream(message, writable: false), FileAccess.Read, leaveStreamOpen: false);

    private static MimeMessage Build(Storage.Message msg)
    {
        var mime = new MimeMessage { Subject = msg.Subject ?? "" };

        // A sent item has only SentOn; a received one has both, and the Date header of the original mail is the sending time.
        if ((msg.SentOn ?? msg.ReceivedOn) is { } date)
        {
            mime.Date = date;
        }

        if (msg.Sender is { Email: { Length: > 0 } senderAddress } sender)
        {
            mime.From.Add(new MailboxAddress(sender.DisplayName ?? "", senderAddress));
        }

        foreach (var recipient in msg.Recipients)
        {
            var list = recipient.Type switch
            {
                RecipientType.Cc => mime.Cc,
                RecipientType.Bcc => mime.Bcc,
                _ => mime.To,
            };
            list.Add(new MailboxAddress(recipient.DisplayName ?? "", recipient.Email ?? ""));
        }

        // Outlook keeps the transport Message-Id as "<id>"; MimeKit wants the bare id and adds the brackets itself.
        if (!string.IsNullOrWhiteSpace(msg.Id))
        {
            mime.MessageId = msg.Id.Trim().TrimStart('<').TrimEnd('>');
        }

        var body = new BodyBuilder { TextBody = msg.BodyText, HtmlBody = msg.BodyHtml };
        mime.Body = body.ToMessageBody();
        return mime;
    }
}
