using System.Globalization;

namespace Todo2026.Core.Backlog;

// The pure Reminder rules (entity-model "Reminder"; use case Set ITEM Reminder 2c, 3a, 3b). Callers pass the day they
// evaluate against, so nothing here reads the clock (arch §1.3).
public static class ReminderRules
{
    // Interval grammar (D-06): the trimmed text is a whole number from 1 to int.MaxValue in ASCII digits only
    // (no sign, decimal point, exponent, group separator or other script's digits), or empty for a one-time Reminder
    // (true with null). Anything else returns false.
    public static bool TryParseInterval(string? text, out int? intervalDays)
    {
        var trimmed = (text ?? "").Trim();
        if (trimmed.Length == 0)
        {
            intervalDays = null;
            return true;
        }

        if (int.TryParse(trimmed, NumberStyles.None, CultureInfo.InvariantCulture, out var parsed) && parsed >= 1)
        {
            intervalDays = parsed;
            return true;
        }

        intervalDays = null;
        return false;
    }

    // Refresh (use case 2c): the smallest date + k x interval, k >= 1, strictly after today. Closed form in 64-bit
    // arithmetic, so a huge interval cannot overflow; returns null when the result would pass DateOnly.MaxValue.
    public static DateOnly? NextOccurrenceAfter(DateOnly date, int intervalDays, DateOnly today)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(intervalDays, 1);

        long elapsed = today.DayNumber - date.DayNumber;
        var steps = elapsed < 0 ? 1L : (elapsed / intervalDays) + 1;
        var next = date.DayNumber + (steps * intervalDays);
        return next > DateOnly.MaxValue.DayNumber ? null : DateOnly.FromDayNumber((int)next);
    }

    // The refresh control is offered only for an expired recurring Reminder whose next occurrence exists.
    public static bool IsRefreshable(ReminderDraft? reminder, DateOnly today) =>
        reminder is { IntervalDays: >= 1 and var interval }
        && Expiry.IsExpired(reminder.Date, today)
        && NextOccurrenceAfter(reminder.Date, interval, today) is not null;
}
