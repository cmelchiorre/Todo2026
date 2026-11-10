using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;

namespace Todo2026.App.Views;

// Resolves an icon key (for example "Icon.Backlog") to its geometry resource (null when missing).
public sealed class IconKeyConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is string key ? Application.Current?.TryFindResource(key) as Geometry : null;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
