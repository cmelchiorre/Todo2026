using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace Todo2026.App.Services.Links;

// The real location of an existing file or folder, after every junction, symbolic link and mount point on the way (T-5-12).
//
// Why Path.GetFullPath is not enough (research Pattern 5, verified): it only normalises the text. With Files\2026\junc a
// junction to a folder outside the Data Path, Files\2026\junc\x.txt passes the "inside Files\" prefix test and File.Exists is
// true, but the file lives elsewhere. GetFinalPathNameByHandle on an open handle returns where it really is. The handle is
// opened with no access rights (only its name is read) and with backup semantics, so folders open too.
internal static class FinalPath
{
    private const uint ShareAll = 0x1 | 0x2 | 0x4; // FILE_SHARE_READ | FILE_SHARE_WRITE | FILE_SHARE_DELETE
    private const uint OpenExisting = 3;
    private const uint FileFlagBackupSemantics = 0x02000000;
    private const uint FileNameNormalizedVolumeNameDos = 0;
    private const int InitialLength = 512;
    private const string ExtendedPrefix = @"\\?\";
    private const string ExtendedUncPrefix = @"\\?\UNC\";

    // False when the path cannot be opened or its name cannot be read; the caller then treats it as not contained (fail closed).
    public static bool TryGet(string path, out string finalPath)
    {
        finalPath = "";
        try
        {
            using var handle = CreateFileW(path, 0, ShareAll, IntPtr.Zero, OpenExisting, FileFlagBackupSemantics, IntPtr.Zero);
            if (handle.IsInvalid)
            {
                return false;
            }

            var buffer = new char[InitialLength];
            var length = GetFinalPathNameByHandleW(handle, buffer, (uint)buffer.Length, FileNameNormalizedVolumeNameDos);
            if (length >= buffer.Length)
            {
                // Too small: the result is the length needed, terminating NUL included. Grow once.
                buffer = new char[length + 1];
                length = GetFinalPathNameByHandleW(handle, buffer, (uint)buffer.Length, FileNameNormalizedVolumeNameDos);
            }

            if (length == 0 || length >= buffer.Length)
            {
                return false;
            }

            finalPath = WithoutExtendedPrefix(new string(buffer, 0, (int)length));
            return true;
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            return false;
        }
    }

    // \\?\C:\x becomes C:\x and \\?\UNC\server\share\x becomes \\server\share\x.
    private static string WithoutExtendedPrefix(string path)
    {
        if (path.StartsWith(ExtendedUncPrefix, StringComparison.OrdinalIgnoreCase))
        {
            return @"\\" + path[ExtendedUncPrefix.Length..];
        }

        return path.StartsWith(ExtendedPrefix, StringComparison.Ordinal) ? path[ExtendedPrefix.Length..] : path;
    }

    // kernel32 declarations (CA1401: private; CA1838: a char[] buffer, never a StringBuilder; D-26).
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern SafeFileHandle CreateFileW(
        string fileName,
        uint desiredAccess,
        uint shareMode,
        IntPtr securityAttributes,
        uint creationDisposition,
        uint flagsAndAttributes,
        IntPtr templateFile);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern uint GetFinalPathNameByHandleW(SafeFileHandle file, [Out] char[] filePath, uint length, uint flags);
}
