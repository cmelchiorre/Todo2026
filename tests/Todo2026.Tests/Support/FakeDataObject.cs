using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using ComTypes = System.Runtime.InteropServices.ComTypes;

namespace Todo2026.Tests.Support;

// A drag data object that imitates classic Outlook (ITEM-13, D-11(1), research Pattern 2): a FileGroupDescriptorW naming the
// virtual files, and FileContents for each lindex, rendered on request as a storage (the .msg compound file), a stream or a global
// memory block. It is both views a real drop has: the WPF System.Windows.IDataObject (what DropReader is handed) and the COM
// IDataObject (what DropReader reads FileContents through), exactly as WPF's DataObject wraps a cross-process OLE object.
//
// No clipboard, no real OLE drag, no Outlook: the media are built in memory from bytes (a compound file is opened with
// StgOpenStorageOnILockBytes over an HGLOBAL, never from a file), so tests can run in parallel and nothing is written to disk.
// Every FileContents request is recorded, so a test can prove that a refused drop never asked the source for a mail.
internal sealed class FakeDataObject : System.Windows.IDataObject, ComTypes.IDataObject
{
    public const int TymedHGlobal = 1;
    public const int TymedIStream = 4;
    public const int TymedIStorage = 8;

    public const string FileContents = "FileContents";
    public const string GroupDescriptor = "FileGroupDescriptorW";

    private const int SOk = 0;
    private const int DvEFormatEtc = unchecked((int)0x80040064);
    private const int DvELIndex = unchecked((int)0x80040068);
    private const int DvETymed = unchecked((int)0x80040069);
    private const int DataSSameFormatEtc = 0x00040130;
    private const int OleEAdviseNotSupported = unchecked((int)0x80040003);
    private const int ENotImpl = unchecked((int)0x80004001);

    private static readonly short FileContentsId = FormatId(FileContents);
    private static readonly short GroupDescriptorId = FormatId(GroupDescriptor);

    // The WPF formats in the order they were added; byte[] values are handed out as a fresh MemoryStream each time (what WPF does
    // for a cross-process format it cannot convert).
    private readonly List<(string Format, object Value)> _formats = [];
    // Per lindex: the medium, the bytes, and for an oversized entry the size the medium declares (its content is never written).
    private readonly Dictionary<int, (int Tymed, byte[] Bytes, long OversizedTo)> _contents = [];
    private readonly List<int> _contentRequests = [];
    private readonly List<int> _contentQueries = [];

    // The lindex of every FileContents GetData call, in order.
    public IReadOnlyList<int> ContentRequests => _contentRequests;

    // The lindex of every FileContents QueryGetData call, in order (asking is not reading).
    public IReadOnlyList<int> ContentQueries => _contentQueries;

    // The bytes the receiver read from the backing store of the storage media handed out (an IStorage medium sits on a counting
    // ILockBytes): the stream data of a compound file is read only by a copy; a size check reads the directory alone (WR-03).
    public long StorageBytesRead => Interlocked.Read(ref _storageBytesRead);

    private long _storageBytesRead;

    // Runs inside every FileContents GetData call, before the medium is built (a test observes the state during the read).
    public Action? ContentRequested { get; set; }

    // When set, a FileContents GetData call throws this HRESULT instead of rendering (a source that offers but cannot render).
    public int? RenderFailure { get; set; }

    // One virtual mail as classic Outlook drags it: the group with its one name and FileContents for lindex 0.
    public static FakeDataObject Mail(string name, byte[] bytes, int tymed = TymedIStorage) =>
        new FakeDataObject().WithGroup(name).WithContents(0, tymed, bytes);

    public FakeDataObject WithGroup(params string[] names) => With(GroupDescriptor, GroupDescriptorBytes(names));

    // One virtual file whose descriptor carries its size (FD_FILESIZE 0x40 in dwFlags, nFileSizeHigh at offset 64 and nFileSizeLow
    // at 68 of the descriptor), as a source that knows the length of the message declares it.
    public FakeDataObject WithSizedGroup(string name, long size)
    {
        var bytes = GroupDescriptorBytes(name);
        BitConverter.GetBytes(0x40u).CopyTo(bytes, 4);
        BitConverter.GetBytes((uint)(size >> 32)).CopyTo(bytes, 4 + 64);
        BitConverter.GetBytes((uint)(size & 0xFFFFFFFF)).CopyTo(bytes, 4 + 68);
        return With(GroupDescriptor, bytes);
    }

    public FakeDataObject WithContents(int index, int tymed, byte[] bytes)
    {
        _contents[index] = (tymed, bytes, 0);
        return this;
    }

    // A FileContents (HGLOBAL, IStream or IStorage) whose medium declares the given size; the memory is reserved but never filled,
    // so a test of the size cap costs no copy. An IStorage is a compound file with one stream of that size (code review WR-03).
    public FakeDataObject WithOversizedContents(int index, int tymed, long size)
    {
        _contents[index] = (tymed, [], size);
        return this;
    }

    public FakeDataObject With(string format, object value)
    {
        _formats.RemoveAll(entry => entry.Format == format);
        _formats.Add((format, value));
        return this;
    }

    // FILEGROUPDESCRIPTORW: UINT cItems, then cItems FILEDESCRIPTORW of 592 bytes with the WCHAR[260] name at offset 72.
    public static byte[] GroupDescriptorBytes(params string[] names)
    {
        var bytes = new byte[4 + (592 * names.Length)];
        BitConverter.GetBytes(names.Length).CopyTo(bytes, 0);
        for (var i = 0; i < names.Length; i++)
        {
            Encoding.Unicode.GetBytes(names[i]).CopyTo(bytes, 4 + (592 * i) + 72);
        }

        return bytes;
    }

    // ---- System.Windows.IDataObject: what the WPF drop handler hands to DropReader.

    public object? GetData(string format) => GetData(format, autoConvert: true);

    public object? GetData(Type format) => GetData(format.FullName!, autoConvert: true);

    public object? GetData(string format, bool autoConvert)
    {
        foreach (var (name, value) in _formats)
        {
            if (name == format)
            {
                return value is byte[] bytes ? new MemoryStream(bytes) : value;
            }
        }

        return null;
    }

    public bool GetDataPresent(string format) => GetDataPresent(format, autoConvert: true);

    public bool GetDataPresent(Type format) => GetDataPresent(format.FullName!, autoConvert: true);

    public bool GetDataPresent(string format, bool autoConvert) =>
        _formats.Exists(entry => entry.Format == format) || (format == FileContents && _contents.Count > 0);

    public string[] GetFormats() => GetFormats(autoConvert: true);

    public string[] GetFormats(bool autoConvert) =>
        [.. _formats.Select(entry => entry.Format), .. _contents.Count > 0 ? new[] { FileContents } : []];

    public void SetData(object data) => throw new NotSupportedException("The fake is built with With and WithContents.");

    public void SetData(string format, object data) => With(format, data);

    public void SetData(Type format, object data) => With(format.FullName!, data);

    public void SetData(string format, object data, bool autoConvert) => With(format, data);

    // ---- ComTypes.IDataObject: the COM view DropReader reads FileContents through.

    public int QueryGetData(ref ComTypes.FORMATETC format)
    {
        if (format.cfFormat == FileContentsId)
        {
            _contentQueries.Add(format.lindex);
            if (!_contents.TryGetValue(format.lindex, out var entry))
            {
                return _contents.Count == 0 ? DvEFormatEtc : DvELIndex;
            }

            return ((int)format.tymed & entry.Tymed) != 0 ? SOk : DvETymed;
        }

        if (format.cfFormat == GroupDescriptorId && GetDataPresent(GroupDescriptor, false))
        {
            return ((int)format.tymed & TymedHGlobal) != 0 ? SOk : DvETymed;
        }

        return DvEFormatEtc;
    }

    public void GetData(ref ComTypes.FORMATETC format, out ComTypes.STGMEDIUM medium)
    {
        if (format.cfFormat == FileContentsId)
        {
            _contentRequests.Add(format.lindex);
            ContentRequested?.Invoke();
            if (RenderFailure is { } failure)
            {
                Fail(failure);
            }
        }

        var check = QueryGetData(ref format);
        if (check != SOk)
        {
            Fail(check);
        }

        if (format.cfFormat == GroupDescriptorId)
        {
            medium = Medium(TymedHGlobal, HGlobalOf(GroupBytes()));
            return;
        }

        var (tymed, bytes, oversizedTo) = _contents[format.lindex];
        medium = (tymed, oversizedTo > 0) switch
        {
            (TymedIStream, true) => Medium(TymedIStream, SizedStream(oversizedTo)),
            (TymedIStorage, true) => Medium(TymedIStorage, SizedStorage(oversizedTo)),
            (_, true) => Medium(TymedHGlobal, SizedHGlobal(oversizedTo)),
            (TymedIStorage, _) => Medium(TymedIStorage, StorageOf(bytes)),
            (TymedIStream, _) => Medium(TymedIStream, StreamOf(bytes)),
            _ => Medium(TymedHGlobal, HGlobalOf(bytes)),
        };
    }

    public void GetDataHere(ref ComTypes.FORMATETC format, ref ComTypes.STGMEDIUM medium) =>
        Fail(ENotImpl);

    public int GetCanonicalFormatEtc(ref ComTypes.FORMATETC formatIn, out ComTypes.FORMATETC formatOut)
    {
        formatOut = formatIn;
        formatOut.ptd = IntPtr.Zero;
        return DataSSameFormatEtc;
    }

    public void SetData(ref ComTypes.FORMATETC formatIn, ref ComTypes.STGMEDIUM medium, bool release) =>
        Fail(ENotImpl);

    public ComTypes.IEnumFORMATETC EnumFormatEtc(ComTypes.DATADIR direction)
    {
        var list = new List<ComTypes.FORMATETC>();
        if (GetDataPresent(GroupDescriptor, false))
        {
            list.Add(Etc(GroupDescriptorId, -1, TymedHGlobal));
        }

        foreach (var (index, entry) in _contents.OrderBy(pair => pair.Key))
        {
            list.Add(Etc(FileContentsId, index, entry.Tymed));
        }

        return new FormatEnumerator(list);
    }

    public int DAdvise(ref ComTypes.FORMATETC format, ComTypes.ADVF advf, ComTypes.IAdviseSink adviseSink, out int connection)
    {
        connection = 0;
        return OleEAdviseNotSupported;
    }

    public void DUnadvise(int connection) => Fail(OleEAdviseNotSupported);

    public int EnumDAdvise(out ComTypes.IEnumSTATDATA? enumAdvise)
    {
        enumAdvise = null;
        return OleEAdviseNotSupported;
    }

    private byte[] GroupBytes() => ((MemoryStream)GetData(GroupDescriptor, false)!).ToArray();

    // A failed COM call as the runtime reports it to a caller (a COMException carrying the HRESULT).
    [DoesNotReturn]
    private static void Fail(int hresult)
    {
        Marshal.ThrowExceptionForHR(hresult);
        throw new InvalidOperationException($"The HRESULT 0x{hresult:X8} is not a failure.");
    }

    private static ComTypes.FORMATETC Etc(short id, int index, int tymed) => new()
    {
        cfFormat = id,
        dwAspect = ComTypes.DVASPECT.DVASPECT_CONTENT,
        lindex = index,
        ptd = IntPtr.Zero,
        tymed = (ComTypes.TYMED)tymed,
    };

    // The receiver owns the medium and releases it with ReleaseStgMedium (pUnkForRelease null: release the object itself).
    private static ComTypes.STGMEDIUM Medium(int tymed, IntPtr pointer) => new()
    {
        tymed = (ComTypes.TYMED)tymed,
        unionmember = pointer,
        pUnkForRelease = null,
    };

    // A compound file opened read-only over an in-memory byte array: what Outlook hands over for a mail (an IStorage).
    private static IntPtr StorageOf(byte[] bytes)
    {
        Marshal.ThrowExceptionForHR(NativeMethods.CreateILockBytesOnHGlobal(IntPtr.Zero, true, out var lockBytes));
        try
        {
            var pinned = GCHandle.Alloc(bytes, GCHandleType.Pinned);
            try
            {
                lockBytes.WriteAt(0, pinned.AddrOfPinnedObject(), (uint)bytes.Length, out _);
            }
            finally
            {
                pinned.Free();
            }

            Marshal.ThrowExceptionForHR(
                NativeMethods.StgOpenStorageOnILockBytes(lockBytes, IntPtr.Zero, StgmRead | StgmShareDenyWrite, IntPtr.Zero, 0, out var storage));
            return storage;
        }
        finally
        {
            Marshal.ReleaseComObject(lockBytes);
        }
    }

    // A stream over a copy of the bytes, left positioned at its END, as some sources hand it over: the reader must seek to the start.
    private static IntPtr StreamOf(byte[] bytes)
    {
        Marshal.ThrowExceptionForHR(NativeMethods.CreateStreamOnHGlobal(IntPtr.Zero, true, out var stream));
        stream.Write(bytes, bytes.Length, IntPtr.Zero);
        var pointer = Marshal.GetComInterfaceForObject<ComTypes.IStream, ComTypes.IStream>(stream);
        Marshal.ReleaseComObject(stream);
        return pointer;
    }

    // A compound file with one stream of the given size (an Outlook body stream name), opened read-only over a counting ILockBytes
    // so the test sees how much of it the receiver reads. The stream's sectors are allocated, never written. The real ILockBytes is
    // not released here: the counting one keeps using it for as long as the storage lives (the GC releases it afterwards).
    private IntPtr SizedStorage(long size)
    {
        Marshal.ThrowExceptionForHR(NativeMethods.CreateILockBytesOnHGlobal(IntPtr.Zero, true, out var lockBytes));
        Marshal.ThrowExceptionForHR(
            NativeMethods.StgCreateDocfileOnILockBytes(lockBytes, StgmCreate | StgmReadWrite | StgmShareExclusive, 0, out var created));
        try
        {
            created.CreateStream("__substg1.0_10090102", StgmCreate | StgmReadWrite | StgmShareExclusive, 0, 0, out var stream);
            stream.SetSize(size);
            Marshal.ReleaseComObject(stream);
            created.Commit(0);
        }
        finally
        {
            Marshal.ReleaseComObject(created);
        }

        var counting = new CountingLockBytes(lockBytes, read => Interlocked.Add(ref _storageBytesRead, read));
        Marshal.ThrowExceptionForHR(
            NativeMethods.StgOpenStorageOnILockBytes(counting, IntPtr.Zero, StgmRead | StgmShareDenyWrite, IntPtr.Zero, 0, out var storage));
        return storage;
    }

    // A stream that declares the given size; its memory is reserved, never written.
    private static IntPtr SizedStream(long size)
    {
        Marshal.ThrowExceptionForHR(NativeMethods.CreateStreamOnHGlobal(IntPtr.Zero, true, out var stream));
        stream.SetSize(size);
        var pointer = Marshal.GetComInterfaceForObject<ComTypes.IStream, ComTypes.IStream>(stream);
        Marshal.ReleaseComObject(stream);
        return pointer;
    }

    // A movable global memory block of the given size, never written.
    private static IntPtr SizedHGlobal(long size)
    {
        var hGlobal = NativeMethods.GlobalAlloc(GmemMoveable, checked((nuint)size));
        return hGlobal != IntPtr.Zero ? hGlobal : throw new InvalidOperationException("GlobalAlloc failed.");
    }

    // A movable global memory block holding the bytes (released by the receiver with GlobalFree through ReleaseStgMedium).
    private static IntPtr HGlobalOf(byte[] bytes)
    {
        var hGlobal = SizedHGlobal(Math.Max(bytes.Length, 1));
        var pointer = NativeMethods.GlobalLock(hGlobal);
        try
        {
            Marshal.Copy(bytes, 0, pointer, bytes.Length);
        }
        finally
        {
            NativeMethods.GlobalUnlock(hGlobal);
        }

        return hGlobal;
    }

    private static short FormatId(string name) => unchecked((short)NativeMethods.RegisterClipboardFormatW(name));

    private const uint StgmRead = 0x00000000;
    private const uint StgmShareDenyWrite = 0x00000020;
    private const uint StgmReadWrite = 0x00000002;
    private const uint StgmShareExclusive = 0x00000010;
    private const uint StgmCreate = 0x00001000;
    private const uint GmemMoveable = 0x0002;

    // IEnumFORMATETC over a fixed list.
    private sealed class FormatEnumerator(List<ComTypes.FORMATETC> formats, int position = 0) : ComTypes.IEnumFORMATETC
    {
        private int _position = position;

        public int Next(int celt, ComTypes.FORMATETC[] rgelt, int[]? pceltFetched)
        {
            var fetched = 0;
            while (fetched < celt && _position < formats.Count)
            {
                rgelt[fetched++] = formats[_position++];
            }

            if (pceltFetched is { Length: > 0 })
            {
                pceltFetched[0] = fetched;
            }

            return fetched == celt ? SOk : 1;
        }

        public int Skip(int celt)
        {
            _position = Math.Min(formats.Count, _position + celt);
            return _position < formats.Count ? SOk : 1;
        }

        public int Reset()
        {
            _position = 0;
            return SOk;
        }

        public void Clone(out ComTypes.IEnumFORMATETC newEnum) => newEnum = new FormatEnumerator(formats, _position);
    }

    // An ILockBytes that hands every call to the real one and reports the bytes each ReadAt returned.
    private sealed class CountingLockBytes(ILockBytes inner, Action<long> onRead) : ILockBytes
    {
        public void ReadAt(ulong offset, IntPtr buffer, uint count, out uint read)
        {
            inner.ReadAt(offset, buffer, count, out read);
            onRead(read);
        }

        public void WriteAt(ulong offset, IntPtr buffer, uint count, out uint written) => inner.WriteAt(offset, buffer, count, out written);

        public void Flush() => inner.Flush();

        public void SetSize(ulong size) => inner.SetSize(size);

        public void LockRegion(ulong offset, ulong count, uint lockType) => inner.LockRegion(offset, count, lockType);

        public void UnlockRegion(ulong offset, ulong count, uint lockType) => inner.UnlockRegion(offset, count, lockType);

        public void Stat(out ComTypes.STATSTG stat, int statFlag) => inner.Stat(out stat, statFlag);
    }

    // IStorage (objidl.h), full vtable; only CreateStream and Commit are called (to build an oversized compound file).
    [ComImport]
    [Guid("0000000B-0000-0000-C000-000000000046")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IStorage
    {
        void CreateStream([MarshalAs(UnmanagedType.LPWStr)] string name, uint mode, uint reserved1, uint reserved2, out ComTypes.IStream stream);

        void OpenStream(IntPtr name, IntPtr reserved1, uint mode, uint reserved2, out IntPtr stream);

        void CreateStorage(IntPtr name, uint mode, uint reserved1, uint reserved2, out IntPtr storage);

        void OpenStorage(IntPtr name, IntPtr priority, uint mode, IntPtr exclude, uint reserved, out IntPtr storage);

        void CopyTo(uint excludeCount, IntPtr excludeIids, IntPtr excludeNames, IntPtr destination);

        void MoveElementTo(IntPtr name, IntPtr destination, IntPtr newName, uint flags);

        void Commit(uint commitFlags);

        void Revert();

        void EnumElements(uint reserved1, IntPtr reserved2, uint reserved3, out IntPtr enumerator);

        void DestroyElement(IntPtr name);

        void RenameElement(IntPtr oldName, IntPtr newName);

        void SetElementTimes(IntPtr name, IntPtr creation, IntPtr access, IntPtr modification);

        void SetClass(ref Guid classId);

        void SetStateBits(uint stateBits, uint mask);

        void Stat(out ComTypes.STATSTG stat, int statFlag);
    }

    // ILockBytes (objidl.h), full vtable: StorageOf calls WriteAt, CountingLockBytes forwards every method.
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
        internal static extern int StgOpenStorageOnILockBytes(
            ILockBytes lockBytes, IntPtr priority, uint mode, IntPtr exclude, uint reserved, out IntPtr storage);

        [DllImport("ole32.dll", ExactSpelling = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static extern int CreateStreamOnHGlobal(
            IntPtr hGlobal, [MarshalAs(UnmanagedType.Bool)] bool deleteOnRelease, out ComTypes.IStream stream);

        [DllImport("kernel32.dll", ExactSpelling = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static extern IntPtr GlobalAlloc(uint flags, UIntPtr bytes);

        [DllImport("kernel32.dll", ExactSpelling = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static extern IntPtr GlobalLock(IntPtr hMem);

        [DllImport("kernel32.dll", ExactSpelling = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool GlobalUnlock(IntPtr hMem);

        [DllImport("user32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static extern uint RegisterClipboardFormatW(string format);
    }
}
