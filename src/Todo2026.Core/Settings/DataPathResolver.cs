namespace Todo2026.Core.Settings;

public static class DataPathResolver
{
    public const string DefaultStoredDataPath = "Data";

    // A relative stored value resolves against the executable folder, never the current directory.
    public static string Resolve(string stored, string baseDirectory)
    {
        return Path.IsPathFullyQualified(stored)
            ? Path.GetFullPath(stored)
            : Path.GetFullPath(stored, baseDirectory);
    }

    // A path inside the executable folder is stored relative to it; any other path is stored absolute (arch §1.4).
    public static string ToStored(string absolute, string baseDirectory)
    {
        var relative = Path.GetRelativePath(baseDirectory, absolute);
        if (Path.IsPathFullyQualified(relative)
            || relative == ".."
            || relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal)
            || relative.StartsWith(".." + Path.AltDirectorySeparatorChar, StringComparison.Ordinal))
        {
            return Path.GetFullPath(absolute);
        }

        return relative;
    }
}
