using System.IO;
using System.Security.Cryptography;
using Todo2026.Core.Links;
using Todo2026.Core.Storage;

namespace Todo2026.App.Services;

// What one copy created in the target, as full paths: exactly what a rollback may delete again (Pitfall 20).
public sealed record MoveCopy(IReadOnlyList<string> CreatedFiles, IReadOnlyList<string> CreatedFolders)
{
    public static MoveCopy Empty { get; } = new([], []);
}

// A copy or verification failure of a move. Cause is a plain sentence for the USER; Partial lists what the move had created in
// the target so far, so the rollback removes exactly that.
public sealed class DataPathMoveException(string cause, MoveCopy partial, Exception? inner)
    : Exception(cause, inner)
{
    public string Cause { get; } = cause;

    public MoveCopy Partial { get; } = partial;
}

// Change Data Path, the all-or-nothing move of D-27, in the order the AppReloader runs it: Copy, Verify, (settings.yaml, reload),
// DeleteOld; Rollback after a failed Copy or Verify. The data of the application is Todo2026.db, its Todo2026-log.db sidecar and
// the Files tree; nothing else in either folder is read, changed or deleted. A junction or symbolic link at or under Files is
// never entered: copying and deleting refuse it with a LinkInFilesException (ManagedFilesTree).
//
// Bytes travel only through a source read stream and a FileMode.CreateNew target stream: never a framework file copy or a
// folder rename (a rename of a tree is not all-or-nothing, and a copy of the read-only attribute could not be undone without
// changing attributes, which the app never does: Pitfall 2, SafetyScanTests). CreateNew also guarantees that no file already
// in the target is overwritten.
public static class DataPathMover
{
    public const string VerifyFailedCause = "the copy could not be verified";

    // Test-only seam (plan 06-10 Task 3): the reloader calls it between Copy and Verify, so a test can damage a copied file and
    // drive the verification failure. Always null in the application.
    public static Action<MoveCopy>? AfterCopyForTests { get; set; }

    // D-27 step 2. The target must exist (the 2a preparation made sure). Every created file is recorded right after its
    // CreateNew open succeeded and before a byte is written, and every created folder right after it was created, so a failure
    // at any point leaves a Partial that names all of them and nothing else.
    public static MoveCopy Copy(string oldDataPath, string newDataPath)
    {
        var files = new List<string>();
        var folders = new List<string>();
        try
        {
            foreach (var relative in DataFilesOf(oldDataPath))
            {
                var source = Path.Combine(oldDataPath, relative);
                var target = Path.Combine(newDataPath, relative);
                CreateMissingFolders(Path.GetDirectoryName(target)!, newDataPath, folders);

                using var input = File.OpenRead(source);
                using var output = new FileStream(target, FileMode.CreateNew, FileAccess.Write, FileShare.None);
                files.Add(target);
                input.CopyTo(output);
                output.Flush(flushToDisk: true);
            }
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            throw new DataPathMoveException(CauseOf(ex), new MoveCopy([.. files], [.. folders]), ex);
        }

        return new MoveCopy(files, folders);
    }

    // D-27 step 3: the copy holds the same relative file set as the source, every file with the same content, and the copied
    // store opens read-only as a store of this schema whose documents can be read.
    public static void Verify(string oldDataPath, string newDataPath, MoveCopy copy)
    {
        bool complete;
        try
        {
            var expected = DataFilesOf(oldDataPath).Select(relative => Path.Combine(newDataPath, relative)).ToList();
            complete = expected.Count == copy.CreatedFiles.Count
                && expected.All(path => copy.CreatedFiles.Contains(path, StringComparer.OrdinalIgnoreCase))
                && expected.All(path => HasSameContent(Path.Combine(oldDataPath, Path.GetRelativePath(newDataPath, path)), path))
                && StoreFile.IsReadableCopy(Path.Combine(newDataPath, StoreFile.FileName));
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            throw new DataPathMoveException(CauseOf(ex), copy, ex);
        }

        if (!complete)
        {
            throw new DataPathMoveException(VerifyFailedCause, copy, null);
        }
    }

    // The sizes first, which opens nothing; then the SHA-256 of both files.
    private static bool HasSameContent(string source, string copied)
    {
        if (!File.Exists(copied) || new FileInfo(copied).Length != new FileInfo(source).Length)
        {
            return false;
        }

        using var original = File.OpenRead(source);
        using var duplicate = File.OpenRead(copied);
        return SHA256.HashData(original).AsSpan().SequenceEqual(SHA256.HashData(duplicate));
    }

    // The refusal of a link already is a plain cause; every other failure uses the Data Path texts.
    private static string CauseOf(Exception exception) =>
        exception is LinkInFilesException ? exception.Message : StoreFailure.Describe(exception);

    // 5a: deletes the files the copy created, then the folders it created, deepest first and only while empty. Best effort; a
    // file or folder the move did not create is never touched.
    // Returns the full paths of the created files that are still on disk (another program held them); the 5a notice names them.
    public static IReadOnlyList<string> Rollback(MoveCopy copy)
    {
        var left = new List<string>();
        foreach (var file in copy.CreatedFiles)
        {
            try
            {
                File.Delete(file);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Reported below.
            }

            if (File.Exists(file))
            {
                left.Add(file);
            }
        }

        foreach (var folder in copy.CreatedFolders.OrderByDescending(folder => folder.Length))
        {
            TryDeleteEmptyFolder(folder);
        }

        return left;
    }

    // D-27 step 5, after the reload: deletes from the old Data Path exactly what the copy took from it and verified (the store,
    // its log and the files of the Files tree), then the folders of that tree once empty. Only these explicit paths: the old
    // folder may hold other files, or be a child of the new Data Path (Pitfall 22). A file that appeared there after the
    // verification was never copied, so it is not deleted. Returns the full paths of every file still on disk in the old store
    // and Files tree (6a), store files first; when the tree cannot be listed, the Files folder itself is among them.
    // A link under Files throws a LinkInFilesException before anything is deleted; no catch here takes it.
    public static IReadOnlyList<string> DeleteOld(string oldDataPath, string newDataPath, MoveCopy copy)
    {
        var files = copy.CreatedFiles
            .Select(created => Path.Combine(oldDataPath, Path.GetRelativePath(newDataPath, created)))
            .ToList();
        if (LinkInOldData(oldDataPath, files) is { } link)
        {
            throw new LinkInFilesException(link);
        }

        foreach (var file in files)
        {
            try
            {
                File.Delete(file);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Reported below.
            }
        }

        RemoveEmptyFilesFolders(oldDataPath);
        return LeftOnDisk(oldDataPath, files);
    }

    private static string? LinkInOldData(string oldDataPath, List<string> files)
    {
        try
        {
            if (ManagedFilesTree.FindLink(oldDataPath) is { } found)
            {
                return found;
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // The tree cannot be listed: each file to delete is still checked on its own.
        }

        return files.Select(file => ManagedFilesTree.LinkOnTheWayTo(oldDataPath, file)).FirstOrDefault(link => link is not null);
    }

    private static List<string> LeftOnDisk(string oldDataPath, List<string> copied)
    {
        var left = new[] { StoreFile.FileName, StoreFile.LogFileName }
            .Select(name => Path.Combine(oldDataPath, name))
            .Where(File.Exists)
            .ToList();
        try
        {
            var content = ManagedFilesTree.Read(oldDataPath);
            left.AddRange(content.Files.Concat(content.Links).Order(StringComparer.OrdinalIgnoreCase));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            left.AddRange(copied.Where(file => !left.Contains(file, StringComparer.OrdinalIgnoreCase) && File.Exists(file)).ToList());
            left.Add(Path.Combine(oldDataPath, ManagedPath.FilesFolder));
        }

        return left;
    }

    // Change Data Path 3a (D-26), after the reload on the new Data Path: removes the empty store left at the old location, that is
    // Todo2026.db, Todo2026-log.db and the folders of the Files tree, deepest first and only while empty. A file under Files is
    // never deleted (by definition there is none; if one appeared, it stays and so do its folders). Best effort and silent:
    // nothing of value can be left behind, so a failure is not reported.
    public static void RemoveEmptyStore(string dataPath)
    {
        foreach (var name in new[] { StoreFile.FileName, StoreFile.LogFileName })
        {
            try
            {
                File.Delete(Path.Combine(dataPath, name));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Best effort (D-26).
            }
        }

        RemoveEmptyFilesFolders(dataPath);
    }

    // The folders of <dataPath>\Files, Files itself included, deepest first and only while empty. Best effort. Links are neither
    // entered nor removed, so nothing behind one is touched and a folder holding one stays.
    private static void RemoveEmptyFilesFolders(string dataPath)
    {
        var filesRoot = Path.Combine(dataPath, ManagedPath.FilesFolder);
        ManagedFilesContent content;
        try
        {
            content = ManagedFilesTree.Read(dataPath);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return;
        }

        if (content.Links.Contains(Path.GetFullPath(filesRoot), StringComparer.OrdinalIgnoreCase))
        {
            return;
        }

        foreach (var folder in content.Folders.Append(filesRoot).OrderByDescending(folder => folder.Length))
        {
            TryDeleteEmptyFolder(folder);
        }
    }

    // The data of the application in a Data Path, relative to it: the store, its log sidecar when present, and every file
    // under Files (recursive). Throws a LinkInFilesException when Files or anything under it is a link, so a copy refuses
    // before its first byte.
    private static List<string> DataFilesOf(string dataPath)
    {
        var relative = new List<string>();
        if (File.Exists(Path.Combine(dataPath, StoreFile.FileName)))
        {
            relative.Add(StoreFile.FileName);
        }

        if (File.Exists(Path.Combine(dataPath, StoreFile.LogFileName)))
        {
            relative.Add(StoreFile.LogFileName);
        }

        var content = ManagedFilesTree.Read(dataPath);
        if (content.Links.Count > 0)
        {
            throw new LinkInFilesException(content.Links[0]);
        }

        relative.AddRange(content.Files
            .Select(file => Path.GetRelativePath(dataPath, file))
            .Order(StringComparer.OrdinalIgnoreCase));
        return relative;
    }

    // Creates the missing folders between the existing target root and folder, top-down, recording each one it created.
    private static void CreateMissingFolders(string folder, string root, List<string> created)
    {
        var missing = new Stack<string>();
        for (var current = folder;
             current is not null && !Directory.Exists(current) && !string.Equals(current, root, StringComparison.OrdinalIgnoreCase);
             current = Path.GetDirectoryName(current))
        {
            missing.Push(current);
        }

        while (missing.TryPop(out var next))
        {
            Directory.CreateDirectory(next);
            created.Add(next);
        }
    }

    private static void TryDeleteEmptyFolder(string folder)
    {
        try
        {
            if (Directory.Exists(folder) && !Directory.EnumerateFileSystemEntries(folder).Any())
            {
                Directory.Delete(folder, recursive: false);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Best effort: an emptied folder that stays is harmless.
        }
    }
}
