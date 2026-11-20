using Todo2026.Core.Domain;

namespace Todo2026.Core.Tags;

// The "#..." token under the caret: where it starts, how long it is (from "#" to the next whitespace or the end)
// and the text typed between the "#" and the caret.
public readonly record struct TagToken(int Start, int Length, string Prefix);

// TAG name suggestions shared by the BACKLOG filter field (Filter BACKLOG 1a) and the ITEM PAGE tag bar (Add TAG to ITEM).
public static class TagSuggestions
{
    // The names that start with the typed prefix, ignoring case and surrounding whitespace (Tag.KeyOf), sorted
    // alphabetically ignoring case. An empty prefix returns every name. The prefix carries no leading "#": callers strip it.
    public static IReadOnlyList<string> Match(IEnumerable<string> names, string prefix)
    {
        ArgumentNullException.ThrowIfNull(names);
        ArgumentNullException.ThrowIfNull(prefix);

        var key = Tag.KeyOf(prefix);
        return
        [
            .. names
                .Where(name => Tag.KeyOf(name).StartsWith(key, StringComparison.Ordinal))
                .OrderBy(name => name, StringComparer.InvariantCultureIgnoreCase)
                .ThenBy(name => name, StringComparer.Ordinal),
        ];
    }

    // The "#" token the caret sits in: a "#" at the start of the text or after whitespace, with no whitespace between
    // it and the caret. A "#" inside a word ("C#") or a caret before the "#" is no token (same rule as FilterQuery).
    public static bool TryGetTagToken(string text, int caret, out TagToken token)
    {
        ArgumentNullException.ThrowIfNull(text);
        token = default;
        if (caret < 0 || caret > text.Length)
        {
            return false;
        }

        var start = caret;
        while (start > 0 && !char.IsWhiteSpace(text[start - 1]))
        {
            start--;
        }

        if (start >= caret || text[start] != '#')
        {
            return false;
        }

        var end = caret;
        while (end < text.Length && !char.IsWhiteSpace(text[end]))
        {
            end++;
        }

        token = new TagToken(start, end - start, text[(start + 1)..caret]);
        return true;
    }

    // Replaces the token by "#name" and makes sure one space follows it; the caret ends after that space.
    public static (string Text, int Caret) Complete(string text, TagToken token, string name)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(name);

        var before = text[..token.Start];
        var after = text[(token.Start + token.Length)..];
        var inserted = "#" + name;
        var hasSpace = after.Length > 0 && char.IsWhiteSpace(after[0]);
        var separator = hasSpace ? "" : " ";
        var caret = before.Length + inserted.Length + 1;
        return (before + inserted + separator + after, caret);
    }
}
