using System.Globalization;

namespace Todo2026.Core.Tags;

// WCAG 2.x relative luminance and contrast ratio, and the badge text color rule of ui-ux-specs 1.2: a TAG badge shows
// whichever of the two text colors reads better on the TAG color. Pure arithmetic, no WPF: the two candidate colors come
// from the caller (the App reads them from the design tokens), never from literals here.
public static class TagContrast
{
    public static double Luminance(byte r, byte g, byte b) =>
        (0.2126 * Linearize(r)) + (0.7152 * Linearize(g)) + (0.0722 * Linearize(b));

    // Accepts exactly "#RRGGBB" (any hex case).
    public static double Luminance(string hex)
    {
        var (r, g, b) = Parse(hex);
        return Luminance(r, g, b);
    }

    // (lighter + 0.05) / (darker + 0.05): 1 for equal luminances, 21 for white on black. Symmetric.
    public static double Ratio(double l1, double l2) =>
        (Math.Max(l1, l2) + 0.05) / (Math.Min(l1, l2) + 0.05);

    // The candidate with the higher contrast against the TAG color; the first one (TextPrimary) on a tie.
    public static string PickTextColor(string tagHex, string textPrimaryHex, string surfaceRaisedHex)
    {
        var tag = Luminance(tagHex);
        var primary = Ratio(tag, Luminance(textPrimaryHex));
        var raised = Ratio(tag, Luminance(surfaceRaisedHex));
        return raised > primary ? surfaceRaisedHex : textPrimaryHex;
    }

    private static double Linearize(byte channel)
    {
        var c = channel / 255.0;
        return c <= 0.03928 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
    }

    private static (byte R, byte G, byte B) Parse(string hex)
    {
        // AllowHexSpecifier alone admits neither a sign nor whitespace, so six hex digits is all that can pass.
        if (hex is not { Length: 7 } || hex[0] != '#'
            || !int.TryParse(hex.AsSpan(1), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var rgb))
        {
            throw new FormatException($"'{hex}' is not a #RRGGBB color.");
        }

        return ((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb);
    }
}
