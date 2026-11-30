namespace Todo2026.Core.Contents;

public enum ContentsBlockKind
{
    Paragraph,
    ListItem,
}

public sealed record ContentsRun(
    string Text, bool Bold, bool Italic, bool Underline, string? Foreground, string? Background, string? LinkTarget, bool IsLineBreak);

public sealed record ContentsBlock(ContentsBlockKind Kind, int ListLevel, string? Marker, IReadOnlyList<ContentsRun> Runs);

public sealed record ContentsDocument(IReadOnlyList<ContentsBlock> Blocks, bool WasRefused);

// RED skeleton (06-02 Task 1): the walk is not implemented yet.
public static class ContentsWalker
{
    public static ContentsDocument Walk(string xaml) => new([], false);

    public static string ToText(ContentsDocument document) => "";
}
