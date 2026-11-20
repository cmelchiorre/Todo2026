namespace Todo2026.Core.Tags;

// The "#..." token under the caret: where it starts, how long it is (from "#" to the next whitespace or the end)
// and the text typed between the "#" and the caret.
public readonly record struct TagToken(int Start, int Length, string Prefix);

// TAG name suggestions shared by the BACKLOG filter field (Filter BACKLOG 1a) and the ITEM PAGE tag bar (Add TAG to ITEM).
public static class TagSuggestions
{
    // Skeleton for the RED run.
    public static IReadOnlyList<string> Match(IEnumerable<string> names, string prefix) => [];

    public static bool TryGetTagToken(string text, int caret, out TagToken token)
    {
        token = default;
        return false;
    }

    public static (string Text, int Caret) Complete(string text, TagToken token, string name) => (text, 0);
}
