using System.Diagnostics.CodeAnalysis;

namespace Todo2026.Core.Settings;

// A Data Path target that passed the 2a checks. CreatedFolder is true when the check created the folder; CreatedRoot is then
// the topmost folder it created (a nested target can create several), so RemoveCreatedFolder can take them all back.
public sealed record DataPathTarget(string FullPath, bool CreatedFolder)
{
    public string? CreatedRoot { get; init; }
}

// Change Data Path 2a (D-25): the typed text must be a valid folder path that can be created and written. Testable without UI;
// nothing here touches settings.yaml or a data store.
public static class DataPathChange
{
    public const string BlankCause = "the Data Path is blank";
    public const string DevicePathCause = "device paths are not allowed as a Data Path";
    public const string InvalidPathCause = "the path is not a valid folder path";
    public const string NotAFolderCause = "the path points to a file, not a folder";
    public const string CannotCreateCause = "the folder cannot be created";
    public const string CannotWriteCause = "Todo2026 cannot write in this folder";
    public const string SameFolderCause = "the new folder is the current Data Path";
    public const string InsideCause = "the new folder is inside the current Data Path";
    public const string HoldsDataCause = "the new folder already contains data of Todo2026";

    // RED skeleton (plan 06-10 Task 2).
    public static string? CheckTarget(string currentFullPath, string targetFullPath, bool currentAvailable) => null;

    // Device and NT namespace prefixes, compared after the separators are normalized to '\' (01-SECURITY W1): "\\.\" and "\\?\"
    // also cover "//./" and "//?/".
    private static readonly string[] DevicePrefixes = [@"\\.\", @"\\?\", @"\??\"];

    public static bool TryPrepareTarget(
        string? input,
        string baseDirectory,
        [NotNullWhen(true)] out DataPathTarget? target,
        out string cause)
    {
        target = null;
        var text = input?.Trim();
        if (string.IsNullOrEmpty(text))
        {
            cause = BlankCause;
            return false;
        }

        if (IsDevicePath(text))
        {
            cause = DevicePathCause;
            return false;
        }

        if (!DataPathValidator.TryValidate(text, out var problem))
        {
            cause = problem;
            return false;
        }

        string fullPath;
        try
        {
            fullPath = Path.TrimEndingDirectorySeparator(Path.GetFullPath(DataPathResolver.Resolve(text, baseDirectory)));
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            cause = InvalidPathCause;
            return false;
        }

        if (IsDevicePath(fullPath))
        {
            cause = DevicePathCause;
            return false;
        }

        if (File.Exists(fullPath))
        {
            cause = NotAFolderCause;
            return false;
        }

        string? createdRoot = null;
        if (!Directory.Exists(fullPath))
        {
            // Pitfall 20/21: startup never creates a configured folder, so the switch must find it in place. Remember the topmost
            // missing ancestor before creating, so a cancelled or failed change can remove exactly what was created.
            createdRoot = TopmostMissing(fullPath);
            try
            {
                Directory.CreateDirectory(fullPath);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
            {
                cause = CannotCreateCause;
                return false;
            }
        }

        var prepared = new DataPathTarget(fullPath, createdRoot is not null) { CreatedRoot = createdRoot };
        if (!CanWrite(fullPath))
        {
            RemoveCreatedFolder(prepared);
            cause = CannotWriteCause;
            return false;
        }

        target = prepared;
        cause = string.Empty;
        return true;
    }

    // Takes back the folders TryPrepareTarget created, deepest first, and only while they are empty. A folder that existed
    // before is never deleted (it may hold the USER's unrelated files). Best effort.
    public static void RemoveCreatedFolder(DataPathTarget target)
    {
        if (!target.CreatedFolder)
        {
            return;
        }

        var stop = target.CreatedRoot ?? target.FullPath;
        for (var folder = target.FullPath; folder is not null; folder = Path.GetDirectoryName(folder))
        {
            try
            {
                if (!Directory.Exists(folder) || Directory.EnumerateFileSystemEntries(folder).Any())
                {
                    return;
                }

                Directory.Delete(folder, recursive: false);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                return;
            }

            if (string.Equals(folder, stop, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }
        }
    }

    private static bool IsDevicePath(string path)
    {
        var normalized = path.Replace('/', '\\');
        return Array.Exists(DevicePrefixes, prefix => normalized.StartsWith(prefix, StringComparison.Ordinal));
    }

    private static string TopmostMissing(string fullPath)
    {
        var topmost = fullPath;
        for (var parent = Path.GetDirectoryName(fullPath); parent is not null && !Directory.Exists(parent); parent = Path.GetDirectoryName(parent))
        {
            topmost = parent;
        }

        return topmost;
    }

    // Write-and-delete probe: opening with DeleteOnClose needs the delete right, so a successful open proves both.
    private static bool CanWrite(string folder)
    {
        var probe = Path.Combine(folder, ".todo2026-probe-" + Guid.NewGuid().ToString("N") + ".tmp");
        try
        {
            using var stream = new FileStream(probe, FileMode.CreateNew, FileAccess.Write, FileShare.None, 1, FileOptions.DeleteOnClose);
            stream.WriteByte(0);
            stream.Flush();
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}
