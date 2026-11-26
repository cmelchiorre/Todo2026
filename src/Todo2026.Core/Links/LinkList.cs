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

    // The LINK at index becomes the given one, at the same position (Edit LINK, ITEM-15). An equal LINK is no change: this very
    // list comes back, so the draft stays equal to its baseline (Edit LINK 3c).
    public LinkList Replace(int index, LinkDraft link)
    {
        ArgumentNullException.ThrowIfNull(link);
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, Items.Count);
        if (Same(Items[index], link))
        {
            return this;
        }

        var items = Items.ToArray();
        items[index] = link;
        return new LinkList(items);
    }

    // Order LINKS (ITEM-17, D-07): the LINK at `from` ends at `target` of the RESULTING list (zero-based, clamped to the list, the
    // rule of TagList.Move). It is chosen by position, so with duplicates only that entry changes place. A result equal to this
    // list (a drop where it was, two identical LINKs swapping) is no change: this very list comes back (Order LINKS 1a).
    public LinkList Move(int from, int target)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(from);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(from, Items.Count);
        var rest = Items.Where((_, position) => position != from).ToList();
        rest.Insert(Math.Clamp(target, 0, rest.Count), Items[from]);
        var moved = new LinkList([.. rest]);
        return moved.Equals(this) ? this : moved;
    }

    // Remove LINK from ITEM (ITEM-16): the LINK at index leaves the list, the gap closes and the others keep their order. It is
    // chosen by position, so with duplicates only that entry goes. Removing the last LINK gives Empty, a valid list to save.
    public LinkList RemoveAt(int index)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, Items.Count);
        return From(Items.Where((_, position) => position != index));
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
