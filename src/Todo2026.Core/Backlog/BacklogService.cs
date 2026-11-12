using Todo2026.Core.Domain;
using Todo2026.Core.Storage;

namespace Todo2026.Core.Backlog;

// Owns the BACKLOG mutations. Every write runs inside one DataStore.InTransaction (STORE-02), so an ITEM
// never exists without its place in the ordering, and a failure part-way leaves neither.
public sealed class BacklogService(DataStore data, ItemRepository items, BacklogRepository backlog, TimeProvider time)
{
    public DateOnly Today() => DateOnly.FromDateTime(time.GetLocalNow().DateTime);

    // Create New ITEM (steps 4-6): the new ITEM is OPEN, Medium, dated today and inserted first.
    // Title and Description are stored exactly as passed (no trimming); only a blank Title is rejected.
    public Item Create(string title, string description)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ArgumentException("The Title must contain at least one visible character.", nameof(title));
        }

        var item = Item.Create(title, description, Today());
        data.InTransaction(() =>
        {
            var resolvedIds = backlog.GetOrderedBacklog().Select(existing => existing.Id);
            Guid[] ordering = [item.Id, .. resolvedIds];
            items.Insert(item);
            backlog.SaveCurrentOrdering(ordering);
        });

        return item;
    }
}
