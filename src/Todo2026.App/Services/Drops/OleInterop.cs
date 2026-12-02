using System.IO;
using System.Runtime.InteropServices;
using ComTypes = System.Runtime.InteropServices.ComTypes;

namespace Todo2026.App.Services.Drops;

// The OLE pieces needed to read a mail dragged from classic Outlook (Add LINK to ITEM (Drag and Drop); ITEM-13, D-09, D-22,
// architectural-decisions 1.3 "especially Outlook OLE interop"). Outlook does not drag a file: it drags a *virtual* file, a
// FileGroupDescriptorW naming "<subject>.msg" plus FileContents for each entry, which it renders on request. For a mail item the
// FileContents medium is an IStorage (the .msg compound file, research Pattern 1); other mail clients hand over an IStream or an
// HGLOBAL with an RFC 822 message. Everything here turns one of those media into a byte[] IN MEMORY: the storage is copied into a
// compound file that lives on an HGLOBAL (ILockBytes), never into a temporary file, so no clear-text copy of a private mail ever
// reaches the disk outside the managed folder (T-5-36).
//
// Every helper takes a byte cap and returns null when the content is larger (T-5-35): a foreign process may offer anything. The
// helpers never own the medium they are given; the caller releases it (ReleaseStgMedium) in its own finally. The COM objects
// created here are released in finally blocks, on success and failure alike (T-5-38). Internal by design (CA1401): nothing outside
// the drop reader calls into OLE.
internal static class OleInterop
{
    // TYMED values of the media a FileContents can come in (objidl.h).
    public const int TymedHGlobal = 1;
    public const int TymedIStream = 4;
    public const int TymedIStorage = 8;

    // STGM flags of the in-memory compound file the dragged storage is copied into, and of a sub-storage opened to be measured
    // (objbase.h; a child storage must be opened share-exclusive).
    private const uint StgmRead = 0x00000000;
    private const uint StgmReadWrite = 0x00000002;
    private const uint StgmShareExclusive = 0x00000010;
    private const uint StgmCreate = 0x00001000;

    // STATFLAG_NONAME: Stat does not allocate the element name (nothing to free afterwards).
    private const int StatFlagNoName = 1;

    // STREAM_SEEK_SET.
    private const int StreamSeekSet = 0;

    // STGTY_STORAGE and STGTY_STREAM: the element types of a storage tree (objidl.h).
    private const int StgTyStorage = 1;
    private const int StgTyStream = 2;

    // Bounds of the walk that measures a dragged storage before it is copied (code review WR-03). A .msg nests a few levels
    // (attachment, attached message, its attachments, ...; MsgEmailConverter.MaxNestingDepth bounds the messages) and holds a few
    // thousand elements at most: a tree deeper or larger than this is not a mail anyone drags, and is never copied.
    private const int MaxStorageDepth = 64;
    private const int MaxStorageElements = 100_000;

    private const int ReadChunkBytes = 64 * 1024;

    // The id of a registered clipboard format ("FileContents", "FileGroupDescriptorW"), or 0 when it cannot be registered.
    // FORMATETC.cfFormat is a short, and registered ids are 0xC000 and above, so they are NEGATIVE as a short: callers compare
    // (short)id == format.cfFormat; an int comparison never matches (research Pitfall 4).
    public static short ClipboardFormatId(string name) =>
        unchecked((short)NativeMethods.RegisterClipboardFormatW(name));

    // The bytes of a structured storage (an Outlook .msg) as one compound file. The source storage belongs to the drag source; its
    // whole tree (every stream and sub-storage) is copied into a new docfile whose backing store is an ILockBytes on an HGLOBAL,
    // which is the only way to get the file bytes of an IStorage without writing a file. The cap is checked BEFORE the copy (code
    // review WR-03, T-5-35): the declared sizes of every stream of the tree are summed from the storage's directory, without reading
    // any stream data, and a storage above the cap is never copied into this process. The size of the copy is then read from the
    // ILockBytes (Stat) as a backstop and checked again before the bytes are copied out into managed memory.
    public static byte[]? StorageToBytes(IntPtr storage, long maxBytes)
    {
        if (storage == IntPtr.Zero)
        {
            throw new InvalidDataException("The drag source gave no storage.");
        }

        // GetObjectForIUnknown adds a reference that ReleaseComObject drops; the medium's own reference stays with the caller.
        var source = (IStorage)Marshal.GetObjectForIUnknown(storage);
        ILockBytes? lockBytes = null;
        IStorage? copy = null;
        try
        {
            if (!new StorageMeasure(maxBytes).Fits(source, depth: 0))
            {
                return null;
            }

            // deleteOnRelease: the HGLOBAL is freed with the last reference to the ILockBytes.
            Marshal.ThrowExceptionForHR(NativeMethods.CreateILockBytesOnHGlobal(IntPtr.Zero, true, out lockBytes));
            Marshal.ThrowExceptionForHR(
                NativeMethods.StgCreateDocfileOnILockBytes(lockBytes, StgmCreate | StgmReadWrite | StgmShareExclusive, 0, out copy));
            source.CopyTo(0, IntPtr.Zero, IntPtr.Zero, copy);
            copy.Commit(0);

            lockBytes.Stat(out var stat, StatFlagNoName);
            if (stat.cbSize > maxBytes)
            {
                return null;
            }

            Marshal.ThrowExceptionForHR(NativeMethods.GetHGlobalFromILockBytes(lockBytes, out var hGlobal));

            // The HGLOBAL may be larger than the file (allocation granularity): the docfile's size is the Stat size.
            return CopyOut(hGlobal, (int)stat.cbSize);
        }
        finally
        {
            if (copy is not null)
            {
                Marshal.ReleaseComObject(copy);
            }

            if (lockBytes is not null)
            {
                Marshal.ReleaseComObject(lockBytes);
            }

            Marshal.ReleaseComObject(source);
        }
    }

    // Sums the declared sizes of the streams of a storage tree, and stops as soon as the cap or the element bound is passed. Only
    // the directory of the storage is read (EnumElements, OpenStorage), never stream data. Every enumerator and sub-storage it
    // opens is released in a finally block (T-5-38).
    private sealed class StorageMeasure(long maxBytes)
    {
        private long _total;
        private int _elements;

        // False when the tree holds more than maxBytes of stream data or more than MaxStorageElements elements. Throws when the
        // tree cannot be read or nests deeper than MaxStorageDepth: the drop reader then treats the mail as unreadable.
        public bool Fits(IStorage storage, int depth)
        {
            if (depth > MaxStorageDepth)
            {
                throw new InvalidDataException("The dragged message nests too deeply.");
            }

            storage.EnumElements(0, IntPtr.Zero, 0, out var elements);
            try
            {
                while (elements.Next(1, out var element, out var fetched) == 0 && fetched == 1)
                {
                    if (++_elements > MaxStorageElements)
                    {
                        return false;
                    }

                    if (element.type == StgTyStream)
                    {
                        if (element.cbSize < 0 || element.cbSize > maxBytes - _total)
                        {
                            return false;
                        }

                        _total += element.cbSize;
                    }
                    else if (element.type == StgTyStorage && !FitsChild(storage, element.pwcsName, depth))
                    {
                        return false;
                    }
                }

                return true;
            }
            finally
            {
                Marshal.ReleaseComObject(elements);
            }
        }

        private bool FitsChild(IStorage parent, string name, int depth)
        {
            parent.OpenStorage(name, IntPtr.Zero, StgmRead | StgmShareExclusive, IntPtr.Zero, 0, out var child);
            try
            {
                return Fits(child, depth + 1);
            }
            finally
            {
                Marshal.ReleaseComObject(child);
            }
        }
    }

    // The bytes of a stream (an RFC 822 message from another mail client). The declared size is checked first; the read itself
    // stops as soon as the cap is passed, in case a source reports a wrong size. The stream is read from its start: some sources
    // hand it over positioned at the end.
    public static byte[]? StreamToBytes(ComTypes.IStream stream, long maxBytes)
    {
        ArgumentNullException.ThrowIfNull(stream);
        stream.Stat(out var stat, StatFlagNoName);
        if (stat.cbSize > maxBytes)
        {
            return null;
        }

        try
        {
            stream.Seek(0, StreamSeekSet, IntPtr.Zero);
        }
        catch (COMException)
        {
            // A stream that cannot seek is read from where it stands.
        }

        var read = Marshal.AllocCoTaskMem(sizeof(int));
        try
        {
            using var output = new MemoryStream();
            var buffer = new byte[ReadChunkBytes];
            while (true)
            {
                Marshal.WriteInt32(read, 0);
                stream.Read(buffer, buffer.Length, read);
                var count = Marshal.ReadInt32(read);
                if (count <= 0)
                {
                    return output.ToArray();
                }

                if (output.Length + count > maxBytes)
                {
                    return null;
                }

                output.Write(buffer, 0, count);
            }
        }
        finally
        {
            Marshal.FreeCoTaskMem(read);
        }
    }

    // The bytes of a global memory block (an RFC 822 message handed over as HGLOBAL). The block can be larger than the message
    // (GlobalSize rounds up, a source can pad it), so the copy is cut to the message (D-30, Phase 5 IN-02): to `exactSize` when
    // the file descriptor declared one (FD_FILESIZE), never more than the block holds; otherwise the whole block, and only when
    // `trimTrailingNuls` is true the trailing 0x00 bytes are dropped. The cap is checked on the size to copy, before the copy.
    public static byte[]? HGlobalToBytes(IntPtr hGlobal, long maxBytes, long? exactSize = null, bool trimTrailingNuls = false)
    {
        if (hGlobal == IntPtr.Zero)
        {
            throw new InvalidDataException("The drag source gave no memory block.");
        }

        var size = (long)NativeMethods.GlobalSize(hGlobal);
        if (exactSize is { } exact)
        {
            size = Math.Min(size, Math.Max(exact, 0));
        }

        return size > maxBytes ? null : CopyOut(hGlobal, (int)size, trimTrailingNuls && exactSize is null);
    }

    // Releases a medium the drag source handed over (its storage, stream or memory), as the OLE contract asks of the receiver.
    public static void Release(ref ComTypes.STGMEDIUM medium) => NativeMethods.ReleaseStgMedium(ref medium);

    private static byte[] CopyOut(IntPtr hGlobal, int size, bool trimTrailingNuls = false)
    {
        var pointer = NativeMethods.GlobalLock(hGlobal);
        if (pointer == IntPtr.Zero)
        {
            throw new InvalidDataException("The memory block of the drag source cannot be read.");
        }

        try
        {
            // The padding is found in place, so only the message itself is copied.
            while (trimTrailingNuls && size > 0 && Marshal.ReadByte(pointer, size - 1) == 0)
            {
                size--;
            }

            var bytes = new byte[size];
            Marshal.Copy(pointer, bytes, 0, size);
            return bytes;
        }
        finally
        {
            NativeMethods.GlobalUnlock(hGlobal);
        }
    }

    // IStorage (objidl.h). The vtable order must match exactly, so every method is declared; only OpenStorage, CopyTo, Commit,
    // EnumElements and Stat are called. The ones never called take IntPtr arguments so no marshalling rule (strings as BSTR) can
    // be wrong for them; the name OpenStorage takes is an LPWSTR.
    [ComImport]
    [Guid("0000000B-0000-0000-C000-000000000046")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IStorage
    {
        void CreateStream(IntPtr name, uint mode, uint reserved1, uint reserved2, out IntPtr stream);

        void OpenStream(IntPtr name, IntPtr reserved1, uint mode, uint reserved2, out IntPtr stream);

        void CreateStorage(IntPtr name, uint mode, uint reserved1, uint reserved2, out IntPtr storage);

        void OpenStorage(
            [MarshalAs(UnmanagedType.LPWStr)] string name, IntPtr priority, uint mode, IntPtr exclude, uint reserved, out IStorage storage);

        void CopyTo(uint excludeCount, IntPtr excludeIids, IntPtr excludeNames, IStorage destination);

        void MoveElementTo(IntPtr name, IntPtr destination, IntPtr newName, uint flags);

        void Commit(uint commitFlags);

        void Revert();

        void EnumElements(uint reserved1, IntPtr reserved2, uint reserved3, out IEnumSTATSTG enumerator);

        void DestroyElement(IntPtr name);

        void RenameElement(IntPtr oldName, IntPtr newName);

        void SetElementTimes(IntPtr name, IntPtr creation, IntPtr access, IntPtr modification);

        void SetClass(ref Guid classId);

        void SetStateBits(uint stateBits, uint mask);

        void Stat(out ComTypes.STATSTG stat, int statFlag);
    }

    // IEnumSTATSTG (objidl.h): the elements of a storage, one at a time. Next returns S_FALSE (1) at the end, so it keeps its
    // HRESULT; the element name the callee allocates is freed by the marshaller.
    [ComImport]
    [Guid("0000000D-0000-0000-C000-000000000046")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IEnumSTATSTG
    {
        [PreserveSig]
        int Next(uint count, out ComTypes.STATSTG element, out uint fetched);

        [PreserveSig]
        int Skip(uint count);

        void Reset();

        void Clone(out IntPtr enumerator);
    }

    // ILockBytes (objidl.h): the byte array under a compound file. Only Stat is called; the vtable is declared in full.
    [ComImport]
    [Guid("0000000A-0000-0000-C000-000000000046")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface ILockBytes
    {
        void ReadAt(ulong offset, IntPtr buffer, uint count, out uint read);

        void WriteAt(ulong offset, IntPtr buffer, uint count, out uint written);

        void Flush();

        void SetSize(ulong size);

        void LockRegion(ulong offset, ulong count, uint lockType);

        void UnlockRegion(ulong offset, ulong count, uint lockType);

        void Stat(out ComTypes.STATSTG stat, int statFlag);
    }

    private static class NativeMethods
    {
        [DllImport("ole32.dll", ExactSpelling = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static extern int CreateILockBytesOnHGlobal(
            IntPtr hGlobal, [MarshalAs(UnmanagedType.Bool)] bool deleteOnRelease, out ILockBytes lockBytes);

        [DllImport("ole32.dll", ExactSpelling = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static extern int StgCreateDocfileOnILockBytes(ILockBytes lockBytes, uint mode, uint reserved, out IStorage storage);

        [DllImport("ole32.dll", ExactSpelling = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static extern int GetHGlobalFromILockBytes(ILockBytes lockBytes, out IntPtr hGlobal);

        [DllImport("ole32.dll", ExactSpelling = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static extern void ReleaseStgMedium(ref ComTypes.STGMEDIUM medium);

        [DllImport("kernel32.dll", ExactSpelling = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static extern IntPtr GlobalLock(IntPtr hMem);

        [DllImport("kernel32.dll", ExactSpelling = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool GlobalUnlock(IntPtr hMem);

        [DllImport("kernel32.dll", ExactSpelling = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static extern UIntPtr GlobalSize(IntPtr hMem);

        // The wide-character entry point with a plain string: char-only marshalling, no StringBuilder (CA1838, CA2101).
        [DllImport("user32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static extern uint RegisterClipboardFormatW(string format);
    }
}
