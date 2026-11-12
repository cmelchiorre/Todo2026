namespace Todo2026.Core.Backlog;

// The single rule of "Expired" (entity-model §1): a Deadline or Reminder date that is today or earlier.
// Callers pass the day they evaluate against, so the rule never reads the clock itself.
public static class Expiry
{
    public static bool IsExpired(DateOnly? date, DateOnly today) => date is { } due && due <= today;
}
