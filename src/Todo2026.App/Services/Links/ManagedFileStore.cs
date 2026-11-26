using System.IO;
using Todo2026.Core.Links;
using Todo2026.Core.Storage;

namespace Todo2026.App.Services.Links;

// A managed LINK file that Save could not delete, named by its file name, with the plain cause.
public sealed record FileLeftOnDisk(string FileName, string Cause);

// The managed LINK files under <DataPath>\Files\ (D-12): resolving a relative target, and deleting the files the USER chose to
// delete ("Delete file and remove link", staged in the draft by plan 05-17).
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

    private const int ErrorSharingViolation = 32;
    private const int ErrorLockViolation = 33;

    private readonly string _dataPath = dataPath;

    // The full path of a relative managed target inside <DataPath>\Files\, or null (traversal, rooted text, the Files folder itself).
    public string? Resolve(string relativeTarget) =>
        ManagedPath.TryResolve(_dataPath, relativeTarget ?? "", out var full) ? full : null;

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
            if (!IsInsideManagedFiles(full))
            {
                return File.Exists(full) ? new FileLeftOnDisk(name, OutsideFilesFolder) : null;
            }

            File.Delete(full);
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

    // The final path of the file (junctions followed) must lie inside the final path of <DataPath>\Files\. Either path that
    // cannot be read counts as outside: fail closed.
    private bool IsInsideManagedFiles(string full)
    {
        if (!FinalPath.TryGet(full, out var real)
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
