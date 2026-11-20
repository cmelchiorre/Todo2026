namespace Todo2026.App.Services;

// RED skeleton: compiles, offers no colors.
public sealed record ContentsColor(string Name, string Hex, bool IsDefault = false);

public static class ContentsPalette
{
    public static IReadOnlyList<ContentsColor> TextColors { get; } = [];

    public static IReadOnlyList<ContentsColor> BackgroundColors { get; } = [];
}
