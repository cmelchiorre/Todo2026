namespace Todo2026.Core.Links;

// What lies under <DataPath>\Files, as full paths. A link is listed in Links only: it is never entered, so nothing behind it
// appears in Files or Folders. Folders does not contain the Files folder itself.
public sealed record ManagedFilesContent(IReadOnlyList<string> Files, IReadOnlyList<string> Folders, IReadOnlyList<string> Links);

// Raised where an operation on the managed files would have to move or delete through a link. The message is the plain cause.
public sealed class LinkInFilesException(string linkPath) : IOException(ManagedFilesTree.LinkCause(linkPath))
{
    public string LinkPath { get; } = linkPath;
}

// The only walk of the Files tree for Change Data Path (the move and 3a). A junction or a directory or file symbolic link, at
// Files or anywhere under it, leads outside the data of the application: following it would copy, and then delete, the USER's own
// files. A recursive framework enumeration follows such links, so it must not be used here.
public static class ManagedFilesTree
{
    public static string LinkCause(string linkPath) =>
        $"{linkPath} is a link to another folder or file. Todo2026 does not move or delete through links";

    // LinkTarget decides, never the ReparsePoint attribute alone: OneDrive cloud folders and files carry that attribute too and
    // are not links. The attribute only spares a second disk access for every ordinary entry.
    private static bool IsLink(FileSystemInfo entry) =>
        (entry.Attributes & FileAttributes.ReparsePoint) != 0 && entry.LinkTarget is not null;

    public static ManagedFilesContent Read(string dataPath)
    {
        var files = new List<string>();
        var folders = new List<string>();
        var links = new List<string>();
        var root = new DirectoryInfo(Path.Combine(dataPath, ManagedPath.FilesFolder));
        if (root.Exists)
        {
            if (IsLink(root))
            {
                links.Add(root.FullName);
            }
            else
            {
                var pending = new Stack<DirectoryInfo>([root]);
                while (pending.TryPop(out var folder))
                {
                    foreach (var entry in folder.EnumerateFileSystemInfos())
                    {
                        if (IsLink(entry))
                        {
                            links.Add(entry.FullName);
                        }
                        else if (entry is DirectoryInfo child)
                        {
                            folders.Add(child.FullName);
                            pending.Push(child);
                        }
                        else
                        {
                            files.Add(entry.FullName);
                        }
                    }
                }
            }
        }

        links.Sort(StringComparer.OrdinalIgnoreCase);
        return new ManagedFilesContent(files, folders, links);
    }

    // The first link at or under <dataPath>\Files, or null.
    public static string? FindLink(string dataPath) => Read(dataPath).Links is [var first, ..] ? first : null;

    // The link a path under <dataPath>\Files goes through (Files itself, a folder on the way or the file), or null. It needs no
    // listing of any folder, so it also answers for a tree that cannot be enumerated.
    public static string? LinkOnTheWayTo(string dataPath, string fullPath)
    {
        var current = Path.GetFullPath(Path.Combine(dataPath, ManagedPath.FilesFolder));
        var target = Path.GetFullPath(fullPath);
        if (!target.StartsWith(current + '\\', StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var rest = new Queue<string>(target[(current.Length + 1)..].Split('\\', StringSplitOptions.RemoveEmptyEntries));
        while (true)
        {
            FileSystemInfo entry = new DirectoryInfo(current);
            if (!entry.Exists)
            {
                entry = new FileInfo(current);
            }

            if (entry.Exists && IsLink(entry))
            {
                return current;
            }

            if (!rest.TryDequeue(out var next))
            {
                return null;
            }

            current = Path.Combine(current, next);
        }
    }
}
