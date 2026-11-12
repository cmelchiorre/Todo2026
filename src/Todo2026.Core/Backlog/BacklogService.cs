using Todo2026.Core.Domain;
using Todo2026.Core.History;
using Todo2026.Core.Storage;

namespace Todo2026.Core.Backlog;

// Owns the BACKLOG mutations. Every write runs inside one DataStore.InTransaction (STORE-02), so an ITEM
// never exists without its place in the ordering, and a failure part-way leaves neither.
// Every change is a whole-state snapshot step on the session history: Undo and Redo restore the affected ITEMs and
// the resolved ordering through the same Restore function that wrote the change (research Pattern 1).
public sealed class BacklogService(
    DataStore data,
    ItemRepository items,
    BacklogRepository backlog,
    ChangeHistory history,
    TimeProvider time)
{
    private const int TitleLimit = 40;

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
        var (before, after) = data.InTransaction(() =>
        {
            Guid[] resolvedIds = [.. backlog.GetOrderedBacklog().Select(existing => existing.Id)];
            var beforeState = new BacklogSnapshot([new ItemChange(item.Id, null)], resolvedIds);
            var afterState = new BacklogSnapshot([new ItemChange(item.Id, item.Clone())], [item.Id, .. resolvedIds]);
            Restore(afterState, beforeState);
            return (beforeState, afterState);
        });

        // Pushed only after the commit succeeded: a failed write leaves the history untouched.
        Record("Create " + Quote(title), before, after, item.Id);
        return item;
    }

    // Writes the target state in ONE transaction: the ordering and every ITEM, or nothing. A step whose ITEM no longer
    // looks the way the step expects (deleted or inserted outside the history) throws and rolls back (research Pitfall 14).
    private void Restore(BacklogSnapshot target, BacklogSnapshot current)
    {
        data.InTransaction(() =>
        {
            backlog.SaveCurrentOrdering(target.Ordering);
            foreach (var change in target.Items)
            {
                var existsNow = current.Items.Single(candidate => candidate.Id == change.Id).State is not null;
                if (change.State is null)
                {
                    RequireMatch(items.Delete(change.Id));
                }
                else if (!existsNow)
                {
                    // An ITEM that is already there (inserted outside the history) must not be overwritten or duplicated.
                    RequireMatch(items.FindById(change.Id) is null);
                    items.Insert(change.State.Clone());
                }
                else
                {
                    RequireMatch(items.Update(change.State.Clone()));
                }
            }
        });
    }

    private static void RequireMatch(bool matched)
    {
        if (!matched)
        {
            throw new InvalidOperationException("The ITEM no longer matches the session history.");
        }
    }

    private void Record(string description, BacklogSnapshot before, BacklogSnapshot after, Guid? itemId) =>
        history.Push(new HistoryStep(description, () => Restore(before, after), () => Restore(after, before), itemId));

    // 'Title' for step descriptions; a Title longer than 40 characters is cut to 39 plus an ellipsis (P2-07).
    private static string Quote(string title)
    {
        var shown = title.Length > TitleLimit ? title[..(TitleLimit - 1)] + "…" : title;
        return "'" + shown + "'";
    }
}
