using Todo2026.Core.Domain;
using Todo2026.Core.History;
using Todo2026.Core.Links;
using Todo2026.Core.Storage;
using Todo2026.Core.Tags;

namespace Todo2026.Core.Archive;

// Owns the ARCHIVE: the read of the ARCHIVED ITEMs in ARCHIVE order (Show ARCHIVE PAGE), Reopen ITEM, the date ranges of Export
// ARCHIVE and the deletion of the exported ITEMs. Every write runs inside one DataStore.InTransaction; Reopen pushes one snapshot
// step on the session history (the BacklogService pattern), the deletion empties it.
public sealed class ArchiveService(
    DataStore data,
    ItemRepository items,
    BacklogRepository backlog,
    TagRepository tags,
    ChangeHistory history,
    TimeProvider time,
    Random? random = null)
{
    private readonly DataStore _data = data;
    private readonly BacklogRepository _backlog = backlog;
    private readonly TagRepository _tags = tags;
    private readonly ChangeHistory _history = history;

    // The source of the colors of re-created TAGs; tests pass a seeded one, the application the shared one (as TagService).
    private readonly Random _random = random ?? Random.Shared;

    public DateOnly Today() => DateOnly.FromDateTime(time.GetLocalNow().DateTime);

    // Show ARCHIVE PAGE (ARCH-01, D-06): every ARCHIVED ITEM in ARCHIVE order, read in one query. The ITEMs are copies, so a
    // caller can never change the store through them. Reads only; nothing is written.
    public IReadOnlyList<Item> GetArchive() =>
        ArchiveOrdering.Order(items.GetAll().Where(item => item.Status == ItemStatus.Archived).Select(item => item.Clone()));

    // The local date and time of "now" (the exportedAt of a JSON export).
    public DateTimeOffset LocalNow() => time.GetLocalNow();

    // Export ARCHIVE step 2: the oldest and the newest ArchivedDate of the whole ARCHIVE, the pre-filled From and To of the export
    // dialog; null on an empty ARCHIVE. The range ignores any filter of the page (Additional Information). Reads only.
    public (DateOnly Oldest, DateOnly Newest)? ArchivedDateRange()
    {
        DateOnly? oldest = null;
        DateOnly? newest = null;
        foreach (var date in ArchivedDates())
        {
            oldest = oldest is null || date < oldest ? date : oldest;
            newest = newest is null || date > newest ? date : newest;
        }

        return oldest is { } first && newest is { } last ? (first, last) : null;
    }

    // Export ARCHIVE step 6: every ARCHIVED ITEM whose ArchivedDate lies between from and to, both inclusive, in ARCHIVE order
    // (ArchiveOrdering), as copies. The caller reads them here, on the thread that owns the store, and hands the copies to the
    // background write (RESEARCH anti-patterns). A from later than to is an empty range. Reads only.
    public IReadOnlyList<Item> ItemsInRange(DateOnly from, DateOnly to) =>
        ArchiveOrdering.Order(items.GetAll().Where(item => IsInRange(item, from, to)).Select(item => item.Clone()));

    // The number of ITEMs ItemsInRange would return: the count line of the export dialog, re-read as a date changes.
    public int CountInRange(DateOnly from, DateOnly to) => items.GetAll().Count(item => IsInRange(item, from, to));

    private IEnumerable<DateOnly> ArchivedDates() =>
        items.GetAll()
            .Where(item => item.Status == ItemStatus.Archived && item.ArchivedDate is not null)
            .Select(item => item.ArchivedDate!.Value);

    private static bool IsInRange(Item item, DateOnly from, DateOnly to) =>
        item.Status == ItemStatus.Archived && item.ArchivedDate is { } date && date >= from && date <= to;

    // Export ARCHIVE 3b and 6b (ARCH-07, D-21): the managed files the deletion of the exported ITEMs may list and delete with them,
    // the rule of Delete ITEM (3a.2, code review WR-07) for several ITEMs. The exported ITEMs in export order (ArchiveOrdering), the
    // managed files of their LINKs in that order and LINK order, each file once with the caption of its first LINK
    // (ManagedPath.ManagedFilesOf), minus the files any ITEM outside the export, archived or not, references by a LINK or an
    // embedded link. Ids that no longer exist are skipped. Read before the dialog; reads only.
    public IReadOnlyList<ManagedLinkFile> ManagedFilesToDeleteWithExport(IReadOnlyList<Guid> ids)
    {
        ArgumentNullException.ThrowIfNull(ids);
        var all = items.GetAll();
        var exportedIds = ids.ToHashSet();
        var exported = ArchiveOrdering.Order(all.Where(item => exportedIds.Contains(item.Id)));
        var files = ManagedPath.ManagedFilesOf(exported.SelectMany(item => item.Links));
        if (files.Count == 0)
        {
            return files;
        }

        var shared = ManagedFileReferences.ReferencedByItemsOutside(all, exportedIds, files.Select(file => file.RelativeTarget));
        return [.. files.Where(file => !shared.Contains(file.RelativeTarget))];
    }

    // Delete ARCHIVED ITEM: one ITEM, with the guarantees of DeleteExported (still ARCHIVED, one transaction, history emptied).
    // The only caller is Ctrl+Delete on the ARCHIVE page, after the USER confirmed.
    public void DeletePermanently(Guid id) => DeleteExported([id]);

    // Export ARCHIVE 6b (ARCH-07, D-22): the exported ITEMs are deleted permanently (entity-model 3.1). The export flow of the
    // ARCHIVE page calls it after the export file was written completely and the USER confirmed the extra deletion (3b). Every ITEM leaves the store in ONE transaction, or none does: an id
    // that no longer exists or whose ITEM is no longer ARCHIVED (reopened meanwhile) throws and rolls back. An ARCHIVED ITEM is not
    // on the BACKLOG ordering, which stays as it is. Like Delete ITEM it records the record deletion only (the managed files follow
    // in the page, after the commit, best effort) and is not an undoable step: only after the commit the session history is
    // emptied, so no Undo or Redo can overwrite later work (Undo Last Change). A failed deletion changes nothing and keeps the
    // history.
    public void DeleteExported(IReadOnlyCollection<Guid> ids)
    {
        ArgumentNullException.ThrowIfNull(ids);
        _data.InTransaction(() =>
        {
            foreach (var id in ids.Distinct())
            {
                var current = items.FindById(id) ?? throw new InvalidOperationException("The ITEM no longer exists.");
                if (current.Status != ItemStatus.Archived)
                {
                    throw new InvalidOperationException("The ITEM is no longer archived.");
                }

                if (!items.Delete(id))
                {
                    throw new InvalidOperationException("The ITEM no longer exists.");
                }
            }
        });

        _history.Clear();
    }

    // The TAG names the ITEM carries that no TAG has any more (matched ignoring case, Tag.KeyOf): the TAGs Reopen ITEM creates
    // again, in carried order, one per name ignoring case (the first spelling). Empty when the ITEM no longer exists. The ARCHIVE
    // page reads it for the confirmation text (D-13) before the dialog opens. Reads only.
    public IReadOnlyList<string> MissingTagsOf(Guid id) =>
        items.FindById(id) is { } item ? MissingNames(item.Tags, _tags.GetAll()) : [];

    // Reopen ITEM (ARCH-03, D-14): in ONE transaction the ITEM becomes OPEN, loses its ArchivedDate, is dated today and goes first
    // on the BACKLOG (the others keep their order, shifted by one), and each TAG it carries that no longer exists is created again
    // with a color no TAG uses. Only Status, ArchivedDate, LastModifiedDate and the BACKLOG position change; existing TAGs are
    // never renamed or recolored. The names are stored data: they are created as carried, never through the TAG name rules
    // (Pitfall 11). An ITEM that is not ARCHIVED any more is refused and nothing is written.
    public void Reopen(Guid id)
    {
        var (before, after) = _data.InTransaction(() =>
        {
            var current = items.FindById(id) ?? throw new InvalidOperationException("The ITEM no longer exists.");
            if (current.Status != ItemStatus.Archived)
            {
                throw new InvalidOperationException("The ITEM is no longer archived.");
            }

            Guid[] ordering = [.. _backlog.GetOrderedBacklog().Select(existing => existing.Id)];
            var existingTags = _tags.GetAll();

            // Each new color joins the used ones, so two re-created TAGs never share a color while the palette has room.
            var used = existingTags.Select(tag => tag.Color).ToList();
            var created = new List<Tag>();
            foreach (var name in MissingNames(current.Tags, existingTags))
            {
                var tag = Tag.Create(name, TagColors.PickUnused(used, _random));
                used.Add(tag.Color);
                created.Add(tag);
            }

            var target = current.Clone();
            target.Status = ItemStatus.Open;
            target.ArchivedDate = null;
            target.LastModifiedDate = Today();

            var beforeState = new ArchiveSnapshot(current.Clone(), ordering, []);
            var afterState = new ArchiveSnapshot(target, [id, .. ordering], [.. created.Select(tag => tag.Clone())]);
            Restore(afterState, beforeState);
            return (beforeState, afterState);
        });

        // Pushed only after the commit succeeded: a failed Reopen leaves the history untouched. The step is made on the ARCHIVE
        // page (flow 1b(a)); its Undo removes the re-created TAGs, so Undo asks first and names them (flow 1b(b), D-15).
        string[] removedNames = [.. after.CreatedTags.Select(tag => StepNames.Shorten(tag.Name))];
        var description = "Reopen " + StepNames.Quote(after.Item.Title);
        _history.Push(new HistoryStep(description, () => Restore(before, after), () => Restore(after, before), id)
        {
            OriginPage = SessionPage.Archive,
            UndoRemoves = removedNames.Length == 0
                ? null
                : new RemovedEntity(RemovedEntityKind.Tag, removedNames[0]) { Names = removedNames },
        });
    }

    // The carried names whose key no TAG has, distinct by key, in carried order. A blank name has no key and is never created.
    private static List<string> MissingNames(IEnumerable<string> carried, IEnumerable<Tag> existing)
    {
        var known = existing.Select(tag => tag.NameKey).ToHashSet(StringComparer.Ordinal);
        var missing = new List<string>();
        foreach (var name in carried)
        {
            var key = Tag.KeyOf(name);
            if (key.Length > 0 && known.Add(key))
            {
                missing.Add(name);
            }
        }

        return missing;
    }

    // Writes the target state in ONE transaction: the ITEM, the BACKLOG ordering and the re-created TAGs, or nothing. TAGs the
    // target has and the current state has not are inserted; TAGs the current state has and the target has not are removed, but
    // only while they still look exactly as the step left them. A step whose data moved on (the ITEM is gone, a TAG was renamed,
    // recolored or created again outside the history) throws and rolls back, and the history keeps the step.
    private void Restore(ArchiveSnapshot target, ArchiveSnapshot current)
    {
        _data.InTransaction(() =>
        {
            RequireItem(items.Update(target.Item.Clone()));
            _backlog.SaveCurrentOrdering(target.Ordering);

            var currentIds = current.CreatedTags.Select(tag => tag.Id).ToHashSet();
            foreach (var tag in target.CreatedTags.Where(tag => !currentIds.Contains(tag.Id)))
            {
                // A TAG created again outside the history must not be overwritten or duplicated.
                if (_tags.FindById(tag.Id) is not null || _tags.FindByName(tag.Name) is not null)
                {
                    throw new InvalidOperationException("A TAG named '" + tag.Name + "' exists again.");
                }

                _tags.Insert(tag.Clone());
            }

            var targetIds = target.CreatedTags.Select(tag => tag.Id).ToHashSet();
            foreach (var tag in current.CreatedTags.Where(tag => !targetIds.Contains(tag.Id)))
            {
                var stored = _tags.FindById(tag.Id);
                RequireTag(stored is not null
                    && string.Equals(stored.Name, tag.Name, StringComparison.Ordinal)
                    && string.Equals(stored.Color, tag.Color, StringComparison.Ordinal));
                RequireTag(_tags.Remove(tag.Id));
            }
        });
    }

    private static void RequireItem(bool matched)
    {
        if (!matched)
        {
            throw new InvalidOperationException("The ITEM no longer matches the session history.");
        }
    }

    private static void RequireTag(bool matched)
    {
        if (!matched)
        {
            throw new InvalidOperationException("The TAG no longer matches the session history.");
        }
    }
}
