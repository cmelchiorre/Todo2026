using System.Windows.Media;

namespace Todo2026.App.Services;

// One choice of a Contents color palette. The default entry ("Default" for the text, "None" for the background) is not a color
// to store: choosing it takes the local value away, so the text takes the editor's own color again (or has no background) and
// the stored document stays free of it. Its Hex is only what the swatch shows.
public sealed record ContentsColor(string Name, string Hex, bool IsDefault = false)
{
    // The brush the editor applies: built once from the hex and frozen, so one brush is shared by every Run that takes the color.
    public SolidColorBrush Brush { get; } = CreateBrush(Hex);

    // What UI Automation and the tests find the swatch by; names are unique across both palettes.
    public string AutomationId => "ItemPage.Contents.Color." + Name;

    private static SolidColorBrush CreateBrush(string hex)
    {
        var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
        brush.Freeze();
        return brush;
    }
}

// The colors the Contents toolbar offers (D-OPEN-3, ui-ux-specs 1.2): a short fixed list of readable deep tones for the text and
// soft pastels for the background, each with a default entry. They are C# data on purpose: Tokens.xaml is pinned to the design
// palette (DesignTokenTests) and no hex may appear in a view, so the colors reach the document only through the frozen brushes
// built here. A text color keeps >= 4.5:1 against Color.SurfaceRaised, a background keeps >= 4.5:1 for Color.TextPrimary text
// (the palette tests measure both); no entry is pure black.
public static class ContentsPalette
{
    public static IReadOnlyList<ContentsColor> TextColors { get; } =
    [
        new("Default", "#1F2A44", IsDefault: true),
        new("Indigo", "#3F4FA0"),
        new("Plum", "#7A3B78"),
        new("Forest", "#2E6B47"),
        new("Brick", "#A3402B"),
        new("Ochre", "#8A5A00"),
        new("Teal", "#1F6B75"),
    ];

    // The popups show the default entry as its own labelled choice and the rest as round swatches.
    public static ContentsColor DefaultTextColor => TextColors[0];

    public static ContentsColor NoBackgroundColor => BackgroundColors[0];

    public static IReadOnlyList<ContentsColor> TextSwatches { get; } = TextColors.Skip(1).ToList();

    public static IReadOnlyList<ContentsColor> BackgroundSwatches => BackgroundColors.Skip(1).ToList();

    public static IReadOnlyList<ContentsColor> BackgroundColors { get; } =
    [
        new("None", "#FFFFFF", IsDefault: true),
        new("Mint", "#D4EFDF"),
        new("Butter", "#FFF0B8"),
        new("Peach", "#FFDCC8"),
        new("Lilac", "#E2DAF5"),
        new("Sky", "#D2E5FA"),
        new("Rose", "#F9D5DC"),
    ];
}
