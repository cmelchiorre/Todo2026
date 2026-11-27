using System.Runtime.InteropServices;

namespace Todo2026.App.Services.Links;

// Is there an application for a file type or an address scheme (Open LINK 3a; D-17)? The seam exists so tests decide the
// answer: the real query depends on what is installed on the machine.
public interface IFileAssociation
{
    // ".docx", ".txt" (the extension with its dot) or "mailto" (a protocol). False when nothing is associated, and whenever the
    // question cannot be answered: the caller then launches nothing (fail closed).
    bool HasHandler(string extensionOrProtocol);
}

// The Windows answer: AssocQueryString for the default handler (research Pattern 5, verified on the development machine).
// A handler is either a classic executable of the default verb (ASSOCSTR_EXECUTABLE) or, for a default that is a packaged app
// (the new Outlook as the mailto handler, an app using DelegateExecute), its friendly name (ASSOCSTR_FRIENDLYAPPNAME): a packaged
// app has no executable, and ASSOCSTR_EXECUTABLE reports "no association" for it although the shell launches it (code review
// CR-01). ASSOCF_INIT_IGNOREUNKNOWN is essential: without it an unknown extension reports OpenWith.exe as its "executable"; with it
// an unknown type or scheme answers no association to both questions. ASSOCSTR_APPID is not used: it names a ProgId even for a
// type no application opens (.lnk). A scheme (no leading dot) is asked with ASSOCF_IS_PROTOCOL. No association is HRESULT
// 0x80070483 (HRESULT_FROM_WIN32(ERROR_NO_ASSOCIATION)); every result other than S_OK with a non-empty answer, and every
// exception, means "no application".
public sealed class ShellFileAssociation : IFileAssociation
{
    private const int BufferLength = 1024;

    // One AssocQueryString question (flags, ASSOCSTR value, extension or scheme): true for S_OK with a non-empty answer.
    private readonly Func<uint, int, string, bool> _query;

    public ShellFileAssociation()
        : this(QueryNative)
    {
    }

    // The test seam: the query decides each question; the handler rule above stays the same.
    public ShellFileAssociation(Func<uint, int, string, bool> query)
    {
        ArgumentNullException.ThrowIfNull(query);
        _query = query;
    }

    public bool HasHandler(string extensionOrProtocol)
    {
        if (string.IsNullOrWhiteSpace(extensionOrProtocol))
        {
            return false;
        }

        var flags = AssocNativeMethods.AssocfNoTruncate | AssocNativeMethods.AssocfInitIgnoreUnknown;
        if (!extensionOrProtocol.StartsWith('.'))
        {
            flags |= AssocNativeMethods.AssocfIsProtocol;
        }

        try
        {
            return _query(flags, AssocNativeMethods.AssocStrExecutable, extensionOrProtocol)
                || _query(flags, AssocNativeMethods.AssocStrFriendlyAppName, extensionOrProtocol);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            return false; // a missing entry point or any marshalling failure: fail closed (D-17)
        }
    }

    private static bool QueryNative(uint flags, int str, string extensionOrProtocol)
    {
        var buffer = new char[BufferLength];
        uint length = BufferLength;
        var result = AssocNativeMethods.AssocQueryString(flags, str, extensionOrProtocol, null, buffer, ref length);
        return result == AssocNativeMethods.SOk && length > 1 && buffer[0] != '\0';
    }
}

// shlwapi declarations (CA1401: not public; CA1838: a char[] buffer, never a StringBuilder; D-26).
internal static class AssocNativeMethods
{
    public const uint AssocfNoTruncate = 0x00000020;
    public const uint AssocfInitIgnoreUnknown = 0x00000400;
    public const uint AssocfIsProtocol = 0x00001000;
    public const int AssocStrExecutable = 2;
    public const int AssocStrFriendlyAppName = 4;
    public const int SOk = 0;

    [DllImport("shlwapi.dll", EntryPoint = "AssocQueryStringW", CharSet = CharSet.Unicode, ExactSpelling = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    public static extern int AssocQueryString(
        uint flags,
        int str,
        string assoc,
        string? extra,
        [Out] char[] output,
        ref uint length);
}
