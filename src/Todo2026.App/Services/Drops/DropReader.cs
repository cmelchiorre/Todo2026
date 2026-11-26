using System.IO;
using System.Windows;

namespace Todo2026.App.Services.Drops;

// Reads a drop on the Links control (Add LINK to ITEM (Drag and Drop); ITEM-12, INTEG-02, D-09). Concrete and static: there is
// one implementation (architectural-decisions 1.3, no premature interface). Read and Inspect never throw: a data object comes from
// another process and may hold anything, so any failure is a refusal (T-5-21). No network access, ever (D-09).
public static class DropReader
{
    // The drop itself. Called synchronously inside Drop: the OLE data object is valid only while Drop runs (INTEG-02).
    public static DropResult Read(IDataObject data)
    {
        ArgumentNullException.ThrowIfNull(data);
        try
        {
            return ReadFileDrop(data) ?? new DropResult.Rejected(DropRejection.Unsupported);
        }
#pragma warning disable CA1031 // Any failure of a foreign data object is a refused drop, never a crash (T-5-21).
        catch (Exception)
#pragma warning restore CA1031
        {
            return new DropResult.Rejected(DropRejection.Unsupported);
        }
    }

    // The drag feedback (D-10, D-18), from the same rules as Read without touching the disk.
    public static DropCheck Inspect(IDataObject data)
    {
        ArgumentNullException.ThrowIfNull(data);
        try
        {
            if (FileDropPaths(data) is { } paths)
            {
                return paths.Length == 1 ? DropCheck.Acceptable : DropCheck.Rejectable;
            }

            return DropCheck.Nothing;
        }
#pragma warning disable CA1031 // Unreadable data is no drop at all.
        catch (Exception)
#pragma warning restore CA1031
        {
            return DropCheck.Nothing;
        }
    }

    // INTEG-02: the standard Windows file drop (CF_HDROP) is a string[] of full paths from Explorer and any other file source
    // (research Pattern 4). Exactly one path is accepted; the folder check decides the kind. Null when the drop has no FileDrop.
    private static DropResult? ReadFileDrop(IDataObject data)
    {
        if (FileDropPaths(data) is not { } paths)
        {
            return null;
        }

        if (paths.Length != 1 || string.IsNullOrWhiteSpace(paths[0]))
        {
            return new DropResult.Rejected(DropRejection.NotSingle);
        }

        var full = Path.GetFullPath(paths[0]);
        return new DropResult.LocalItem(full, Directory.Exists(full));
    }

    public static IReadOnlyList<string> VirtualFileNames(IDataObject data) => data is null ? [] : [];

    private static string[]? FileDropPaths(IDataObject data) =>
        data.GetDataPresent(DataFormats.FileDrop) ? data.GetData(DataFormats.FileDrop) as string[] : null;
}
