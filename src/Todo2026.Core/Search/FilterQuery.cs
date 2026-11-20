using System.Text.RegularExpressions;
using Todo2026.Core.Domain;

namespace Todo2026.Core.Search;

// The parsed text of the BACKLOG filter field: TAG tokens ("#name") and the remaining free text (Filter BACKLOG step 3).
public sealed partial record FilterQuery(IReadOnlyList<string> Tags, string FreeText)
{
    public bool HasFreeText => !string.IsNullOrWhiteSpace(FreeText);

    public bool IsEmpty => Tags.Count == 0 && !HasFreeText;

    // A "#" opens a TAG token only at the start of the text or after whitespace and needs at least one non-space
    // character after it, so "C#" and a lone "#" stay free text (P4-03). TAG names never contain spaces.
    public static FilterQuery Parse(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        try
        {
            List<string> tags = [];
            HashSet<string> seen = [];
            foreach (Match match in TagTokenRegex().Matches(text))
            {
                var name = match.Groups[1].Value;
                if (seen.Add(Tag.KeyOf(name)))
                {
                    tags.Add(name);
                }
            }

            var rest = TagTokenRegex().Replace(text, " ");
            return new FilterQuery(tags, string.Join(' ', rest.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)));
        }
        catch (RegexMatchTimeoutException)
        {
            // The pattern is linear, so the timeout is only a guard against hostile input (ASVS V5): the whole input
            // becomes free text and no TAG token is taken.
            return new FilterQuery([], text.Trim());
        }
    }

    [GeneratedRegex(@"(?<!\S)#(\S+)", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 100)]
    private static partial Regex TagTokenRegex();
}
