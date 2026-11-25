using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;

namespace Todo2026.Tests.Support;

// Creates a directory junction (a mount-point reparse point) for the containment tests of the opener (T-5-12). It is written
// with FSCTL_SET_REPARSE_POINT instead of "cmd /c mklink /J" so that no test starts a process. A junction needs no elevation and
// no developer mode. Returns false when the file system refuses it; the caller then reports the test Inconclusive.
internal static class Junction
{
    private const uint GenericWrite = 0x40000000;
    private const uint OpenExisting = 3;
    private const uint FileFlagBackupSemantics = 0x02000000;
    private const uint FileFlagOpenReparsePoint = 0x00200000;
    private const uint FsctlSetReparsePoint = 0x000900A4;
    private const uint ReparseTagMountPoint = 0xA0000003;
    private const int HeaderLength = 8;
    private const int MountPointHeaderLength = 8;

    public static bool TryCreate(string linkPath, string targetFolder)
    {
        Directory.CreateDirectory(linkPath);
        var created = false;
        try
        {
            using var handle = CreateFileW(
                linkPath, GenericWrite, 0, IntPtr.Zero, OpenExisting, FileFlagBackupSemantics | FileFlagOpenReparsePoint, IntPtr.Zero);
            if (handle.IsInvalid)
            {
                return false;
            }

            var target = Path.GetFullPath(targetFolder).TrimEnd('\\');
            var substitute = Encoding.Unicode.GetBytes(@"\??\" + target);
            var print = Encoding.Unicode.GetBytes(target);
            var pathBufferLength = substitute.Length + 2 + print.Length + 2;
            var dataLength = MountPointHeaderLength + pathBufferLength;
            var buffer = new byte[HeaderLength + dataLength];
            BitConverter.TryWriteBytes(buffer.AsSpan(0), ReparseTagMountPoint);
            BitConverter.TryWriteBytes(buffer.AsSpan(4), (ushort)dataLength);
            BitConverter.TryWriteBytes(buffer.AsSpan(8), (ushort)0);
            BitConverter.TryWriteBytes(buffer.AsSpan(10), (ushort)substitute.Length);
            BitConverter.TryWriteBytes(buffer.AsSpan(12), (ushort)(substitute.Length + 2));
            BitConverter.TryWriteBytes(buffer.AsSpan(14), (ushort)print.Length);
            substitute.CopyTo(buffer, 16);
            print.CopyTo(buffer, 16 + substitute.Length + 2);

            created = DeviceIoControl(handle, FsctlSetReparsePoint, buffer, (uint)buffer.Length, IntPtr.Zero, 0, out _, IntPtr.Zero);
            return created;
        }
        finally
        {
            if (!created)
            {
                Directory.Delete(linkPath);
            }
        }
    }

    // Removes the junction itself, never the folder it points to.
    public static void Remove(string linkPath)
    {
        if (Directory.Exists(linkPath))
        {
            Directory.Delete(linkPath);
        }
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern SafeFileHandle CreateFileW(
        string fileName, uint desiredAccess, uint shareMode, IntPtr securityAttributes, uint creationDisposition, uint flagsAndAttributes,
        IntPtr templateFile);

    [DllImport("kernel32.dll", ExactSpelling = true, SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DeviceIoControl(
        SafeFileHandle device, uint ioControlCode, byte[] inBuffer, uint inBufferSize, IntPtr outBuffer, uint outBufferSize,
        out uint bytesReturned, IntPtr overlapped);
}
