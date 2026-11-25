namespace Todo2026.Core.Links;

// Where the managed LINK files live (system-use-cases §3 "Managed LINK files"; D-12, D-17, D-23): a managed target is a
// relative path that resolves inside <DataPath>\Files\ and is not that folder itself. Pure string work, no disk access.
public static class ManagedPath
{
    public const string FilesFolder = "Files";

    // A synthetic, fully qualified data folder: the link dialog has no Data Path, and containment of a relative text does not
    // depend on which folder it is resolved against (only rooted text could escape a base, and rooted text is refused first).
    private const string SyntheticDataPath = @"C:\Todo2026-Data";

    // The full path of a relative managed target inside <dataPath>\Files\, or false. Refused: empty text, any ':' (alternate data
    // streams such as a.eml::$DATA, drive-relative C:x), rooted text (Path.Combine would discard the base, research Pattern 5),
    // traversal out of Files\ and the Files folder itself. GetFullPath(relative, base) only normalises strings ('/', '.', '..',
    // trailing dots and spaces); case is compared ordinal-ignore-case like the file system does.
    // Not here: a junction inside Files\ that points elsewhere passes this test. Detecting it needs the real file (final path of
    // an open handle), so the opener checks it at open time (plan 05-04).
    public static bool TryResolve(string dataPath, string relativeTarget, out string fullPath)
    {
        fullPath = "";
        if (string.IsNullOrEmpty(dataPath) || !Path.IsPathFullyQualified(dataPath))
        {
            throw new ArgumentException("The data path must be a fully qualified path.", nameof(dataPath));
        }

        if (string.IsNullOrEmpty(relativeTarget) || relativeTarget.Contains(':') || Path.IsPathRooted(relativeTarget))
        {
            return false;
        }

        string candidate;
        string filesRoot;
        try
        {
            candidate = Path.GetFullPath(relativeTarget, dataPath);
            filesRoot = Path.GetFullPath(FilesFolder, dataPath).TrimEnd('\\') + "\\";
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return false; // an embedded NUL or a path the framework cannot normalise is not a managed file
        }

        if (!candidate.StartsWith(filesRoot, StringComparison.OrdinalIgnoreCase) || candidate.Length <= filesRoot.Length)
        {
            return false;
        }

        fullPath = candidate;
        return true;
    }

    // True when the relative text would be a managed file under any Data Path (the dialog's question, D-23).
    public static bool IsManaged(string target) => TryResolve(SyntheticDataPath, target, out _);
}
