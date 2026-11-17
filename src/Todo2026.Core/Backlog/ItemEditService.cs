using Todo2026.Core.Domain;
using Todo2026.Core.History;
using Todo2026.Core.Storage;

namespace Todo2026.Core.Backlog;

// Save ITEM (ITEM-19): writes the draft fields of one persisted ITEM in ONE DataStore transaction. LastModifiedDate
// becomes today only when the ITEM's own data changed; the BACKLOG ordering is never written ("Saving never reorders").
// The session history is emptied only after the commit (D-13), so a failed Save keeps every step and an Undo can never
// overwrite saved work.
public sealed class ItemEditService(DataStore data, ItemRepository items, ChangeHistory sessionHistory, TimeProvider time)
{
    public DateOnly Today() => DateOnly.FromDateTime(time.GetLocalNow().DateTime);

    // Returns the stored ITEM. Rejects a blank Title and an interval below 1 before any write; a draft equal to the
    // stored ITEM writes nothing and keeps the history.
    public Item Save(Guid id, ItemDraft draft)
    {
        ArgumentNullException.ThrowIfNull(draft);
        if (!draft.IsTitleValid)
        {
            throw new ArgumentException("The Title must contain at least one visible character.", nameof(draft));
        }

        // Validation in Core, so a view bug cannot persist an invalid Reminder (ASVS V5).
        if (draft.Reminder?.IntervalDays < 1)
        {
            throw new ArgumentException("A recurring interval must be a whole number of days, 1 or more.", nameof(draft));
        }

        var normalized = draft.Normalized();
        var (saved, written) = data.InTransaction(() =>
        {
            var current = items.FindById(id) ?? throw new InvalidOperationException("The ITEM no longer exists.");
            if (ItemDraft.From(current) == normalized)
            {
                return (current, false);
            }

            normalized.ApplyTo(current);
            current.LastModifiedDate = Today();
            if (!items.Update(current))
            {
                throw new InvalidOperationException("The ITEM no longer exists.");
            }

            return (current, true);
        });

        // After the commit only: a failed or no-op Save leaves the session history as it was (D-13).
        if (written)
        {
            sessionHistory.Clear();
        }

        return saved;
    }
}
