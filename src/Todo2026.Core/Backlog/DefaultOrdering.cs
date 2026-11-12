using Todo2026.Core.Domain;

namespace Todo2026.Core.Backlog;

// The default ordering of the BACKLOG (BKLG-09, use case "Order BACKLOG, Default Ordering"), five criteria in this order:
// SCHEDULED first, then an expired Deadline, then an expired Reminder, then higher Priority (Highest first), then the
// current relative order. The fifth criterion is the stability of OrderBy/ThenBy (research Pattern 5), so no extra key
// is needed. Pure: the caller passes the current ordering and the day to judge expiry against (D-24).
public static class DefaultOrdering
{
    public static IReadOnlyList<Item> Apply(IEnumerable<Item> current, DateOnly today) =>
        [.. current
            .OrderBy(item => item.Status == ItemStatus.Scheduled ? 0 : 1)
            .ThenBy(item => Expiry.IsExpired(item.Deadline, today) ? 0 : 1)
            .ThenBy(item => Expiry.IsExpired(item.Reminder?.Date, today) ? 0 : 1)
            .ThenBy(item => (int)item.Priority)];
}
