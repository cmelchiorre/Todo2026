using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace Todo2026.App.Views;

// RED stub.
public sealed class TagBackgroundConverter : IValueConverter
{
    public SolidColorBrush Neutral { get; set; } = new(Colors.Transparent);

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => null;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

public sealed class TagForegroundConverter : IValueConverter
{
    public SolidColorBrush OnLight { get; set; } = new(Colors.Transparent);

    public SolidColorBrush OnDark { get; set; } = new(Colors.Transparent);

    public SolidColorBrush Neutral { get; set; } = new(Colors.Transparent);

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => null;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
