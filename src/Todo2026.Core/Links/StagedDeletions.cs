namespace Todo2026.Core.Links;

// RED skeleton (plan 05-17 Task 1): compiles, stages nothing.
public sealed class StagedDeletions : IEquatable<StagedDeletions>
{
    public static StagedDeletions Empty { get; } = new();

    public IReadOnlyList<string> Keys { get; } = [];

    public StagedDeletions Add(string relativeTarget) => this;

    public bool Contains(string relativeTarget) => Keys.Contains(relativeTarget);

    public bool Equals(StagedDeletions? other) => ReferenceEquals(this, other);

    public override bool Equals(object? obj) => Equals(obj as StagedDeletions);

    public override int GetHashCode() => 0;
}
