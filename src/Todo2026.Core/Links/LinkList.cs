namespace Todo2026.Core.Links;

// One LINK of an ITEM PAGE draft: the caption and the target exactly as they will be stored (entity-model "LINK"; D-02 verbatim).
public sealed record LinkDraft(string Caption, string Target);

// The ordered LINKs of an ITEM PAGE draft (ITEM-11, ITEM-15, D-14). An immutable value: two lists are equal when they hold the
// same LINKs in the same order, captions and targets compared ordinally, so a draft that did not change compares equal to its
// baseline. Duplicates are allowed (Add LINK to ITEM, Additional Information), so there is no lookup by key: every operation
// works by position. Every operation returns a new list, or this very list when nothing changes.
public sealed class LinkList : IEquatable<LinkList>
{
    public static LinkList Empty { get; } = new([]);

    private LinkList(LinkDraft[] items) => Items = items;

    public IReadOnlyList<LinkDraft> Items { get; }

    public int Count => Items.Count;

    public static LinkList From(IEnumerable<LinkDraft> links)
    {
        ArgumentNullException.ThrowIfNull(links);
        var list = links.ToArray();
        if (list.Any(link => link is null))
        {
            throw new ArgumentException("A LINK list cannot hold a null entry.", nameof(links));
        }

        return list.Length == 0 ? Empty : new LinkList(list);
    }

    // The LINK goes to the end (ITEM-11 3); an identical LINK already in the list is appended all the same.
    public LinkList Add(LinkDraft link)
    {
        ArgumentNullException.ThrowIfNull(link);
        return new LinkList([.. Items, link]);
    }

    public bool Equals(LinkList? other) =>
        other is not null && Items.Count == other.Items.Count && Items.Zip(other.Items).All(pair => Same(pair.First, pair.Second));

    public override bool Equals(object? obj) => Equals(obj as LinkList);

    public override int GetHashCode()
    {
        var hash = new HashCode();
        foreach (var link in Items)
        {
            hash.Add(link.Caption, StringComparer.Ordinal);
            hash.Add(link.Target, StringComparer.Ordinal);
        }

        return hash.ToHashCode();
    }

    private static bool Same(LinkDraft a, LinkDraft b) =>
        string.Equals(a.Caption, b.Caption, StringComparison.Ordinal) && string.Equals(a.Target, b.Target, StringComparison.Ordinal);
}
