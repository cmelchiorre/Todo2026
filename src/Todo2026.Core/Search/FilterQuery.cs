namespace Todo2026.Core.Search;

// The parsed text of the BACKLOG filter field: TAG tokens ("#name") and the remaining free text.
public sealed record FilterQuery(IReadOnlyList<string> Tags, string FreeText)
{
    public bool HasFreeText => !string.IsNullOrWhiteSpace(FreeText);

    public bool IsEmpty => Tags.Count == 0 && !HasFreeText;

    // Skeleton for the RED run: everything is free text until Parse is implemented.
    public static FilterQuery Parse(string text) => new([], text);
}
