namespace Todo2026.Core.Backlog;

// The single rule of "Expired" (entity-model §1).
public static class Expiry
{
    public static bool IsExpired(DateOnly? date, DateOnly today) => false;
}
