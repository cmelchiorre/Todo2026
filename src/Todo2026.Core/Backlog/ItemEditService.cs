using Todo2026.Core.Contents;
using Todo2026.Core.Domain;
using Todo2026.Core.History;
using Todo2026.Core.Links;
using Todo2026.Core.Storage;
using Todo2026.Core.Tags;

namespace Todo2026.Core.Backlog;

// Save ITEM (ITEM-19): writes the draft fields of one persisted ITEM in ONE DataStore transaction. LastModifiedDate
// becomes today only when the ITEM's own data changed; the BACKLOG ordering is never written ("Saving never reorders").
// The session history is emptied only after the commit (D-13), so a failed Save keeps every step and an Undo can never
// overwrite saved work.
public sealed class ItemEditService(DataStore data, ItemRepository items, ChangeHistory sessionHistory, TimeProvider time)
{
    public DateOnly Today() => DateOnly.FromDateTime(time.GetLocalNow().DateTime);

    // The local date and time of the injected clock (architectural-decisions 1.3): the timestamp in the name of a managed file the
    // page creates (D-12). Never DateTime.Now.
    public DateTime LocalNow() => time.GetLocalNow().DateTime;

    // The managed files among `keys` that a LINK or an embedded link of any stored ITEM other than `id` references (code review
    // WR-07), as ManagedPath.Normalize keys. The ITEM PAGE asks this only when a managed file is about to be offered for deletion or
    // deleted (Remove LINK, Save); its own ITEM is left out because the draft, not the stored record, is what counts. Reads only.
    public IReadOnlySet<string> ManagedFilesReferencedByOtherItems(Guid id, IEnumerable<string> keys) =>
        ManagedFileReferences.ReferencedByOtherItems(items.GetAll(), id, keys);

    // The checks every write of a draft passes before it touches the store, also the first Save of a new ITEM.
    internal static void Validate(ItemDraft draft)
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

        // The Tags too (entity-model 2.1 "No duplicates", T-4-31): each name must pass TagRules and no TAG may appear twice,
        // ignoring case. Checked before the transaction so nothing is written and the session history is kept.
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var name in draft.Tags.Names)
        {
            if (TagRules.NameError(name) is { } nameError)
            {
                throw new ArgumentException(nameError, nameof(draft));
            }

            if (!seen.Add(Tag.KeyOf(name)))
            {
                throw new ArgumentException("An ITEM cannot carry the same TAG twice.", nameof(draft));
            }
        }

        // Every LINK needs a caption and a target with a visible character (Add LINK 3a, 3b; D-14, T-5-09), checked before the
        // transaction like the Tags. Duplicates are allowed (no uniqueness check), and the target is stored verbatim: what may be
        // opened is decided at open time (D-01, D-02), so no classification here. Nothing here deletes a file (D-26).
        foreach (var link in draft.Links.Items)
        {
            if ((LinkRules.CaptionError(link.Caption) ?? LinkRules.TargetError(link.Target)) is { } linkError)
            {
                throw new ArgumentException(linkError, nameof(draft));
            }
        }
    }

    // Returns the stored ITEM. Rejects a blank Title, an interval below 1, Tags that repeat a TAG or hold an invalid name, and a
    // LINK without a caption or a target before any write; a draft equal to the stored ITEM writes nothing and keeps the history.
    public Item Save(Guid id, ItemDraft draft)
    {
        Validate(draft);

        var normalized = draft.Normalized();
        var (saved, written) = data.InTransaction(() =>
        {
            var current = items.FindById(id) ?? throw new InvalidOperationException("The ITEM no longer exists.");
            // The staged deletions are part of the draft but not of the record (D-24): a draft that differs only by them writes
            // nothing and keeps LastModifiedDate (Pitfall 10). The staged files are deleted by the page after the commit (plan
            // 05-09), never here (D-26).
            if (ItemDraft.From(current) == normalized with { StagedDeletions = StagedDeletions.Empty })
            {
                return (current, false);
            }

            // A changed Contents must pass the same allowlist ContentsCodec runs before every parse (D-15, 04-SECURITY R-4), so a
            // second writer cannot store a document the XAML parser must never see. The throw rolls the transaction back and the
            // session history is kept. An unchanged stored string is not re-checked: the T-4-04 fallback shows unreadable Contents
            // as text and keeps the stored string untouched until the USER edits them, and that ITEM must stay saveable.
            if (normalized.Contents != current.Contents
                && normalized.Contents.Length > 0
                && !ContentsXaml.TryValidate(normalized.Contents, out var reason))
            {
                throw new ArgumentException("The Contents cannot be saved: " + reason, nameof(draft));
            }

            // A draft whose only change is the Status keeps LastModifiedDate, like the BACKLOG toggle (entity-model 2.1).
            var statusOnly = ItemDraft.From(current) with { Status = normalized.Status }
                == normalized with { StagedDeletions = StagedDeletions.Empty };
            normalized.ApplyTo(current);
            if (!statusOnly)
            {
                current.LastModifiedDate = Today();
            }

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
