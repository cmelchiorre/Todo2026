using Todo2026.Core.Domain;

namespace Todo2026.Core.Archive;

// The ARCHIVE order (Show ARCHIVE PAGE, ARCH-01): ArchivedDate most recent first, then CreatedDate most recent first. Both are
// dates without a time, so ties are frequent; the Id is the last key, so two ITEMs archived and created on the same days keep
// one deterministic order on every refresh (06-RESEARCH assumption A5). Nothing is merged or dropped.
public static class ArchiveOrdering
{
    public static IReadOnlyList<Item> Order(IEnumerable<Item> items) =>
        [.. items
            .OrderByDescending(item => item.ArchivedDate)
            .ThenByDescending(item => item.CreatedDate)
            .ThenBy(item => item.Id)];
}
