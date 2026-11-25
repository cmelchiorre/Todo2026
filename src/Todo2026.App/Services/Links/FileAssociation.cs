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

// The Windows answer: AssocQueryString for the executable of the default verb (research Pattern 5, verified on the development
// machine). ASSOCF_INIT_IGNOREUNKNOWN is essential: without it an unknown extension reports OpenWith.exe as its "executable".
// No association is HRESULT 0x80070483 (HRESULT_FROM_WIN32(ERROR_NO_ASSOCIATION)); every result other than S_OK with a
// non-empty answer, and every exception, means "no application".
public sealed class ShellFileAssociation : IFileAssociation
{
    private const int BufferLength = 1024;

    public bool HasHandler(string extensionOrProtocol)
    {
        if (string.IsNullOrWhiteSpace(extensionOrProtocol))
        {
            return false;
        }

        try
        {
            var buffer = new char[BufferLength];
            uint length = BufferLength;
            var result = AssocNativeMethods.AssocQueryString(
                AssocNativeMethods.AssocfNoTruncate | AssocNativeMethods.AssocfInitIgnoreUnknown,
                AssocNativeMethods.AssocStrExecutable,
                extensionOrProtocol,
                null,
                buffer,
                ref length);
            return result == AssocNativeMethods.SOk && length > 1 && buffer[0] != '\0';
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            return false; // a missing entry point or any marshalling failure: fail closed (D-17)
        }
    }
}

// shlwapi declarations (CA1401: not public; CA1838: a char[] buffer, never a StringBuilder; D-26).
internal static class AssocNativeMethods
{
    public const uint AssocfNoTruncate = 0x00000020;
    public const uint AssocfInitIgnoreUnknown = 0x00000400;
    public const int AssocStrExecutable = 2;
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
