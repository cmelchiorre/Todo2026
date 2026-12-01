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

    // The order of the filtered ARCHIVE (Filter ARCHIVE step 4). Archive date: ArchivedDate most recent first, then, when the
    // criteria carry free text, the score, else CreatedDate; then CreatedDate and the Id. Relevance: the score, then ArchivedDate,
    // CreatedDate and the Id. Only the given matches are ordered, so a re-sort never re-evaluates the criteria (4b).
    public static IReadOnlyList<Item> Sort(IEnumerable<ArchiveMatch> matches, ArchiveSort sort, bool hasText)
    {
        ArgumentNullException.ThrowIfNull(matches);

        IOrderedEnumerable<ArchiveMatch> ordered = sort == ArchiveSort.Relevance
            ? matches.OrderByDescending(match => match.Score).ThenByDescending(match => match.Item.ArchivedDate)
            : matches.OrderByDescending(match => match.Item.ArchivedDate);
        if (sort == ArchiveSort.ArchiveDate && hasText)
        {
            ordered = ordered.ThenByDescending(match => match.Score);
        }

        return [.. ordered.ThenByDescending(match => match.Item.CreatedDate).ThenBy(match => match.Item.Id).Select(match => match.Item)];
    }
}
