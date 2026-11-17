using System.Globalization;
using Todo2026.Core.Backlog;

namespace Todo2026.App.Services;

// The one formatter for every date shown to the USER (D-06): the short-date pattern ("d") of the current culture, the same text
// as an ITEM card. Dates are never formatted by a XAML binding: FrameworkElement.Language is en-us whatever the machine culture is,
// so a StringFormat would show 11/15/2026 where the card shows 15/11/2026 (research Pitfall 3).
public static class DateText
{
    public static string Format(DateOnly date) => date.ToString("d", CultureInfo.CurrentCulture);

    // The Reminder control's text (D-06): the date, followed by ", every day" for an interval of 1 or ", every N days" for a
    // larger one; a one-time Reminder is its date alone.
    public static string FormatReminder(ReminderDraft reminder) =>
        reminder.IntervalDays switch
        {
            null => Format(reminder.Date),
            1 => Format(reminder.Date) + ", every day",
            { } days => Format(reminder.Date) + ", every " + days.ToString(CultureInfo.CurrentCulture) + " days",
        };
}
