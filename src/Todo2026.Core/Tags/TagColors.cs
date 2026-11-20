using System.Globalization;

namespace Todo2026.Core.Tags;

// The TAG color palette (D-OPEN-2). It is C# data on purpose: DesignTokenTests pins Tokens.xaml to the 13 UI colors and
// forbids a hex value in any view or style, so the palette can live in neither. It reaches XAML only through bindings.
//
// Every entry is either deep (relative luminance <= 0.10, white text) or light (>= 0.45, dark text), so the badge text rule
// of ui-ux-specs 1.2 always lands far from the weak band around luminance 0.228 where neither text color reaches a
// readable contrast (research Pitfall 9). The neutral badge color of a name with no TAG is never offered: a real TAG must
// stay distinguishable from a missing one (P4-08). Pinned by TagColorsTests.
public static class TagColors
{
    public static IReadOnlyList<string> Palette { get; } =
    [
        // Soft pastels.
        "#C9D6F5", // lavender blue
        "#BFE3F5", // sky
        "#C5EBE6", // aqua
        "#BFEBD3", // mint
        "#CFE3C2", // sage
        "#FBF0B2", // lemon
        "#FBD9A8", // apricot
        "#F9CDB8", // peach
        "#F7C6D4", // rose
        "#F2C4E8", // orchid
        "#DCC8F0", // lilac

        // Deep, muted tones.
        "#2E3A6E", // indigo
        "#1A5F5B", // teal
        "#5B2E5E", // plum
        "#3E4A5C", // slate
        "#7A2E3A", // maroon
    ];

    private const int MaxGeneratedAttempts = 64;

    // A random palette color no TAG uses. When every palette color is taken, a generated light color no TAG uses; colors
    // need not be unique (a collision after the bounded search is allowed by the spec).
    public static string PickUnused(IEnumerable<string> usedColors, Random random)
    {
        var used = new HashSet<string>(usedColors, StringComparer.OrdinalIgnoreCase);

        var free = Palette.Where(color => !used.Contains(color)).ToList();
        if (free.Count > 0)
        {
            return free[random.Next(free.Count)];
        }

        var generated = Generate(random);
        for (var attempt = 1; attempt < MaxGeneratedAttempts && (used.Contains(generated) || TagContrast.Luminance(generated) < 0.45); attempt++)
        {
            generated = Generate(random);
        }

        return generated;
    }

    // Random hue, saturation 0.40-0.60, lightness 0.82-0.90 (HSL), as upper-case #RRGGBB.
    private static string Generate(Random random)
    {
        var hue = random.NextDouble() * 360.0;
        var saturation = 0.40 + (random.NextDouble() * 0.20);
        var lightness = 0.82 + (random.NextDouble() * 0.08);

        var chroma = (1 - Math.Abs((2 * lightness) - 1)) * saturation;
        var x = chroma * (1 - Math.Abs((hue / 60.0 % 2) - 1));
        var m = lightness - (chroma / 2);
        var (r, g, b) = (int)(hue / 60.0) switch
        {
            0 => (chroma, x, 0.0),
            1 => (x, chroma, 0.0),
            2 => (0.0, chroma, x),
            3 => (0.0, x, chroma),
            4 => (x, 0.0, chroma),
            _ => (chroma, 0.0, x),
        };

        return string.Create(CultureInfo.InvariantCulture, $"#{ToByte(r + m):X2}{ToByte(g + m):X2}{ToByte(b + m):X2}");
    }

    private static int ToByte(double channel) => (int)Math.Round(channel * 255.0);
}
