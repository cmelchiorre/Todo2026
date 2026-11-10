using System.IO;

namespace Todo2026.Tests.Support;

// A recursive record of folders and files (relative path, length, write time, attributes) for no-change assertions.
internal sealed class DirectorySnapshot
{
    private readonly Dictionary<string, string> _entries;

    private DirectorySnapshot(Dictionary<string, string> entries)
    {
        _entries = entries;
    }

    public static DirectorySnapshot Capture(string root, params string[] excludedRelativePrefixes)
    {
        var entries = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (!Directory.Exists(root))
        {
            return new DirectorySnapshot(entries);
        }

        foreach (var directory in Directory.EnumerateDirectories(root, "*", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(root, directory);
            if (!IsExcluded(relative, excludedRelativePrefixes))
            {
                entries[relative] = "dir";
            }
        }

        foreach (var file in Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(root, file);
            if (IsExcluded(relative, excludedRelativePrefixes))
            {
                continue;
            }

            var info = new FileInfo(file);
            entries[relative] = $"file {info.Length} {info.LastWriteTimeUtc.Ticks} {info.Attributes}";
        }

        return new DirectorySnapshot(entries);
    }

    public void AssertEqual(DirectorySnapshot after)
    {
        var added = after._entries.Keys.Except(_entries.Keys, StringComparer.OrdinalIgnoreCase).OrderBy(k => k).ToList();
        var removed = _entries.Keys.Except(after._entries.Keys, StringComparer.OrdinalIgnoreCase).OrderBy(k => k).ToList();
        var changed = _entries
            .Where(pair => after._entries.TryGetValue(pair.Key, out var value) && value != pair.Value)
            .Select(pair => pair.Key)
            .OrderBy(k => k)
            .ToList();

        if (added.Count > 0 || removed.Count > 0 || changed.Count > 0)
        {
            Assert.Fail(
                "The folder changed. Added: [" + string.Join(", ", added) + "]. Removed: ["
                + string.Join(", ", removed) + "]. Changed: [" + string.Join(", ", changed) + "].");
        }
    }

    private static bool IsExcluded(string relative, string[] prefixes) =>
        prefixes.Any(prefix => relative.Equals(prefix, StringComparison.OrdinalIgnoreCase)
            || relative.StartsWith(prefix + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase));
}
