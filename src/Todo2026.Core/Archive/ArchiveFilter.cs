using Todo2026.Core.Contents;
using Todo2026.Core.Domain;
using Todo2026.Core.Search;

namespace Todo2026.Core.Archive;

// The two sort choices of the ARCHIVE (Filter ARCHIVE step 4, Archive.SortBy).
public enum ArchiveSort
{
    ArchiveDate,
    Relevance,
}

// One ARCHIVED ITEM the criteria select, with its fuzzy score (0 when the criteria carry no free text).
public sealed record ArchiveMatch(Item Item, double Score);

// The ARCHIVE filter (Filter ARCHIVE, ARCH-04, D-07): the same TAG-token and free-text rule as the BACKLOG (FilterMatch,
// FuzzyScorer), then the ARCHIVE's own sort. It reads the materialized ITEMs it is given and writes nothing (T-06-20).
public static class ArchiveFilter
{
    // True when the criteria carry free text that can be scored: only then is Relevance selectable and the relevance tie-break
    // of the Archive date sort used. A query of only punctuation has no such text (Pitfall 12).
    public static bool HasScorableText(FilterQuery? query) => query is not null && FilterMatch.ScorableTokens(query).Count > 0;

    // The ITEMs the criteria select, with their scores, in no particular order. No query (or an empty one) selects every ITEM.
    // The Contents are read as plain text, links excluded (architectural-decisions 1.4), never as a FlowDocument.
    public static IReadOnlyList<ArchiveMatch> Evaluate(IReadOnlyList<Item> archive, FilterQuery? query)
    {
        ArgumentNullException.ThrowIfNull(archive);
        if (query is null)
        {
            return [.. archive.Select(item => new ArchiveMatch(item, 0))];
        }

        // ARCHIVED ITEMs keep TAG names whose TAG may no longer exist; the token matches the carried name all the same (3a).
        var wanted = FilterMatch.WantedKeys(query);
        var candidates = archive.Where(item => FilterMatch.Carries(item.Tags, wanted));

        var tokens = FilterMatch.ScorableTokens(query);
        if (tokens.Count == 0)
        {
            return [.. candidates.Select(item => new ArchiveMatch(item, 0))];
        }

        return
        [
            .. candidates
                .Select(item => new ArchiveMatch(item, FuzzyScorer.Item(tokens, SearchableItem.From(item, ContentsXaml.ToPlainText(item.Contents)))))
                .Where(match => match.Score > 0),
        ];
    }

    // The names the "#" suggestions of the ARCHIVE filter offer (Filter ARCHIVE 1a): the existing TAGs, then the TAG names carried
    // by ARCHIVED ITEMs, each once by Tag.KeyOf. The TAGs come first, so a name that has a TAG is offered with the TAG's spelling.
    public static IReadOnlyList<string> SuggestionNames(IEnumerable<Tag> tags, IEnumerable<Item> archive)
    {
        ArgumentNullException.ThrowIfNull(tags);
        ArgumentNullException.ThrowIfNull(archive);

        HashSet<string> seen = new(StringComparer.Ordinal);
        List<string> names = [];
        foreach (var name in tags.Select(tag => tag.Name).Concat(archive.SelectMany(item => item.Tags)))
        {
            if (seen.Add(Tag.KeyOf(name)))
            {
                names.Add(name);
            }
        }

        return names;
    }

    // The ITEMs to show, in the order of the sort choice (Filter ARCHIVE steps 3 and 4).
    public static IReadOnlyList<Item> Apply(IReadOnlyList<Item> archive, FilterQuery? query, ArchiveSort sort) =>
        ArchiveOrdering.Sort(Evaluate(archive, query), sort, HasScorableText(query));
}
