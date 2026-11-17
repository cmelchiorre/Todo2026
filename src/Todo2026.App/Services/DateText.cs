using System.Globalization;

namespace Todo2026.App.Services;

// The one formatter for every date shown to the USER (D-06): the short-date pattern ("d") of the current culture, the same text
// as an ITEM card. Dates are never formatted by a XAML binding: FrameworkElement.Language is en-us whatever the machine culture is,
// so a StringFormat would show 11/15/2026 where the card shows 15/11/2026 (research Pitfall 3).
public static class DateText
{
    public static string Format(DateOnly date) => date.ToString("d", CultureInfo.CurrentCulture);
}
