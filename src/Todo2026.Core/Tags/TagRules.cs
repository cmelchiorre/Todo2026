using System.Buffers;
using System.Globalization;
using System.Text;

namespace Todo2026.Core.Tags;

// The name and color rules of a TAG (entity-model §2.2, Create new TAG 3b), checked in Core before any write (ASVS V5).
// The message constants are the single source of the dialog texts.
public static class TagRules
{
    public const string NameRequired = "Enter a name.";
    public const string NoSpaces = "Spaces are not allowed.";
    public const string NoControlCharacters = "Control characters are not allowed.";
    public const string NameTooLong = "A TAG name can have at most 100 characters.";
    public const string NameTaken = "A TAG with this name already exists.";
    public const string ColorFormat = "Enter a color as #RRGGBB.";
    public const string NoInvisibleCharacters = "Invisible characters are not allowed.";

    // The unique NameKey index stores the key; LiteDB index keys are limited in size, so an unbounded name would
    // surface as a raw store failure instead of a message the USER can act on.
    public const int MaxNameLength = 100;

    private const int ColorLength = 7;

    // Null when the name is valid, otherwise the one message to show.
    public static string? NameError(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return NameRequired;
        }

        if (name.Any(char.IsWhiteSpace))
        {
            return NoSpaces;
        }

        if (name.Any(char.IsControl))
        {
            return NoControlCharacters;
        }

        return name.Length > MaxNameLength ? NameTooLong : null;
    }

    // The rules of a name the USER types: a new TAG, a rename, a name added in the tag bar (D-30, Phase 4 review IN-02). On top
    // of NameError, an invisible format character (Unicode category Cf: zero-width, bidirectional marks and overrides, the
    // byte order mark) or a surrogate that is not half of a valid pair is refused, so no new name can look like another one or
    // reorder a badge. NameError alone stays the rule of stored data: a name stored before this rule keeps working for display,
    // filtering, recoloring, saving an ITEM and Reopen (RESEARCH Pitfall 11).
    public static string? NewNameError(string? name)
    {
        if (NameError(name) is { } error)
        {
            return error;
        }

        // Read as Unicode scalar values, so a valid pair is one character (a Cf character outside the BMP, like the tag
        // characters from U+E0001, is caught too) and a lone surrogate is invalid data.
        var rest = name.AsSpan();
        while (!rest.IsEmpty)
        {
            if (Rune.DecodeFromUtf16(rest, out var rune, out var consumed) != OperationStatus.Done
                || Rune.GetUnicodeCategory(rune) == UnicodeCategory.Format)
            {
                return NoInvisibleCharacters;
            }

            rest = rest[consumed..];
        }

        return null;
    }

    // " #e3ebfb " becomes "#E3EBFB"; anything that is not '#' plus six hexadecimal digits gives null.
    public static string? NormalizeColor(string? text)
    {
        var trimmed = text?.Trim();
        if (trimmed is not { Length: ColorLength } || trimmed[0] != '#' || !trimmed.Skip(1).All(char.IsAsciiHexDigit))
        {
            return null;
        }

        return trimmed.ToUpperInvariant();
    }
}
