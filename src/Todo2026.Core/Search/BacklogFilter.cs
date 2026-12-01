namespace Todo2026.Core.Search;

// The BACKLOG filter (BKLG-11, use case Filter BACKLOG): TAG tokens narrow, free text ranks, ties keep the current ordering.
public static class BacklogFilter
{
    // The ids to show, in display order. The given list is the current BACKLOG ordering; it is never reordered
    // except by score, and equal scores keep their relative position because OrderByDescending is stable.
    public static IReadOnlyList<Guid> Apply(IReadOnlyList<SearchableItem> ordered, FilterQuery query)
    {
        ArgumentNullException.ThrowIfNull(ordered);
        ArgumentNullException.ThrowIfNull(query);

        // Active ITEMs carry only existing TAGs, so a token naming no TAG matches no ITEM without a lookup of the
        // global set. The TAG rule is the one FilterMatch shares with the ARCHIVE filter.
        var wanted = FilterMatch.WantedKeys(query);
        IEnumerable<SearchableItem> candidates = wanted.Count == 0
            ? ordered
            : ordered.Where(item => FilterMatch.Carries(item.Tags, wanted));

        // A query of only punctuation has no tokens to score and is treated like no free text.
        var queryTokens = FilterMatch.ScorableTokens(query);
        if (queryTokens.Count == 0)
        {
            return [.. candidates.Select(item => item.Id)];
        }

        return
        [
            .. candidates
                .Select(item => (item.Id, Score: FuzzyScorer.Item(queryTokens, item)))
                .Where(scored => scored.Score > 0)
                .OrderByDescending(scored => scored.Score)
                .Select(scored => scored.Id),
        ];
    }
}
