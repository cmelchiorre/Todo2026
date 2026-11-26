namespace Todo2026.Core.Links;

// The managed files a draft will delete at Save (D-24; Remove LINK from ITEM 2a.2a): "Delete file and remove link" stages the
// file of the removed LINK here, and only Save deletes it, after the commit (plan 05-09; D-26: the edit service never deletes).
//
// Why it lives in the draft snapshot and not beside it: the page history restores whole drafts, and Undo Last Change says the
// Undo of a removal also undoes "the staging of a LINK removal". With the staging inside the draft value, a page Undo of the step
// "Remove LINK '<caption>'" brings the LINK back AND unstages its file, Redo stages it again, Discard drops it with the draft, and
// HasChanges (draft != baseline) counts it as an unsaved change (Close ITEM PAGE 2).
//
// An immutable set keyed by ManagedPath.Normalize: only a managed file (inside Files\) can be staged (T-5-22), the same file
// spelled another way is staged once (case, separators, dot segments), and the keys keep the order they were staged in. Two sets
// are equal when they hold the same keys in the same order, compared ignoring case. Every operation returns a new set, or this
// very set when nothing changes.
public sealed class StagedDeletions : IEquatable<StagedDeletions>
{
    public static StagedDeletions Empty { get; } = new([]);

    private readonly string[] _keys;

    private StagedDeletions(string[] keys) => _keys = keys;

    // The staged files as ManagedPath.Normalize keys (Files\2026\11\a.eml), in the order they were staged.
    public IReadOnlyList<string> Keys => _keys;

    // Stages the managed file the relative target names. A text that is not a managed file, or a file already staged, is no change.
    public StagedDeletions Add(string relativeTarget)
    {
        var key = ManagedPath.Normalize(relativeTarget);
        return key is null || Contains(key) ? this : new StagedDeletions([.. _keys, key]);
    }

    // True when the managed file the relative target names is staged (any spelling of it).
    public bool Contains(string relativeTarget) =>
        ManagedPath.Normalize(relativeTarget) is { } key && _keys.Contains(key, ManagedPath.KeyComparer);

    public bool Equals(StagedDeletions? other) =>
        other is not null && _keys.SequenceEqual(other._keys, ManagedPath.KeyComparer);

    public override bool Equals(object? obj) => Equals(obj as StagedDeletions);

    public override int GetHashCode()
    {
        var hash = new HashCode();
        foreach (var key in _keys)
        {
            hash.Add(key, ManagedPath.KeyComparer);
        }

        return hash.ToHashCode();
    }
}
