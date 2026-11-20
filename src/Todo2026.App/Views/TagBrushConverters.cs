using System.Collections.Concurrent;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;
using Todo2026.Core.Tags;

namespace Todo2026.App.Views;

// One-way converters from a TAG's "#RRGGBB" color to the badge brushes (UI-05, ui-ux-specs 1.2). They never throw during
// layout: a null or malformed stored color shows as the neutral badge (T-4-12, P4-08). The brushes are frozen and cached per
// color, so a long TAG list does not allocate one brush per badge.
internal static class TagBrushes
{
    private static readonly ConcurrentDictionary<string, SolidColorBrush> Cache = new(StringComparer.Ordinal);

    // The upper-case "#RRGGBB" form of a valid color, or null.
    public static string? Normalize(object? value) =>
        value is string { Length: 7 } text && text[0] == '#' && TryParse(text, out _) ? text.ToUpperInvariant() : null;

    public static SolidColorBrush Of(string normalizedHex) =>
        Cache.GetOrAdd(normalizedHex, hex =>
        {
            var brush = new SolidColorBrush(TryParse(hex, out var color) ? color : Colors.Transparent);
            brush.Freeze();
            return brush;
        });

    public static string ToHex(Color color) => $"#{color.R:X2}{color.G:X2}{color.B:X2}";

    private static bool TryParse(string hex, out Color color)
    {
        color = default;
        if (!int.TryParse(hex.AsSpan(1), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var rgb))
        {
            return false;
        }

        color = Color.FromRgb((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb);
        return true;
    }
}

// The badge background: the TAG color, or Neutral (Color.Pastel.Lavender, set from XAML) when there is none.
public sealed class TagBackgroundConverter : IValueConverter
{
    public SolidColorBrush Neutral { get; set; } = Brushes.Transparent;

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        TagBrushes.Normalize(value) is { } hex ? TagBrushes.Of(hex) : Neutral;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

// The badge text: OnLight (Color.TextPrimary) or OnDark (Color.SurfaceRaised), whichever contrasts better with the badge
// background; the neutral badge is judged by the Neutral color, so it follows the same rule.
public sealed class TagForegroundConverter : IValueConverter
{
    public SolidColorBrush OnLight { get; set; } = Brushes.Black;

    public SolidColorBrush OnDark { get; set; } = Brushes.White;

    public SolidColorBrush Neutral { get; set; } = Brushes.Transparent;

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var background = TagBrushes.Normalize(value) ?? TagBrushes.ToHex(Neutral.Color);
        var onLight = TagBrushes.ToHex(OnLight.Color);
        var onDark = TagBrushes.ToHex(OnDark.Color);
        return TagContrast.PickTextColor(background, onLight, onDark) == onLight ? OnLight : OnDark;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
