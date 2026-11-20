namespace Todo2026.Core.Search;

// The BACKLOG filter (BKLG-11, use case Filter BACKLOG): free text ranks, ties keep the current ordering.
public static class BacklogFilter
{
    // The ids to show, in display order. The given list is the current BACKLOG ordering; it is never reordered
    // except by score, and equal scores keep their relative position because OrderByDescending is stable.
    public static IReadOnlyList<Guid> Apply(IReadOnlyList<SearchableItem> ordered, FilterQuery query)
    {
        ArgumentNullException.ThrowIfNull(ordered);
        ArgumentNullException.ThrowIfNull(query);

        // A query of only punctuation has no tokens to score and is treated like no free text.
        var queryTokens = query.HasFreeText ? FuzzyScorer.Tokenize(query.FreeText) : [];
        if (queryTokens.Count == 0)
        {
            return [.. ordered.Select(item => item.Id)];
        }

        return
        [
            .. ordered
                .Select(item => (item.Id, Score: FuzzyScorer.Item(queryTokens, item)))
                .Where(scored => scored.Score > 0)
                .OrderByDescending(scored => scored.Score)
                .Select(scored => scored.Id),
        ];
    }
}
