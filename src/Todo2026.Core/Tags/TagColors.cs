namespace Todo2026.Core.Tags;

// RED stub: signatures only, so the failing tests compile.
public static class TagColors
{
    public static IReadOnlyList<string> Palette { get; } = [];

    public static string PickUnused(IEnumerable<string> usedColors, Random random) => string.Empty;
}
