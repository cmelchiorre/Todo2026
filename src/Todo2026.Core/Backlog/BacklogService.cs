using Todo2026.Core.Contents;
using Todo2026.Core.Domain;
using Todo2026.Core.History;
using Todo2026.Core.Links;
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
        Insert(item);
        return item;
    }

    // Create New ITEM step 5: the first Save of a new draft. The ITEM keeps the id the ITEM PAGE was opened with.
    public Item Create(Guid id, ItemDraft draft)
    {
        ItemEditService.Validate(draft);
        var normalized = draft.Normalized();
        if (normalized.Contents.Length > 0 && !ContentsXaml.TryValidate(normalized.Contents, out var reason))
        {
            throw new ArgumentException("The Contents cannot be saved: " + reason, nameof(draft));
        }

        var item = Item.Create("", "", Today());
        item.Id = id;
        normalized.ApplyTo(item);
        Insert(item);
        return item;
    }

    // Writes a new ITEM, first on the BACKLOG, as one undoable step.
    private void Insert(Item item)
    {
        var (before, after) = data.InTransaction(() =>
        {
            Guid[] resolvedIds = [.. backlog.GetOrderedBacklog().Select(existing => existing.Id)];
            var beforeState = new BacklogSnapshot([new ItemChange(item.Id, null)], resolvedIds);
            var afterState = new BacklogSnapshot([new ItemChange(item.Id, item.Clone())], [item.Id, .. resolvedIds]);
            Restore(afterState, beforeState);
            return (beforeState, afterState);
        });

        // Pushed only after the commit succeeded: a failed write leaves the history untouched.
        // Its Undo removes the ITEM, so Undo asks the USER first (Undo Last Change flow 1b(b)).
        Record("Create " + StepNames.Quote(item.Title), before, after, item.Id, new RemovedEntity(RemovedEntityKind.Item, StepNames.Shorten(item.Title)));
    }

    // Toggle ITEM Status: OPEN becomes SCHEDULED and back. The card keeps its position (the ordering is rewritten as it
    // is); only Status changes and LastModifiedDate stays as it is (entity-model §2.1). An ARCHIVED ITEM is refused.
    public Item ToggleStatus(Guid id)
    {
        var (before, after, updated) = data.InTransaction(() =>
        {
            var current = items.FindById(id) ?? throw new InvalidOperationException("The ITEM no longer exists.");
            if (current.Status == ItemStatus.Archived)
            {
                throw new InvalidOperationException("An archived ITEM cannot be scheduled.");
            }

            Guid[] ordering = [.. backlog.GetOrderedBacklog().Select(existing => existing.Id)];
            var toggled = current.Clone();
            toggled.Status = current.Status == ItemStatus.Open ? ItemStatus.Scheduled : ItemStatus.Open;

            var beforeState = new BacklogSnapshot([new ItemChange(id, current.Clone())], ordering);
            var afterState = new BacklogSnapshot([new ItemChange(id, toggled.Clone())], ordering);
            Restore(afterState, beforeState);
            return (beforeState, afterState, toggled);
        });

        // Pushed only after the commit succeeded: a failed toggle leaves the history untouched.
        Record((updated.Status == ItemStatus.Scheduled ? "Schedule " : "Unschedule ") + StepNames.Quote(updated.Title), before, after, id);
        return updated;
    }

    // Unschedule All ITEMs: every SCHEDULED ITEM becomes OPEN in ONE transaction and one undoable step. The ordering and
    // LastModifiedDate stay as they are. With nothing SCHEDULED nothing is written and no step is recorded.
    public bool UnscheduleAll()
    {
        BacklogSnapshot? before = null;
        BacklogSnapshot? after = null;
        data.InTransaction(() =>
        {
            var current = backlog.GetOrderedBacklog();
            Item[] scheduled = [.. current.Where(item => item.Status == ItemStatus.Scheduled)];
            if (scheduled.Length == 0)
            {
                return;
            }

            Guid[] ordering = [.. current.Select(item => item.Id)];
            var beforeState = new BacklogSnapshot([.. scheduled.Select(item => new ItemChange(item.Id, item.Clone()))], ordering);
            var afterState = new BacklogSnapshot(
                [.. scheduled.Select(item =>
                {
                    var opened = item.Clone();
                    opened.Status = ItemStatus.Open;
                    return new ItemChange(item.Id, opened);
                })],
                ordering);
            Restore(afterState, beforeState);
            before = beforeState;
            after = afterState;
        });

        if (before is null || after is null)
        {
            return false;
        }

        // Pushed only after the commit succeeded. No single affected card, so nothing is revealed on Undo or Redo.
        Record("Unschedule all", before, after, null);
        return true;
    }

    // Archive ITEM (BKLG-06): Status becomes ARCHIVED and ArchivedDate today, LastModifiedDate is left alone (entity-model §2.1).
    // The ITEM leaves the ordering; the others keep their relative order. One undoable step: Undo restores the whole
    // `before` snapshot, so the ITEM returns at its original index with its previous Status.
    public void Archive(Guid id)
    {
        var (before, after, title) = data.InTransaction(() =>
        {
            var current = items.FindById(id) ?? throw new InvalidOperationException("The ITEM no longer exists.");
            if (current.Status == ItemStatus.Archived)
            {
                throw new InvalidOperationException("The ITEM is already archived.");
            }

            Guid[] ordering = [.. backlog.GetOrderedBacklog().Select(existing => existing.Id)];
            var target = current.Clone();
            target.Status = ItemStatus.Archived;
            target.ArchivedDate = Today();

            var beforeState = new BacklogSnapshot([new ItemChange(id, current.Clone())], ordering);
            var afterState = new BacklogSnapshot([new ItemChange(id, target.Clone())], [.. ordering.Where(existing => existing != id)]);
            Restore(afterState, beforeState);
            return (beforeState, afterState, target.Title);
        });

        // Pushed only after the commit succeeded: a failed Archive leaves the history untouched.
        Record("Archive " + StepNames.Quote(title), before, after, id);
    }

    // The LINKs of the ITEM in their stored order, as copies; empty when the ITEM no longer exists. The BACKLOG page reads them
    // before the managed-files dialog of Delete (BKLG-08), so nothing is read or written while a dialog is open. Reads only.
    public IReadOnlyList<Link> LinksOf(Guid id) =>
        items.FindById(id) is { } item
            ? [.. item.Links.Select(link => new Link { Caption = link.Caption, Target = link.Target })]
            : [];

    // The managed files that Delete ITEM may list and delete with the ITEM (Delete or Archive ITEM 3a.2; D-13; code review WR-07):
    // the managed files of its LINKs (ManagedPath.ManagedFilesOf) that no LINK and no embedded link of any OTHER stored ITEM, archived
    // ones included, references. The ITEM's own Contents and LINKs go away with it, so they do not count. Empty when the ITEM no longer
    // exists. Read before the managed-files dialog, like LinksOf. Reads only.
    public IReadOnlyList<ManagedLinkFile> ManagedFilesToDeleteWith(Guid id)
    {
        var all = items.GetAll();
        if (all.FirstOrDefault(item => item.Id == id) is not { } target)
        {
            return [];
        }

        var files = ManagedPath.ManagedFilesOf(target.Links);
        if (files.Count == 0)
        {
            return files;
        }

        var shared = ManagedFileReferences.ReferencedByOtherItems(all, id, files.Select(file => file.RelativeTarget));
        return [.. files.Where(file => !shared.Contains(file.RelativeTarget))];
    }

    // Delete ITEM permanently (BKLG-07, BKLG-08; use case 3a.1, 3a.3, 3a.4). It deletes the record only: the managed files of
    // "Delete ITEM and files" are deleted by the page afterwards, best effort, and never inside this transaction (D-13, D-26).
    // Not an undoable step: the ITEM record and its id leave the store in ONE transaction, and only after the commit the
    // session history is emptied so no Undo or Redo can overwrite later work (APP-07). A failed Delete changes nothing and
    // keeps every history step. The only caller is the Delete choice of the Archive/Delete dialog (STORE-05).
    public void DeletePermanently(Guid id)
    {
        data.InTransaction(() =>
        {
            _ = items.FindById(id) ?? throw new InvalidOperationException("The ITEM no longer exists.");

            Guid[] remaining = [.. backlog.GetOrderedBacklog().Select(existing => existing.Id).Where(existing => existing != id)];
            if (!items.Delete(id))
            {
                throw new InvalidOperationException("The ITEM no longer exists.");
            }

            backlog.SaveCurrentOrdering(remaining);
        });

        history.Clear();
    }

    // Default order (BKLG-09): the BACKLOG is reordered by DefaultOrdering, judged against the local date of the clock at
    // this moment (D-24). Only the ordering changes, no ITEM field does. One undoable step "Default order"; no single
    // affected card, so nothing is revealed afterwards. When the BACKLOG is already in default order nothing is written
    // and no step is recorded (D-21), so an Undo never appears to do nothing; returns whether the ordering changed.
    public bool ApplyDefaultOrder()
    {
        BacklogSnapshot? before = null;
        BacklogSnapshot? after = null;
        data.InTransaction(() =>
        {
            var current = backlog.GetOrderedBacklog();
            var sorted = DefaultOrdering.Apply(current, Today());
            Guid[] currentIds = [.. current.Select(item => item.Id)];
            Guid[] sortedIds = [.. sorted.Select(item => item.Id)];
            if (currentIds.SequenceEqual(sortedIds))
            {
                return;
            }

            var beforeState = new BacklogSnapshot([], currentIds);
            var afterState = new BacklogSnapshot([], sortedIds);
            Restore(afterState, beforeState);
            before = beforeState;
            after = afterState;
        });

        if (before is null || after is null)
        {
            return false;
        }

        // Pushed only after the commit succeeded: a failed Default order leaves the history untouched.
        Record("Default order", before, after, null);
        return true;
    }

    // Order BACKLOG, Manual Ordering (BKLG-10): the ITEM moves to targetIndex, the zero-based index it occupies in the
    // resulting list; the ITEMs between its old and new position shift by one. A target outside 0 to N-1 is rejected before
    // any write (use case 1a). Dropping at the current index writes nothing and records no step (D-13); returns whether
    // the ordering changed. Only the ordering changes, no ITEM field does. One undoable step "Move 'Title'".
    public bool MoveItem(Guid id, int targetIndex)
    {
        BacklogSnapshot? before = null;
        BacklogSnapshot? after = null;
        var title = string.Empty;
        data.InTransaction(() =>
        {
            var current = backlog.GetOrderedBacklog();
            if (targetIndex < 0 || targetIndex >= current.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(targetIndex), targetIndex, "The target position is outside the BACKLOG.");
            }

            var fromIndex = -1;
            for (var i = 0; i < current.Count; i++)
            {
                if (current[i].Id == id)
                {
                    fromIndex = i;
                    break;
                }
            }

            if (fromIndex < 0)
            {
                throw new InvalidOperationException("The ITEM is not on the BACKLOG.");
            }

            if (fromIndex == targetIndex)
            {
                return;
            }

            List<Guid> moved = [.. current.Select(item => item.Id)];
            moved.RemoveAt(fromIndex);
            moved.Insert(targetIndex, id);

            var beforeState = new BacklogSnapshot([], [.. current.Select(item => item.Id)]);
            var afterState = new BacklogSnapshot([], [.. moved]);
            Restore(afterState, beforeState);
            before = beforeState;
            after = afterState;
            title = current[fromIndex].Title;
        });

        if (before is null || after is null)
        {
            return false;
        }

        // Pushed only after the commit succeeded: a failed move leaves the history untouched.
        Record("Move " + StepNames.Quote(title), before, after, id);
        return true;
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

    // Every BACKLOG change is made on the BACKLOG page, so each step records it as its origin (Undo Last Change, Additional
    // Information: each step records the page on which it was made); flow 1b(a) compares it with the active page.
    private void Record(string description, BacklogSnapshot before, BacklogSnapshot after, Guid? itemId, RemovedEntity? undoRemoves = null) =>
        history.Push(new HistoryStep(description, () => Restore(before, after), () => Restore(after, before), itemId)
        {
            OriginPage = SessionPage.Backlog,
            UndoRemoves = undoRemoves,
        });
}
