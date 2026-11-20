using Todo2026.Core.Domain;

namespace Todo2026.Core.Backlog;

// The ordered TAG names of an ITEM PAGE draft (entity-model §2.1 Tags). An immutable value: two lists are equal when they
// hold the same names in the same order, compared ordinally, so reordering is a change and typing a name back is not.
// Names are matched by Tag.KeyOf (ignoring case and surrounding whitespace). Every operation returns a new list, or this
// very list when nothing changes, so a draft that did not change compares equal to its baseline.
public sealed class TagList : IEquatable<TagList>
{
    public static TagList Empty { get; } = new([]);

    private TagList(string[] names) => Names = names;

    public IReadOnlyList<string> Names { get; }

    public static TagList From(IEnumerable<string> names)
    {
        ArgumentNullException.ThrowIfNull(names);
        var list = names.ToArray();
        return list.Length == 0 ? Empty : new TagList(list);
    }

    public bool Contains(string name) => IndexOf(name) >= 0;

    // The name goes to the end; a name already in the list (ignoring case) changes nothing.
    public TagList Add(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        return Contains(name) ? this : new TagList([.. Names, name]);
    }

    public TagList Remove(string name)
    {
        var index = IndexOf(name);
        return index < 0 ? this : From(Names.Where((_, position) => position != index));
    }

    // Moves the name so that it ends at targetIndex of the RESULTING list (zero-based, clamped to the list); no change when the
    // name is absent or already there.
    public TagList Move(string name, int targetIndex)
    {
        var index = IndexOf(name);
        if (index < 0)
        {
            return this;
        }

        var rest = Names.Where((_, position) => position != index).ToList();
        rest.Insert(Math.Clamp(targetIndex, 0, rest.Count), Names[index]);
        var moved = new TagList([.. rest]);
        return moved.Equals(this) ? this : moved;
    }

    public bool Equals(TagList? other) =>
        other is not null && Names.SequenceEqual(other.Names, StringComparer.Ordinal);

    public override bool Equals(object? obj) => Equals(obj as TagList);

    public override int GetHashCode()
    {
        var hash = new HashCode();
        foreach (var name in Names)
        {
            hash.Add(name, StringComparer.Ordinal);
        }

        return hash.ToHashCode();
    }

    private int IndexOf(string name)
    {
        var key = Tag.KeyOf(name);
        for (var i = 0; i < Names.Count; i++)
        {
            if (Tag.KeyOf(Names[i]) == key)
            {
                return i;
            }
        }

        return -1;
    }
}
