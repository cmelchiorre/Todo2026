using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using Todo2026.App.Services.Email;
using Todo2026.App.Services.Links;
using Todo2026.Core.Links;
using ComTypes = System.Runtime.InteropServices.ComTypes;

namespace Todo2026.App.Services.Drops;

// Reads a drop on the Links control (Add LINK to ITEM (Drag and Drop); ITEM-12, ITEM-13, INTEG-02, D-09, D-21). Concrete and
// static: there is one implementation (architectural-decisions 1.3, no premature interface). The rules, in this order; the first
// that matches wins:
//   (1) a dragged email: a virtual file group (FileGroupDescriptorW) whose single entry is a .msg or .eml file with FileContents,
//       read in memory (classic Outlook drags a mail this way, research Pattern 1). A group entry with any other name (a browser's
//       "<page>.url" internet shortcut) is not an email and falls through to the URL rules (research Pitfall 3). Several mails are
//       refused before any FileContents is read;
//   (2) the standard Windows file drop (FileDrop, a string[] of full paths): exactly one path is a file or folder (INTEG-02). An
//       .eml or .msg file inside a temporary folder of a mail client is an email instead (D-21, WR-05, see IsTemporaryMail);
//   (3) the browser URL formats UniformResourceLocatorW (UTF-16), text/x-moz-url (UTF-16, "url\ntitle") and
//       UniformResourceLocator (system ANSI code page); the address must be an http, https or mailto address (entity-model 2.3);
//       then text that is, as a whole, one http or https address of at most 2048 characters;
//   (4) anything else the drag carries in a known format is refused: a mail that offered no readable FileContents, and the new
//       Outlook's "Chromium Web Custom MIME Data Format" alone (metadata about a mail, never the mail itself, research Pattern 1),
//       as an unreadable email (flow 5a); other text or virtual files with the D-09 notice.
// The page title only ever comes from the drag data (the second line of text/x-moz-url, or the name of a single .url virtual file);
// no network request is ever made (D-09, T-5-20). Read and Inspect never throw: a data object comes from another process and may
// hold anything, so every failure is a refusal (T-5-21).
public static class DropReader
{
    public const string UrlUnicodeFormat = "UniformResourceLocatorW";
    public const string MozillaUrlFormat = "text/x-moz-url";
    public const string UrlAnsiFormat = "UniformResourceLocator";
    public const string GroupDescriptorFormat = "FileGroupDescriptorW";
    public const string FileContentsFormat = "FileContents";

    // What the new Outlook (WebView2) is reported to put on a mail drag: a JSON description of the mail, not the mail (research
    // Pattern 1, D-21). Alone it is a mail that cannot be read, so the drop ends in flow 5a, never in a crash.
    public const string ChromiumCustomFormat = "Chromium Web Custom MIME Data Format";

    // A text address longer than this is not a link someone drags (T-5-21).
    public const int MaxTextUrlLength = 2048;

    // FILEGROUPDESCRIPTORW: UINT cItems, then cItems FILEDESCRIPTORW of 592 bytes, the WCHAR[260] cFileName at offset 72
    // (research Pattern 2).
    private const int DescriptorSize = 592;
    private const int DescriptorNameOffset = 72;
    private const int DescriptorNameBytes = 520;

    // The size fields of a FILEDESCRIPTORW, valid when dwFlags (offset 0) has FD_FILESIZE: nFileSizeHigh at offset 64 and
    // nFileSizeLow at offset 68 (D-30, Phase 5 IN-02).
    private const uint FdFileSize = 0x40;
    private const int DescriptorSizeHighOffset = 64;
    private const int DescriptorSizeLowOffset = 68;

    // The URL formats are small; a larger stream is refused rather than read (T-5-21).
    private const int MaxFormatBytes = 64 * 1024;

    // A dragged message larger than this is refused (flow 5a) before it is copied out of the drag source (T-5-35).
    public const long MaxEmailBytes = MsgEmailConverter.MaxEmailBytes;

    // The media a FileContents is asked for, in this order: classic Outlook renders a mail as a storage (the .msg compound file);
    // other mail clients hand over a stream or a memory block with an RFC 822 message (research Pattern 2).
    private static readonly int[] ContentTymeds = [OleInterop.TymedIStorage, OleInterop.TymedIStream, OleInterop.TymedHGlobal];

    // The id of the registered clipboard format FileContents, as FORMATETC carries it (a short, research Pitfall 4).
    private static readonly short FileContentsId = OleInterop.ClipboardFormatId(FileContentsFormat);

    // The system ANSI code page (GetACP). Encoding.Default is UTF-8 on .NET, so it would misread UniformResourceLocator; the
    // Windows code pages need the CodePagesEncodingProvider, registered once here (it is part of the shared framework).
    private static readonly Encoding Ansi = CreateAnsi();

    // The drop itself. Called synchronously inside Drop: the OLE data object is valid only while Drop runs (INTEG-02).
    public static DropResult Read(IDataObject data)
    {
        ArgumentNullException.ThrowIfNull(data);
        try
        {
            return Examine(data, touchDisk: true) ?? new DropResult.Rejected(DropRejection.Unsupported);
        }
#pragma warning disable CA1031 // Any failure of a foreign data object is a refused drop, never a crash (T-5-21).
        catch (Exception)
#pragma warning restore CA1031
        {
            return new DropResult.Rejected(DropRejection.Unsupported);
        }
    }

    // The drag feedback (D-10, D-18), by the same rules as Read without touching the disk: Acceptable for what Read would accept,
    // Rejectable for a recognisable drag that Read would refuse, Nothing for data with none of the known formats.
    public static DropCheck Inspect(IDataObject data)
    {
        ArgumentNullException.ThrowIfNull(data);
        try
        {
            return Examine(data, touchDisk: false) switch
            {
                null => DropCheck.Nothing,
                DropResult.Rejected => DropCheck.Rejectable,
                _ => DropCheck.Acceptable,
            };
        }
#pragma warning disable CA1031 // Unreadable data is no drop at all.
        catch (Exception)
#pragma warning restore CA1031
        {
            return DropCheck.Nothing;
        }
    }

    // The file names of the virtual files a drag carries (FileGroupDescriptorW), in order; empty when there is no descriptor or it
    // is malformed (a count that does not fit the stream). Never throws. Plan 05-13 uses it for dragged emails.
    public static IReadOnlyList<string> VirtualFileNames(IDataObject data)
    {
        ArgumentNullException.ThrowIfNull(data);
        var bytes = FormatBytes(data, GroupDescriptorFormat);
        if (bytes is null || bytes.Length < 4)
        {
            return [];
        }

        var count = BitConverter.ToUInt32(bytes, 0);
        if (count == 0 || 4L + (DescriptorSize * (long)count) > bytes.Length)
        {
            return [];
        }

        var names = new List<string>((int)count);
        for (var i = 0; i < count; i++)
        {
            var start = 4 + (DescriptorSize * i) + DescriptorNameOffset;
            names.Add(UntilNul(Encoding.Unicode.GetString(bytes, start, DescriptorNameBytes)));
        }

        return names;
    }

    // The size the descriptor of the first virtual file declares (FD_FILESIZE), or null when it declares none or the descriptor is
    // malformed. The message of a memory block ends there, whatever the block holds after it (D-30, Phase 5 IN-02).
    private static long? DeclaredSize(IDataObject data)
    {
        var bytes = FormatBytes(data, GroupDescriptorFormat);
        if (bytes is null || bytes.Length < 4 + DescriptorSize)
        {
            return null;
        }

        if ((BitConverter.ToUInt32(bytes, 4) & FdFileSize) == 0)
        {
            return null;
        }

        var high = BitConverter.ToUInt32(bytes, 4 + DescriptorSizeHighOffset);
        var low = BitConverter.ToUInt32(bytes, 4 + DescriptorSizeLowOffset);
        var size = ((long)high << 32) | low;
        return size > 0 ? size : null; // a declared zero is a source that does not know the length, never an empty message
    }

    // Null when the drag has none of the known formats. touchDisk is false for the drag feedback (Inspect): then nothing is read
    // from the disk and no FileContents is requested; an email the drop would read is reported by an empty placeholder.
    private static DropResult? Examine(IDataObject data, bool touchDisk)
    {
        var mail = SingleMailName(data, out var several);
        if (several)
        {
            return new DropResult.Rejected(DropRejection.NotSingle); // before any FileContents request (research Pattern 2)
        }

        return (mail is not null ? ReadVirtualMail(data, mail, touchDisk) : null)
            ?? ReadFileDrop(data, touchDisk)
            ?? ReadUrlFormats(data)
            ?? ReadText(data)
            ?? Refusal(data, mail);
    }

    // (4) What is left: a mail that gave nothing readable, the new Outlook's description of a mail, or another virtual file.
    private static DropResult.Rejected? Refusal(IDataObject data, string? mail)
    {
        if (mail is not null || Has(data, ChromiumCustomFormat))
        {
            return new DropResult.Rejected(DropRejection.EmailUnreadable);
        }

        return Has(data, GroupDescriptorFormat) ? new DropResult.Rejected(DropRejection.Unsupported) : null;
    }

    // (1) The name of the one dragged mail of a virtual file group, or null when the group is absent or is not a mail (a ".url"
    // internet shortcut of a browser link drag, Pitfall 3). Several entries of which one is a mail is a multiple mail drop.
    private static string? SingleMailName(IDataObject data, out bool several)
    {
        var names = VirtualFileNames(data);
        several = names.Count > 1 && names.Any(name => MailFormatOf(name) is not null);
        return names.Count == 1 && MailFormatOf(names[0]) is not null ? names[0] : null;
    }

    // Msg for a .msg name, Eml for a .eml name (any case), otherwise null.
    private static EmailFormat? MailFormatOf(string name)
    {
        if (name.EndsWith(".msg", StringComparison.OrdinalIgnoreCase))
        {
            return EmailFormat.Msg;
        }

        return name.EndsWith(".eml", StringComparison.OrdinalIgnoreCase) ? EmailFormat.Eml : null;
    }

    // (1) The FileContents of entry 0, through the COM view of the data object: WPF's own GetData knows no lindex, and Outlook
    // renders FileContents per lindex. Null when the source offers no FileContents (the rules below then decide; a lone mail entry
    // ends as unreadable in Refusal). The drag feedback only asks whether it is offered (QueryGetData), never for the content: a
    // read would make Outlook render the mail on every DragOver (research Pattern 2).
    private static DropResult? ReadVirtualMail(IDataObject data, string name, bool touchDisk)
    {
        if (data is not ComTypes.IDataObject source || FileContentsId == 0)
        {
            return null;
        }

        var format = MailFormatOf(name)!.Value;
        var offered = false;
        foreach (var tymed in ContentTymeds)
        {
            var request = ContentsRequest(tymed);
            if (source.QueryGetData(ref request) != 0)
            {
                continue;
            }

            offered = true;
            if (!touchDisk)
            {
                return new DropResult.Email(name, [], format);
            }

            byte[]? bytes;
            try
            {
                bytes = ReadContents(source, request, format, DeclaredSize(data));
            }
#pragma warning disable CA1031 // A medium the source cannot render or we cannot read: the next medium is tried, then flow 5a.
            catch (Exception)
#pragma warning restore CA1031
            {
                continue;
            }

            return bytes is null
                ? new DropResult.Rejected(DropRejection.TooLarge)
                : new DropResult.Email(name, bytes, format);
        }

        return offered ? new DropResult.Rejected(DropRejection.EmailUnreadable) : null;
    }

    // FORMATETC of FileContents for the first (only) virtual file in one medium.
    private static ComTypes.FORMATETC ContentsRequest(int tymed) => new()
    {
        cfFormat = FileContentsId,
        dwAspect = ComTypes.DVASPECT.DVASPECT_CONTENT,
        lindex = 0,
        ptd = IntPtr.Zero,
        tymed = (ComTypes.TYMED)tymed,
    };

    // The bytes of the medium the source rendered, or null when it is larger than the cap. Throws when the medium cannot be read
    // (Read turns that into a refusal). The medium belongs to us once GetData returned: it is released in every case. A memory
    // block is cut to the size the descriptor declares; without one the trailing NUL bytes of an .eml are removed. A .msg is a
    // compound file whose zero padding belongs to the format and whose bytes feed EmailConverter (plan 06-19), so it is cut to
    // the declared size only, never trimmed (D-30, Phase 5 IN-02).
    private static byte[]? ReadContents(ComTypes.IDataObject source, ComTypes.FORMATETC request, EmailFormat format, long? declaredSize)
    {
        source.GetData(ref request, out var medium);
        try
        {
            return (int)medium.tymed switch
            {
                OleInterop.TymedIStorage => OleInterop.StorageToBytes(medium.unionmember, MaxEmailBytes),
                OleInterop.TymedIStream => StreamBytes(medium.unionmember),
                OleInterop.TymedHGlobal => OleInterop.HGlobalToBytes(
                    medium.unionmember, MaxEmailBytes, declaredSize, trimTrailingNuls: format == EmailFormat.Eml),
                _ => throw new InvalidDataException("The drag source rendered the mail in an unexpected medium."),
            };
        }
        finally
        {
            OleInterop.Release(ref medium);
        }
    }

    private static byte[]? StreamBytes(IntPtr pointer)
    {
        var stream = (ComTypes.IStream)Marshal.GetObjectForIUnknown(pointer);
        try
        {
            return OleInterop.StreamToBytes(stream, MaxEmailBytes);
        }
        finally
        {
            Marshal.ReleaseComObject(stream);
        }
    }

    // (a) INTEG-02: the standard Windows file drop (CF_HDROP) is a string[] of full paths from Explorer and any other file source
    // (research Pattern 4). Exactly one path is accepted; it must be a complete local path the opener can open (a relative or
    // device path from a foreign source is refused). The only disk access left is the temporary-mail check of a mail file, at the
    // drop (05-13 D-21 rule); whether the path is a folder is never asked.
    private static DropResult? ReadFileDrop(IDataObject data, bool touchDisk)
    {
        if (!Has(data, DataFormats.FileDrop))
        {
            return null;
        }

        if (Get(data, DataFormats.FileDrop) is not string[] paths || paths.Length != 1)
        {
            return new DropResult.Rejected(DropRejection.NotSingle);
        }

        var path = paths[0];
        if (string.IsNullOrWhiteSpace(path) || !Path.IsPathFullyQualified(path))
        {
            return new DropResult.Rejected(DropRejection.Unsupported);
        }

        var full = Path.GetFullPath(path);
        if (TargetClassifier.Classify(full).Kind != TargetKind.LocalPath)
        {
            return new DropResult.Rejected(DropRejection.Unsupported);
        }

        // The drag feedback compares the text only (no disk access on DragOver); a mail file is acceptable either way, as an email or
        // as a plain file, so the answer cannot differ from the drop's.
        if (MailFormatOf(full) is { } format && IsTemporaryMail(full, resolve: touchDisk))
        {
            return touchDisk ? ReadMailFile(full, format) : new DropResult.Email(Path.GetFileName(full), [], format);
        }

        // No disk probe for a folder (D-30, Phase 5 IN-03, 05-SECURITY R-3): the LINK kind is decided by the text (LinkKinds), and a
        // dead network share must not freeze the UI thread at a drop.
        return new DropResult.LocalItem(full);
    }

    // D-21: a mail client that drags a message as a real file (the new Outlook, research Pitfall 13) writes it into the USER's temp
    // folder and deletes it later, so a LINK to that path would soon point at nothing. Such a file is copied into the managed
    // storage like a dragged mail, never linked in place. Every other .eml or .msg file (from Explorer, a mail archive folder) is a
    // file the USER keeps, and stays a plain file LINK as the spec says (Add LINK (Drag and Drop), Additional Information).
    //
    // The temporary folders (code review WR-05): the USER's temp folder; the per-app folders of packaged apps
    // (%LOCALAPPDATA%\Packages\<app>\..., where the new Outlook and other Store mail clients keep their virtualised temp files); and
    // classic Outlook's secure temp folder (%LOCALAPPDATA%\Microsoft\Windows\INetCache\Content.Outlook\). Path.GetFullPath already
    // expands the 8.3 short names of existing folders on .NET (verified: a mail dropped under its short path, or a TEMP in short
    // form, matches); in addition the real paths of both sides are compared (FinalPath: junctions, subst drives and redirected
    // folders followed). The plain text comparison is kept as well, and is the only one when the disk is not to be touched (the
    // drag feedback).
    private static bool IsTemporaryMail(string fullPath, bool resolve)
    {
        var candidates = resolve && FinalPath.TryGet(fullPath, out var real) ? new[] { fullPath, real } : [fullPath];
        foreach (var root in TemporaryMailRoots())
        {
            var roots = resolve && FinalPath.TryGet(root, out var realRoot) ? new[] { root, realRoot } : [root];
            if (candidates.Any(candidate => roots.Any(folder => IsInside(candidate, folder))))
            {
                return true;
            }
        }

        return false;
    }

    // WR-05: whether a full path lies in one of the temporary folders of a mail client (see IsTemporaryMail), its real path resolved
    // when it exists. Public for the tests of the folder rule.
    public static bool IsTemporaryMailLocation(string fullPath)
    {
        ArgumentException.ThrowIfNullOrEmpty(fullPath);
        return IsTemporaryMail(Path.GetFullPath(fullPath), resolve: true);
    }

    private static IEnumerable<string> TemporaryMailRoots()
    {
        yield return Path.GetFullPath(Path.GetTempPath());
        var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        if (local.Length > 0)
        {
            yield return Path.Combine(local, "Packages");
            yield return Path.Combine(local, "Microsoft", "Windows", "INetCache", "Content.Outlook");
        }
    }

    // True when path is below folder (ignoring case; a sibling with the same prefix is not inside).
    private static bool IsInside(string path, string folder)
    {
        var prefix = Path.EndsInDirectorySeparator(folder) ? folder : folder + Path.DirectorySeparatorChar;
        return path.Length > prefix.Length && path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase);
    }

    // The bytes of a temporary mail file (D-21), with the same cap as a virtual one; the original is only read, never kept.
    private static DropResult ReadMailFile(string fullPath, EmailFormat format)
    {
        try
        {
            using var file = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            if (file.Length > MaxEmailBytes)
            {
                return new DropResult.Rejected(DropRejection.TooLarge);
            }

            var bytes = new byte[file.Length];
            file.ReadExactly(bytes);

            // The name of the real file (WR-05).
            var name = FinalPath.TryGet(fullPath, out var real) ? Path.GetFileName(real) : Path.GetFileName(fullPath);
            return new DropResult.Email(name, bytes, format);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return new DropResult.Rejected(DropRejection.EmailUnreadable);
        }
    }

    // (b) The first URL format present decides; its address must be a web address of the entity model (http, https, mailto).
    private static DropResult? ReadUrlFormats(IDataObject data)
    {
        var mozilla = Has(data, MozillaUrlFormat) ? Decode(FormatBytes(data, MozillaUrlFormat), Encoding.Unicode).Split('\n') : null;
        string? text;
        if (Has(data, UrlUnicodeFormat))
        {
            text = Decode(FormatBytes(data, UrlUnicodeFormat), Encoding.Unicode);
        }
        else if (mozilla is not null)
        {
            text = mozilla[0];
        }
        else if (Has(data, UrlAnsiFormat))
        {
            text = Decode(FormatBytes(data, UrlAnsiFormat), Ansi);
        }
        else
        {
            return null;
        }

        var address = text.Trim();
        if (TargetClassifier.Classify(address).Kind != TargetKind.WebAddress)
        {
            return new DropResult.Rejected(DropRejection.Unsupported);
        }

        // The title: the second line of text/x-moz-url (also when UniformResourceLocatorW gave the address), else the .url name.
        var mozillaTitle = mozilla is { Length: > 1 } ? mozilla[1] : null;
        return new DropResult.Url(address, Blank(mozillaTitle) ?? UrlFileTitle(data));
    }

    // (c) Text is a link only when the whole trimmed text is one http or https address; any other text is refused.
    private static DropResult? ReadText(IDataObject data)
    {
        string? text = null;
        if (Has(data, DataFormats.UnicodeText))
        {
            text = Get(data, DataFormats.UnicodeText) as string;
        }
        else if (Has(data, DataFormats.Text))
        {
            text = Get(data, DataFormats.Text) as string;
        }
        else
        {
            return null;
        }

        var address = UntilNul(text ?? "").Trim();
        var classified = TargetClassifier.Classify(address);
        var isWebPage = classified.Kind == TargetKind.WebAddress && classified.Scheme is "http" or "https";
        if (!isWebPage || address.Length > MaxTextUrlLength || address.Any(char.IsWhiteSpace))
        {
            return new DropResult.Rejected(DropRejection.Unsupported);
        }

        return new DropResult.Url(address, UrlFileTitle(data));
    }

    // The name of a single .url virtual file, without the extension: browsers name the internet shortcut after the page.
    private static string? UrlFileTitle(IDataObject data)
    {
        var names = VirtualFileNames(data);
        if (names.Count != 1 || !names[0].EndsWith(".url", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        return Blank(names[0][..^".url".Length]);
    }

    private static string? Blank(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();

    // The text before the first NUL: a format's buffer may be padded after its terminator.
    private static string UntilNul(string text)
    {
        var nul = text.IndexOf('\0', StringComparison.Ordinal);
        return nul < 0 ? text : text[..nul];
    }

    private static string Decode(byte[]? bytes, Encoding encoding) =>
        bytes is null ? "" : UntilNul(encoding.GetString(bytes)).TrimEnd('\r');

    // WPF returns the URL formats and the group descriptor as a MemoryStream (research Pattern 4).
    private static byte[]? FormatBytes(IDataObject data, string format)
    {
        switch (Get(data, format))
        {
            case MemoryStream memory when memory.Length <= MaxFormatBytes:
                return memory.ToArray();

            case byte[] bytes when bytes.Length <= MaxFormatBytes:
                return bytes;

            case string text when text.Length <= MaxFormatBytes:
                return format == UrlAnsiFormat ? Ansi.GetBytes(text) : Encoding.Unicode.GetBytes(text);

            default:
                return null;
        }
    }

    private static bool Has(IDataObject data, string format)
    {
        try
        {
            return data.GetDataPresent(format, autoConvert: false);
        }
#pragma warning disable CA1031 // A format the source cannot report is a format it does not have.
        catch (Exception)
#pragma warning restore CA1031
        {
            return false;
        }
    }

    private static object? Get(IDataObject data, string format)
    {
        try
        {
            return data.GetData(format, autoConvert: false);
        }
#pragma warning disable CA1031 // A format the source cannot render reads as no data.
        catch (Exception)
#pragma warning restore CA1031
        {
            return null;
        }
    }

    private static Encoding CreateAnsi()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        try
        {
            return Encoding.GetEncoding((int)NativeMethods.GetACP());
        }
#pragma warning disable CA1031 // An unknown code page falls back to Latin-1, which decodes every ASCII URL.
        catch (Exception)
#pragma warning restore CA1031
        {
            return Encoding.Latin1;
        }
    }

    private static class NativeMethods
    {
        [DllImport("kernel32.dll", ExactSpelling = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static extern uint GetACP();
    }
}
