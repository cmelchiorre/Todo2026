using System.IO;
using Todo2026.Core.Links;
using Todo2026.Core.Storage;

namespace Todo2026.App.Services.Links;

// A managed LINK file that Save could not delete, named by its file name, with the plain cause.
public sealed record FileLeftOnDisk(string FileName, string Cause);

// The managed LINK files under <DataPath>\Files\ (D-12): resolving a relative target, creating a new file under a unique name
// (CreateUnique, "New document"), and deleting the files the USER chose to delete ("Delete file and remove link", staged in the
// draft by plan 05-17).
//
// Why deletion lives here and nowhere near the record (D-13, D-26): the edit service writes the ITEM in one transaction and never
// touches a file; the ITEM PAGE calls DeleteFiles only after that commit succeeded. A file problem therefore can never fail, undo
// or reorder the Save, and a failed Save deletes nothing. This class knows nothing about how ITEMs are stored.
//
// Best effort: a file that cannot be deleted is returned as a FileLeftOnDisk and never throws out of DeleteFiles. A read-only file
// is reported, never changed: the app does not clear attributes or rewrite permissions to force a deletion (SafetyScanTests). A
// file that is already gone, or whose folder is gone, is no problem and is not reported.
public sealed class ManagedFileStore(string dataPath)
{
    public const string OutsideFilesFolder = "It is outside the managed files folder.";
    public const string FileInUse = "The file is open in another program.";
    public const string FileReadOnly = "The file is read-only.";
    public const string NoPermission = "Todo2026 has no permission to delete the file.";

    public const string NoPermissionToCreate = "Todo2026 has no permission to create a file in the managed files folder.";
    public const string NoFreeName = "Every name for this file is already taken in the managed files folder.";

    private const int ErrorSharingViolation = 32;
    private const int ErrorLockViolation = 33;
    private const int ErrorFileExists = 80;
    private const int ErrorAlreadyExists = 183;
    private const int MaxCreateAttempts = 99;
    private const string TmpExtension = ".tmp";

    private readonly string _dataPath = dataPath;

    // The full path of a relative managed target inside <DataPath>\Files\, or null (traversal, rooted text, the Files folder itself).
    public string? Resolve(string relativeTarget) =>
        ManagedPath.TryResolve(_dataPath, relativeTarget ?? "", out var full) ? full : null;

    // True when the relative target resolves inside <DataPath>\Files\ and names an existing folder (Files\2026), which is not a managed
    // file (code review IN-05): DeleteFiles deletes files only, so a folder is never listed or staged for deletion and can never be
    // reported as deleted when it was not. A disk read; false for a file, a missing target and text outside Files\.
    public bool IsFolder(string relativeTarget) => Resolve(relativeTarget) is { } full && Directory.Exists(full);

    // Creates a new managed file (Create FILE and add LINK 5, D-12) and returns its relative target Files\<YYYY>\<MM>\<name>. The
    // content is written by writeContent into <name>.tmp in the target folder (FileMode.CreateNew), the stream is closed, and only
    // then File.Move(tmp, final, overwrite: false) gives the file its name: the name is reserved atomically, an existing file is
    // never overwritten, and a half-written file never carries the final name (T-5-32, T-5-33). A name already taken (the same
    // caption in the same second) is retried with -2, -3 ... (research Pattern 8). Any other failure removes the .tmp, leaves
    // nothing behind and throws an IOException whose message is the plain cause (5a).
    public string CreateUnique(ManagedFileKind kind, string text, DateTime localNow, Action<Stream> writeContent)
    {
        ArgumentNullException.ThrowIfNull(writeContent);
        string folder;
        try
        {
            folder = Path.GetFullPath(ManagedPath.Folder(localNow), _dataPath);
            Directory.CreateDirectory(folder);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            // A file where a folder of the path should be, a disconnected drive, no permission: the folder is the problem.
            var cause = ex is IOException and not (DirectoryNotFoundException or DriveNotFoundException or PathTooLongException)
                ? StoreFailure.CannotCreate
                : CreateCauseOf(ex);
            throw new IOException(cause, ex);
        }

        for (var attempt = 1; attempt <= MaxCreateAttempts; attempt++)
        {
            var name = ManagedPath.FileName(kind, localNow, text, attempt);
            var final = Path.Combine(folder, name);
            if (TryCreate(final, writeContent))
            {
                return ManagedPath.Folder(localNow) + "\\" + name;
            }
        }

        throw new IOException(NoFreeName);
    }

    // True when the file was created under its final name; false when the name (or its .tmp) is taken, so the next attempt runs.
    private static bool TryCreate(string final, Action<Stream> writeContent)
    {
        var tmp = final + TmpExtension;
        FileStream stream;
        try
        {
            stream = new FileStream(tmp, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None);
        }
        catch (IOException ex) when (IsAlreadyThere(ex))
        {
            return false; // another creation holds this name right now; its .tmp is not ours to delete
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            throw new IOException(CreateCauseOf(ex), ex);
        }

        try
        {
            using (stream)
            {
                writeContent(stream);
            }

            File.Move(tmp, final, overwrite: false);
            return true;
        }
        catch (IOException ex) when (IsAlreadyThere(ex) && File.Exists(final))
        {
            DeleteQuietly(tmp);
            return false;
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            DeleteQuietly(tmp);
            throw new IOException(CreateCauseOf(ex), ex);
        }
    }

    // ERROR_FILE_EXISTS (FileMode.CreateNew) or ERROR_ALREADY_EXISTS (File.Move onto an existing name).
    private static bool IsAlreadyThere(IOException exception) =>
        (exception.HResult & 0xFFFF) is ErrorFileExists or ErrorAlreadyExists;

    // The .tmp of a failed creation is ours: it is removed, and a failure to remove it changes nothing about the reported cause.
    private static void DeleteQuietly(string tmp)
    {
        try
        {
            File.Delete(tmp);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Nothing more can be done; the cause of the creation failure is what the USER needs.
        }
    }

    // The plain cause of a failed creation. A blocked or missing folder and a missing permission use the Data Path texts, which
    // speak of the folder; a file the writer could not produce keeps the system's message.
    private static string CreateCauseOf(Exception exception) => exception switch
    {
        UnauthorizedAccessException => NoPermissionToCreate,
        _ => StoreFailure.Describe(exception),
    };

    // Deletes the managed files, in the given order, and returns the ones left on disk.
    public IReadOnlyList<FileLeftOnDisk> DeleteFiles(IEnumerable<string> relativeTargets)
    {
        ArgumentNullException.ThrowIfNull(relativeTargets);
        var leftovers = new List<FileLeftOnDisk>();
        foreach (var target in relativeTargets)
        {
            if (DeleteFile(target) is { } leftover)
            {
                leftovers.Add(leftover);
            }
        }

        return leftovers;
    }

    private FileLeftOnDisk? DeleteFile(string relativeTarget)
    {
        var name = FileNameOf(relativeTarget);
        var full = "";
        try
        {
            if (Resolve(relativeTarget) is not { } resolved)
            {
                return new FileLeftOnDisk(name, OutsideFilesFolder);
            }

            full = resolved;
            if (!File.Exists(full))
            {
                return null; // already gone, or its folder is gone
            }

            // T-5-24: the text resolved inside Files\, but a junction on the way could lead elsewhere. Only a file whose final
            // path lies inside the final path of the Files folder is deleted; anything else is reported and left alone. A file
            // that disappeared meanwhile cannot be opened for its final path: it is gone, which is no problem.
            if (!IsInsideManagedFiles(full, out var real))
            {
                return File.Exists(full) ? new FileLeftOnDisk(name, OutsideFilesFolder) : null;
            }

            // D-30, IN-01 (05-SECURITY R-1): the deletion acts on the final path that passed the check, so a junction swapped in
            // after it cannot redirect it. What stays is a component of that final path replaced in between, which needs write
            // access to the Data Path (the AR-1 trust assumption).
            File.Delete(real);
            return null;
        }
        catch (Exception ex) when (ex is DirectoryNotFoundException or FileNotFoundException)
        {
            return null;
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            // Every other failure is a file left on disk, never an exception out of Save (T-5-25).
            return new FileLeftOnDisk(name, CauseOf(ex, full));
        }
    }

    // The plain cause of a failed deletion. Not StoreFailure's texts as they are: those speak of the data file and of another
    // Todo2026, which is wrong for a document that Word holds open.
    private static string CauseOf(Exception exception, string full)
    {
        if (exception is IOException io && (io.HResult & 0xFFFF) is ErrorSharingViolation or ErrorLockViolation)
        {
            return FileInUse;
        }

        if (exception is UnauthorizedAccessException)
        {
            return IsReadOnly(full) ? FileReadOnly : NoPermission;
        }

        return StoreFailure.Describe(exception);
    }

    // Reading the attribute only; it is never changed.
    private static bool IsReadOnly(string full)
    {
        try
        {
            return (File.GetAttributes(full) & FileAttributes.ReadOnly) != 0;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            return false;
        }
    }

    // The final path of the file (junctions followed) must lie inside the final path of <DataPath>\Files\; it is returned in
    // real for the caller to act on (D-30, IN-01). Either path that cannot be read counts as outside: fail closed.
    private bool IsInsideManagedFiles(string full, out string real)
    {
        if (!FinalPath.TryGet(full, out real)
            || !FinalPath.TryGet(Path.GetFullPath(ManagedPath.FilesFolder, _dataPath), out var root))
        {
            return false;
        }

        var prefix = root.TrimEnd('\\') + "\\";
        return real.Length > prefix.Length && real.StartsWith(prefix, StringComparison.OrdinalIgnoreCase);
    }

    // The file name the USER recognises (a.eml), not the Files\yyyy\MM folder (D-12).
    private static string FileNameOf(string relativeTarget)
    {
        var key = ManagedPath.Normalize(relativeTarget) ?? (relativeTarget ?? "").Trim().Replace('/', '\\');
        var name = key[(key.LastIndexOf('\\') + 1)..];
        return name.Length == 0 ? key : name;
    }
}
