namespace Todo2026.Core.Backlog;

// RED shell (plan 03-01 task 2): compiles, behaves wrongly on purpose so the table tests fail on their assertions.
public static class ReminderRules
{
    public static bool TryParseInterval(string? text, out int? intervalDays)
    {
        intervalDays = null;
        return false;
    }

    public static DateOnly? NextOccurrenceAfter(DateOnly date, int intervalDays, DateOnly today) => null;

    public static bool IsRefreshable(ReminderDraft? reminder, DateOnly today) => false;
}
