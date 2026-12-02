using System.IO;
using System.Text;
using MimeKit;
using MimeKit.Utils;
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
    // The subject of the message ("" when it has none), without building the .eml. Throws EmailNotConvertibleException when the
    // message could never become an .eml, so the drop is refused before the dialog opens.
    string ReadSubject(byte[] message, EmailFormat format);

    // The bytes of the .eml copy. Throws EmailNotConvertibleException (flow 5a) and never returns a partial copy.
    byte[] ToEml(byte[] message, EmailFormat format);
}

// The one place that knows the message formats (D-20): MsgReader reads the Outlook message, MimeKitLite writes the .eml. Works on
// in-memory streams only: no clear-text copy of the mail is ever written to a temporary file (T-5-29).
public sealed class MsgEmailConverter : IEmailConverter
{
    public const long MaxEmailBytes = 100L * 1024 * 1024;

    // A message attached to a message attached to ... is converted recursively; a crafted chain deeper than this is refused rather
    // than allowed to exhaust the stack, which no handler can catch (T-5-27). Real mail forwards rarely nest more than a few levels.
    public const int MaxNestingDepth = 8;

    // The domain of a generated Message-Id. MimeKit's default is this machine's host name, which must not leak into a copy the
    // USER may forward (research Pitfall 12, T-5-28). ".invalid" is reserved and can never be a real domain (RFC 2606).
    private const string GeneratedIdDomain = "todo2026.invalid";

    private const string CannotConvert = "The message format cannot be converted.";
    private const string TooLarge = "The email is larger than 100 MB.";
    private const string NotAnEmail = "The message is not an email (it may be an appointment, a contact, a task or a note).";
    private const string Secured = "The email is encrypted or digitally signed; its copy could not keep that protection.";
    private const string TooDeep = "The email contains too many messages nested inside each other.";

    // The Outlook item types that are plain emails, including the delivery and read reports Outlook files with them. Everything
    // else is refused: appointments, contacts, tasks and notes are not emails; encrypted and signed (S/MIME) messages would lose
    // their protection in a rebuilt copy; a stub of an archived message (EmailBmaStub) and a template carry no real message;
    // Unknown is a form the reader cannot name, so its content cannot be trusted to be an email.
    private static readonly HashSet<MessageType> EmailTypes =
    [
        MessageType.Email,
        MessageType.EmailNonDeliveryReport,
        MessageType.EmailDeliveryReport,
        MessageType.EmailDelayedDeliveryReport,
        MessageType.EmailReadReceipt,
        MessageType.EmailNonReadReceipt,
        MessageType.EmailSms,
    ];

    // Outlook writes RTF bodies in Windows code pages (Windows-1252 and others). .NET has none of them until this provider is
    // registered, and MsgReader's RTF reader then fails its type initializer for the rest of the process (research Pitfall 1:
    // 11 of 12 real Outlook messages failed without it). RtfPipe needs the same code pages. The provider is part of the shared
    // framework.
    static MsgEmailConverter() => Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

    public string ReadSubject(byte[] message, EmailFormat format)
    {
        ArgumentNullException.ThrowIfNull(message);
        CheckSize(message);
        return Guarded(() =>
        {
            if (format == EmailFormat.Eml)
            {
                return LoadEml(message).Subject ?? "";
            }

            using var msg = OpenEmail(message);
            return msg.Subject ?? "";
        });
    }

    public byte[] ToEml(byte[] message, EmailFormat format)
    {
        ArgumentNullException.ThrowIfNull(message);
        CheckSize(message);

        // A dropped .eml already is the standard format: the copy is the original, byte for byte.
        if (format == EmailFormat.Eml)
        {
            return message;
        }

        return Guarded(() =>
        {
            using var msg = OpenEmail(message);
            var mime = Build(msg, depth: 0);
            using var output = new MemoryStream();
            mime.WriteTo(output);
            return output.ToArray();
        });
    }

    // One sender or recipient of the copy (code review WR-04). MsgReader falls back to PR_*EMAIL_ADDRESS when no SMTP address is
    // stored, and for an Exchange address that is the legacy DN (/O=.../CN=...); a draft recipient that was never resolved is plain
    // text ("john doe"). Neither is an internet address: MimeKit refuses most of them (which failed the whole conversion) and would
    // write the others as an address without a domain. So only an address of the form local@domain is kept, with its display
    // name; null otherwise, never a made-up address.
    public static MailboxAddress? MailboxOf(string? name, string? email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return null;
        }

        try
        {
            var mailbox = new MailboxAddress(name?.Trim() ?? "", email.Trim());
            return mailbox.Address.IndexOf('@', StringComparison.Ordinal) is > 0 and var at && at < mailbox.Address.Length - 1
                ? mailbox
                : null;
        }
        catch (ParseException)
        {
            return null;
        }
    }

    // A recipient of the copy (WR-04): its mailbox when the address is an internet address; else, so the copy still names who it
    // went to, an empty group with the display name ("Wilson, Chris": ;), the RFC 5322 form of a name without an address; nothing
    // when there is no display name either. The sender has no such fallback: From cannot hold a group, so a sender without an
    // internet address leaves the copy without a From, as before.
    public static InternetAddress? RecipientOf(string? name, string? email)
    {
        if (MailboxOf(name, email) is { } mailbox)
        {
            return mailbox;
        }

        return string.IsNullOrWhiteSpace(name) ? null : new GroupAddress(name.Trim());
    }

    // The HTML body of the copy. Outlook keeps the body in up to three forms: HTML (MsgReader also unwraps HTML encapsulated in
    // RTF), plain text, and RTF. A message written in Outlook's RTF editor can carry only RTF; then RtfPipe turns it into HTML so
    // the formatting survives. When plain text exists the text is used as is: RtfPipe's rendering of complex RTF may differ from
    // Word's, and the text is what Outlook itself offers as the plain alternative.
    public static string? BodyHtmlOf(string? html, string? text, string? rtf)
    {
        if (!string.IsNullOrWhiteSpace(html))
        {
            return html;
        }

        if (string.IsNullOrWhiteSpace(text) && !string.IsNullOrWhiteSpace(rtf))
        {
            return RtfPipe.Rtf.ToHtml(rtf);
        }

        return null;
    }

    private static void CheckSize(byte[] message)
    {
        if (message.LongLength > MaxEmailBytes)
        {
            throw new EmailNotConvertibleException(TooLarge);
        }
    }

    // Any failure of the reader or the writer is flow 5a, never a crash: the bytes come from another application and may be
    // anything (T-5-27). The conversion has no side effect, so nothing partial is left behind.
    private static T Guarded<T>(Func<T> convert)
    {
        try
        {
            return convert();
        }
        catch (EmailNotConvertibleException)
        {
            throw;
        }
#pragma warning disable CA1031 // Every reader or writer failure is the plain cause of flow 5a.
        catch (Exception)
#pragma warning restore CA1031
        {
            throw new EmailNotConvertibleException(CannotConvert);
        }
    }

    private static MimeMessage LoadEml(byte[] message)
    {
        using var stream = new MemoryStream(message, writable: false);
        return MimeMessage.Load(stream);
    }

    private static Storage.Message OpenEmail(byte[] message)
    {
        var msg = new Storage.Message(new MemoryStream(message, writable: false), FileAccess.Read, leaveStreamOpen: false);
        try
        {
            CheckIsPlainEmail(msg);
            return msg;
        }
        catch
        {
            msg.Dispose();
            throw;
        }
    }

    private static void CheckIsPlainEmail(Storage.Message msg)
    {
        if (IsSecured(msg))
        {
            throw new EmailNotConvertibleException(Secured);
        }

        if (!EmailTypes.Contains(msg.Type))
        {
            throw new EmailNotConvertibleException(NotAnEmail);
        }
    }

    // D-30, Phase 5 COVERAGE "msg:message-ids": the headers that tie a message to its conversation are kept like the Message-Id.
    // Public only so that a test can reach it without a message that carries them (no sample .msg of the pinned fixtures does).
    // Ids may come with or without angle brackets and are written bare (MimeKit adds the brackets); the stored order is kept.
    // Blank values set no header. MimeKit holds one In-Reply-To id, so the first one is kept (a reply answers one message). An
    // id that is not a plain message id is dropped rather than failing the conversion: the values come from a foreign message.
    public static void CopyThreadHeaders(MimeMessage mime, string? inReplyTo, string? references)
    {
        ArgumentNullException.ThrowIfNull(mime);

        if (IdsOf(inReplyTo).FirstOrDefault() is { } replyTo)
        {
            try
            {
                mime.InReplyTo = replyTo;
            }
            catch (ArgumentException)
            {
                // MimeKit refused the id as malformed: the copy simply has no In-Reply-To.
            }
        }

        foreach (var id in IdsOf(references))
        {
            mime.References.Add(id);
        }
    }

    private static IEnumerable<string> IdsOf(string? text) =>
        (text ?? "")
            .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
            .Select(token => token.TrimStart('<').TrimEnd('>'))
            .Where(IsPlainMessageId);

    // A message id on one line without brackets, blanks or control and non-ASCII characters.
    private static bool IsPlainMessageId(string id) =>
        id.Length > 0 && id.All(c => c is > ' ' and < (char)0x7f && c is not ('<' or '>'));

    private static bool IsPlainEmail(Storage.Message msg) => !IsSecured(msg) && EmailTypes.Contains(msg.Type);

    private static bool IsSecured(Storage.Message msg) =>
        msg.IsEncrypted || msg.Type is MessageType.EmailEncryptedAndMaybeSigned or MessageType.EmailEncryptedAndMaybeSignedDelivery
            or MessageType.EmailEncryptedAndMaybeSignedNonDelivery or MessageType.EmailClearSigned
            or MessageType.EmailClearSignedDelivery or MessageType.EmailClearSignedNonDelivery
            or MessageType.EmailClearSignedReadReceipt;

    private static MimeMessage Build(Storage.Message msg, int depth)
    {
        var mime = new MimeMessage { Subject = msg.Subject ?? "" };

        // A sent item has only SentOn; a received one has both, and the Date header of the original mail is the sending time.
        if ((msg.SentOn ?? msg.ReceivedOn) is { } date)
        {
            mime.Date = date;
        }

        // A draft or a message from some Exchange setups has no SMTP sender address (none, or an Exchange DN); the copy then has no
        // From rather than a made-up one (WR-04).
        if (msg.Sender is { } sender && MailboxOf(sender.DisplayName, sender.Email) is { } from)
        {
            mime.From.Add(from);
        }

        foreach (var recipient in msg.Recipients)
        {
            var list = recipient.Type switch
            {
                RecipientType.Cc => mime.Cc,
                RecipientType.Bcc => mime.Bcc,
                _ => mime.To,
            };
            if (RecipientOf(recipient.DisplayName, recipient.Email) is { } address)
            {
                list.Add(address);
            }
        }

        // Outlook keeps the transport Message-Id as "<id>"; MimeKit wants the bare id and adds the brackets itself. A message that
        // never went through a mail server (a draft, a message saved before sending) has none, and gets one in the reserved domain.
        var id = msg.Id?.Trim().TrimStart('<').TrimEnd('>');
        mime.MessageId = string.IsNullOrWhiteSpace(id) ? MimeUtils.GenerateMessageId(GeneratedIdDomain) : id;

        // The conversation headers exist only on a message that went through a mail server (Headers is null otherwise).
        if (msg.Headers is { } headers)
        {
            CopyThreadHeaders(mime, string.Join(' ', headers.InReplyTo ?? []), string.Join(' ', headers.References ?? []));
        }

        var html = BodyHtmlOf(msg.BodyHtml, msg.BodyText, msg.BodyRtf);
        var body = new BodyBuilder { TextBody = msg.BodyText, HtmlBody = html };

        foreach (var item in msg.Attachments)
        {
            switch (item)
            {
                // An attachment can be a reference to a file elsewhere (on the sender's disk or a share) instead of content: it is
                // skipped, never resolved, so a dropped message can never make this application read a path it names (T-5-28).
                case Storage.Attachment { IsExternalReference: false, Data: { } data } attachment:
                    AddAttachment(body, attachment, data, hasHtml: html is not null);
                    break;
                case Storage.Message nested:
                    body.Attachments.Add(NestedEntity(nested, depth + 1));
                    break;
            }
        }

        mime.Body = body.ToMessageBody();
        return mime;
    }

    private static void AddAttachment(BodyBuilder body, Storage.Attachment attachment, byte[] data, bool hasHtml)
    {
        var name = string.IsNullOrWhiteSpace(attachment.FileName) ? "attachment" : attachment.FileName;
        if (!ContentType.TryParse(attachment.MimeType ?? "", out var type))
        {
            type = new ContentType("application", "octet-stream");
        }

        // An image shown inside the HTML body is referenced there as "cid:<Content-Id>": it stays a linked resource with the same
        // Content-Id, so the copy shows it in place. The Content-Id is set explicitly, because MimeKit's generated one would carry
        // this machine's host name.
        if (attachment.IsInline && hasHtml && !string.IsNullOrWhiteSpace(attachment.ContentId))
        {
            var resource = body.LinkedResources.Add(name, data, type);
            resource.ContentId = attachment.ContentId;
            return;
        }

        body.Attachments.Add(name, data, type);
    }

    private static MimeEntity NestedEntity(Storage.Message nested, int depth)
    {
        if (depth > MaxNestingDepth)
        {
            throw new EmailNotConvertibleException(TooDeep);
        }

        // An attached email becomes an attached message (message/rfc822), as mail programs show a forwarded message.
        if (IsPlainEmail(nested))
        {
            return new MessagePart
            {
                Message = Build(nested, depth),
                ContentDisposition = new ContentDisposition(ContentDisposition.Attachment),
            };
        }

        // Any other attached Outlook item (a contact, a meeting, a signed message) has no faithful RFC 822 form: it stays an
        // Outlook file inside the copy, so nothing of the message is lost and Outlook can still open it.
        using var output = new MemoryStream();
        nested.Save(output);
        return new MimePart("application", "vnd.ms-outlook")
        {
            Content = new MimeContent(new MemoryStream(output.ToArray(), writable: false)),
            ContentDisposition = new ContentDisposition(ContentDisposition.Attachment),
            ContentTransferEncoding = ContentEncoding.Base64,
            FileName = OutlookFileName(nested.Subject),
        };
    }

    // "<subject>.msg" with the characters a Windows file name cannot hold replaced, as Outlook names a saved item.
    private static string OutlookFileName(string? subject)
    {
        var name = string.IsNullOrWhiteSpace(subject) ? "item" : subject.Trim();
        foreach (var invalid in Path.GetInvalidFileNameChars())
        {
            name = name.Replace(invalid, '_');
        }

        return (name.Length > 100 ? name[..100] : name) + ".msg";
    }
}
