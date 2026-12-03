using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace Todo2026.Tests.Support;

// Holds a folder open without any sharing, so that listing it fails with a sharing violation until the handle is disposed. No
// permission or attribute is changed.
internal static class HoldExclusively
{
    private const uint GenericRead = 0x80000000;
    private const uint OpenExisting = 3;
    private const uint FileFlagBackupSemantics = 0x02000000;

    public static SafeFileHandle Folder(string path)
    {
        var handle = CreateFileW(path, GenericRead, 0, IntPtr.Zero, OpenExisting, FileFlagBackupSemantics, IntPtr.Zero);
        Assert.IsFalse(handle.IsInvalid, "the folder could not be held: " + path);
        return handle;
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern SafeFileHandle CreateFileW(
        string fileName, uint desiredAccess, uint shareMode, IntPtr securityAttributes, uint creationDisposition, uint flagsAndAttributes,
        IntPtr templateFile);
}
