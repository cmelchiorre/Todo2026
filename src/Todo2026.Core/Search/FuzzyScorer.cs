using System.Globalization;
using System.Text;

namespace Todo2026.Core.Search;

// The single fuzzy scorer of the BACKLOG filter (architectural-decisions 1.2 and 1.4a): hand-written, no index, no library.
public static class FuzzyScorer
{
    // The constants block (INTEG-04). The spec fixes only the ordering Title > Description >= Contents and the
    // intent of the threshold and the edit table; the values below are the tuned ones (research assumption A5).
    public const double TokenThreshold = 0.70;

    public const double TitleWeight = 1.00;

    public const double DescriptionWeight = 0.85;

    public const double ContentsWeight = 0.70;

    // Tokens up to this length must match exactly (or as prefix/substring); up to MediumTokenMaxLength one edit is
    // allowed; longer tokens allow two.
    public const int ShortTokenMaxLength = 3;

    public const int MediumTokenMaxLength = 7;

    private const int LongTokenEdits = 2;

    // Lowercase, strip diacritics, split on every code point that is not a letter or a digit (1.4a Normalization).
    public static IReadOnlyList<string> Tokenize(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return [];
        }

        var lowered = text.ToLowerInvariant();
        string decomposed;
        try
        {
            decomposed = lowered.Normalize(NormalizationForm.FormD);
        }
        catch (ArgumentException)
        {
            // Invalid Unicode (a lone surrogate) cannot be decomposed; diacritics stay, the text is still searchable.
            decomposed = lowered;
        }

        List<string> tokens = [];
        StringBuilder current = new();
        // By code point, not by UTF-16 unit: a letter outside the Basic Multilingual Plane is two units that are no letters alone
        // (D-30, Phase 4 review IN-05). An unpaired surrogate is read as U+FFFD, which is a separator.
        foreach (var rune in decomposed.EnumerateRunes())
        {
            if (Rune.GetUnicodeCategory(rune) == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            if (Rune.IsLetterOrDigit(rune))
            {
                current.Append(rune.ToString());
            }
            else if (current.Length > 0)
            {
                tokens.Add(current.ToString());
                current.Clear();
            }
        }

        if (current.Length > 0)
        {
            tokens.Add(current.ToString());
        }

        return tokens;
    }

    // The edit distance a token of this length may differ by: short tokens must match exactly (typos only for longer words).
    public static int AllowedEdits(int length) =>
        length <= ShortTokenMaxLength ? 0 : length <= MediumTokenMaxLength ? 1 : LongTokenEdits;

    // The score of one query token against one field token: 1.0 for a prefix or substring, the similarity for a
    // few edits, 0 otherwise.
    public static double Token(string query, string target)
    {
        if (target.Contains(query, StringComparison.Ordinal))
        {
            return 1.0;
        }

        var allowed = AllowedEdits(query.Length);
        if (allowed == 0 || Math.Abs(query.Length - target.Length) > allowed)
        {
            return 0;
        }

        var distance = Distance(query, target, allowed);
        if (distance > allowed)
        {
            return 0;
        }

        var similarity = 1.0 - ((double)distance / Math.Max(query.Length, target.Length));
        return similarity >= TokenThreshold ? similarity : 0;
    }

    // The score of a whole field: every query token needs a match (best field token), the result is their average,
    // independent of word order (1.4a Word order).
    public static double Field(IReadOnlyList<string> queryTokens, IReadOnlyList<string> fieldTokens)
    {
        if (queryTokens.Count == 0 || fieldTokens.Count == 0)
        {
            return 0;
        }

        var sum = 0.0;
        foreach (var query in queryTokens)
        {
            var best = 0.0;
            foreach (var target in fieldTokens)
            {
                best = Math.Max(best, Token(query, target));
                if (best >= 1.0)
                {
                    break;
                }
            }

            if (best < TokenThreshold)
            {
                return 0;
            }

            sum += best;
        }

        return sum / queryTokens.Count;
    }

    // The ITEM score: the best weighted field score; above 0 means the ITEM matches (1.4a Ranking).
    public static double Item(IReadOnlyList<string> queryTokens, SearchableItem item)
    {
        var title = TitleWeight * Field(queryTokens, Tokenize(item.Title));
        var description = DescriptionWeight * Field(queryTokens, Tokenize(item.Description));
        var contents = ContentsWeight * Field(queryTokens, Tokenize(item.ContentsText));
        return Math.Max(title, Math.Max(description, contents));
    }

    // Optimal string alignment (Damerau-Levenshtein with adjacent transpositions). Gives up as soon as every cell of a
    // row exceeds the limit and then returns limit + 1, which bounds the work per pair (threat T-4-07).
    private static int Distance(string a, string b, int limit)
    {
        var previousPrevious = new int[b.Length + 1];
        var previous = new int[b.Length + 1];
        var current = new int[b.Length + 1];
        for (var j = 0; j <= b.Length; j++)
        {
            previous[j] = j;
        }

        for (var i = 1; i <= a.Length; i++)
        {
            current[0] = i;
            var rowMinimum = current[0];
            for (var j = 1; j <= b.Length; j++)
            {
                var cost = a[i - 1] == b[j - 1] ? 0 : 1;
                var value = Math.Min(Math.Min(previous[j] + 1, current[j - 1] + 1), previous[j - 1] + cost);
                if (i > 1 && j > 1 && a[i - 1] == b[j - 2] && a[i - 2] == b[j - 1])
                {
                    value = Math.Min(value, previousPrevious[j - 2] + 1);
                }

                current[j] = value;
                rowMinimum = Math.Min(rowMinimum, value);
            }

            if (rowMinimum > limit)
            {
                return limit + 1;
            }

            (previousPrevious, previous, current) = (previous, current, previousPrevious);
        }

        return previous[b.Length];
    }
}
