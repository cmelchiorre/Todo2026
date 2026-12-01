using Todo2026.Core.Domain;
using Todo2026.Core.Search;

namespace Todo2026.Core.Archive;

// The two sort choices of the ARCHIVE (Filter ARCHIVE step 4, Archive.SortBy).
public enum ArchiveSort
{
    ArchiveDate,
    Relevance,
}

// RED stub (plan 06-08 Task 1).
public static class ArchiveFilter
{
    public static IReadOnlyList<Item> Apply(IReadOnlyList<Item> archive, FilterQuery? query, ArchiveSort sort)
    {
        ArgumentNullException.ThrowIfNull(archive);
        _ = query;
        _ = sort;
        return [.. archive];
    }
}
