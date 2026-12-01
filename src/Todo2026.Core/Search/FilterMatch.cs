using Todo2026.Core.Domain;

namespace Todo2026.Core.Search;

// The one matching rule shared by the BACKLOG and the ARCHIVE filter (Filter BACKLOG step 3, Filter ARCHIVE step 3, D-07,
// architectural-decisions 1.3): TAG tokens narrow with AND, compared by Tag.KeyOf; free text is scored on its tokens only.
internal static class FilterMatch
{
    // The keys of the TAG tokens of the query. The comparison is done in memory with Tag.KeyOf: the store collation is ordinal.
    public static IReadOnlyCollection<string> WantedKeys(FilterQuery query) => [.. query.Tags.Select(Tag.KeyOf)];

    // True when the carried names include every wanted key. A token naming no carried name matches nothing, and a token that is
    // only a prefix of a name is not that name.
    public static bool Carries(IEnumerable<string> carriedNames, IReadOnlyCollection<string> wantedKeys)
    {
        if (wantedKeys.Count == 0)
        {
            return true;
        }

        var carried = carriedNames.Select(Tag.KeyOf).ToHashSet(StringComparer.Ordinal);
        return wantedKeys.All(carried.Contains);
    }

    // The free-text tokens to score. A query of only punctuation has none and is treated like no free text (Pitfall 12).
    public static IReadOnlyList<string> ScorableTokens(FilterQuery query) =>
        query.HasFreeText ? FuzzyScorer.Tokenize(query.FreeText) : [];
}
