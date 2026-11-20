namespace Todo2026.Core.Search;

// The BACKLOG filter (BKLG-11): TAG tokens narrow, free text ranks.
public static class BacklogFilter
{
    // Skeleton for the RED run: nothing matches until Apply is implemented.
    public static IReadOnlyList<Guid> Apply(IReadOnlyList<SearchableItem> ordered, FilterQuery query) => [];
}
