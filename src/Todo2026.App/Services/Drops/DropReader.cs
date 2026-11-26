using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using Todo2026.Core.Links;

namespace Todo2026.App.Services.Drops;

// Reads a drop on the Links control (Add LINK to ITEM (Drag and Drop); ITEM-12, INTEG-02, D-09). Concrete and static: there is
// one implementation (architectural-decisions 1.3, no premature interface). The rules, in this order:
//   (a) the standard Windows file drop (FileDrop, a string[] of full paths): exactly one path is a file or folder (INTEG-02);
//   (b) the browser URL formats UniformResourceLocatorW (UTF-16), text/x-moz-url (UTF-16, "url\ntitle") and
//       UniformResourceLocator (system ANSI code page); the address must be an http, https or mailto address (entity-model 2.3);
//   (c) text that is, as a whole, one http or https address of at most 2048 characters;
//   (d) anything else the drag carries in a known format (other text, a virtual file such as a dragged mail) is refused.
// The page title only ever comes from the drag data (the second line of text/x-moz-url, or the name of a single .url virtual file);
// no network request is ever made (D-09, T-5-20). Read and Inspect never throw: a data object comes from another process and may
// hold anything, so every failure is a refusal (T-5-21). Plan 05-13 adds the email rule in front of (d).
public static class DropReader
{
    public const string UrlUnicodeFormat = "UniformResourceLocatorW";
    public const string MozillaUrlFormat = "text/x-moz-url";
    public const string UrlAnsiFormat = "UniformResourceLocator";
    public const string GroupDescriptorFormat = "FileGroupDescriptorW";

    // A text address longer than this is not a link someone drags (T-5-21).
    public const int MaxTextUrlLength = 2048;

    // FILEGROUPDESCRIPTORW: UINT cItems, then cItems FILEDESCRIPTORW of 592 bytes, the WCHAR[260] cFileName at offset 72
    // (research Pattern 2).
    private const int DescriptorSize = 592;
    private const int DescriptorNameOffset = 72;
    private const int DescriptorNameBytes = 520;

    // The URL formats are small; a larger stream is refused rather than read (T-5-21).
    private const int MaxFormatBytes = 64 * 1024;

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

    // Null when the drag has none of the known formats.
    private static DropResult? Examine(IDataObject data, bool touchDisk) =>
        ReadFileDrop(data, touchDisk)
        ?? ReadUrlFormats(data)
        ?? ReadText(data)
        ?? (Has(data, GroupDescriptorFormat) ? new DropResult.Rejected(DropRejection.Unsupported) : null);

    // (a) INTEG-02: the standard Windows file drop (CF_HDROP) is a string[] of full paths from Explorer and any other file source
    // (research Pattern 4). Exactly one path is accepted; it must be a complete local path the opener can open (a relative or
    // device path from a foreign source is refused). The folder check is the only disk access, and only at the drop.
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

        return new DropResult.LocalItem(full, touchDisk && Directory.Exists(full));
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
