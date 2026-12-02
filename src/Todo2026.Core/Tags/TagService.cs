using Todo2026.Core.Domain;
using Todo2026.Core.History;
using Todo2026.Core.Storage;

namespace Todo2026.Core.Tags;

public enum TagWriteResult
{
    Created,
    Recolored,
    Unchanged,
}

// Owns the TAG mutations of the SETTINGS PAGE. Every write runs inside one DataStore.InTransaction (STORE-02), so a TAG
// and the ITEMs that carry it change together or not at all. Every change is a whole-state snapshot step on the session
// history, the BacklogService pattern: Undo and Redo run the same Restore function that wrote the change.
public sealed class TagService(DataStore data, TagRepository tags, ItemRepository items, ChangeHistory history, Random? random = null)
{
    // The source of the random TAG colors; tests pass a seeded one, the application the shared one.
    private readonly Random _random = random ?? Random.Shared;

    // The TAGs ordered alphabetically ignoring case (Show SETTINGS PAGE), ties broken ordinally so the order is stable.
    public IReadOnlyList<Tag> GetAllSorted() =>
        [.. tags.GetAll().OrderBy(tag => tag.Name, StringComparer.InvariantCultureIgnoreCase).ThenBy(tag => tag.Name, StringComparer.Ordinal)];

    // The TAG with this name, ignoring case and surrounding whitespace, or null.
    public Tag? Find(string name) => tags.FindByName(name);

    // True when another TAG (not exceptId) already uses the name, ignoring case.
    public bool IsNameTaken(string name, Guid? exceptId)
    {
        var found = tags.FindByName(name);
        return found is not null && found.Id != exceptId;
    }

    // Create new TAG (SETT-05). A name that already exists is not created again: its color changes, or, with the same
    // color, nothing is written and no step is pushed (Create new TAG 4a). The name is one the USER typed, so it must pass the
    // new-name rules (D-30, IN-02); a stored TAG whose name breaks them is recolored through Edit.
    public TagWriteResult CreateOrRecolor(string name, string color)
    {
        var nameError = TagRules.NewNameError(name);
        if (nameError is not null)
        {
            throw new ArgumentException(nameError, nameof(name));
        }

        var normalizedColor = TagRules.NormalizeColor(color) ?? throw new ArgumentException(TagRules.ColorFormat, nameof(color));

        var outcome = data.InTransaction(() =>
        {
            var existing = tags.FindByName(name);
            if (existing is null)
            {
                var created = Tag.Create(name, normalizedColor);
                var beforeState = new TagState(null, []);
                var afterState = new TagState(created.Clone(), []);
                Restore(afterState, beforeState);
                return (Result: TagWriteResult.Created, Before: beforeState, After: afterState, StepName: created.Name);
            }

            if (string.Equals(existing.Color, normalizedColor, StringComparison.Ordinal))
            {
                return (Result: TagWriteResult.Unchanged, Before: (TagState?)null, After: (TagState?)null, StepName: existing.Name);
            }

            var recolored = existing.Clone();
            recolored.Color = normalizedColor;
            var recolorBefore = new TagState(existing.Clone(), []);
            var recolorAfter = new TagState(recolored, []);
            Restore(recolorAfter, recolorBefore);
            return (Result: TagWriteResult.Recolored, Before: recolorBefore, After: recolorAfter, StepName: existing.Name);
        });

        if (outcome.Before is null || outcome.After is null)
        {
            return outcome.Result;
        }

        // Pushed only after the commit succeeded: a failed write leaves the history untouched.
        // The Undo of a new TAG removes it, so Undo asks the USER first (Undo Last Change flow 1b(b)).
        if (outcome.Result == TagWriteResult.Created)
        {
            Record(
                "Create TAG " + StepNames.Quote(outcome.StepName),
                outcome.Before,
                outcome.After,
                undoRemoves: new RemovedEntity(RemovedEntityKind.Tag, StepNames.Shorten(outcome.StepName)));
        }
        else
        {
            Record("Edit TAG " + StepNames.Quote(outcome.StepName), outcome.Before, outcome.After);
        }

        return outcome.Result;
    }

    // Add TAG to ITEM (ITEM-03): the TAG with this name, ignoring case, or a new one with a random color no TAG uses. The TAG
    // enters the global set at once, in one transaction, even if the ITEM PAGE draft is later discarded, and it is NOT a history
    // step: the step of the page is the add to the draft (Add TAG Additional Information, P4-11, research Pitfall 8). The name is
    // validated here, against the rules of a typed name (D-30, IN-02), before anything is written (T-4-20). Reopen does not come
    // here: it re-creates stored names with Tag.Create (RESEARCH Pitfall 11).
    public Tag EnsureForItem(string name)
    {
        var nameError = TagRules.NewNameError(name);
        if (nameError is not null)
        {
            throw new ArgumentException(nameError, nameof(name));
        }

        return data.InTransaction(() =>
        {
            var existing = tags.FindByName(name);
            if (existing is not null)
            {
                return existing;
            }

            var created = Tag.Create(name, TagColors.PickUnused(tags.GetAll().Select(tag => tag.Color), _random));
            tags.Insert(created);
            return created;
        });
    }

    // Edit TAG (SETT-06): renames and/or recolors in ONE transaction. A rename reaches every OPEN or SCHEDULED ITEM that
    // carries the old name, at the same index of its Tags; ARCHIVED ITEMs, every LastModifiedDate and the BACKLOG ordering
    // stay as they are (entity-model §2.1). Returns false when neither name nor color differs: nothing is written and no
    // step is pushed (Edit TAG 3b). A name used by another TAG is rejected; a case-only rename is allowed. A new name must pass
    // the rules of a typed name (D-30, IN-02); the unchanged stored name only the stored-data rules, so a TAG named before
    // those rules can still be recolored (RESEARCH Pitfall 11).
    public bool Edit(Guid id, string name, string color)
    {
        var storedName = tags.FindById(id)?.Name;
        var nameError = string.Equals(name, storedName, StringComparison.Ordinal) ? TagRules.NameError(name) : TagRules.NewNameError(name);
        if (nameError is not null)
        {
            throw new ArgumentException(nameError, nameof(name));
        }

        var normalizedColor = TagRules.NormalizeColor(color) ?? throw new ArgumentException(TagRules.ColorFormat, nameof(color));
        if (IsNameTaken(name, id))
        {
            throw new ArgumentException(TagRules.NameTaken, nameof(name));
        }

        var change = data.InTransaction<(TagState Before, TagState After)?>(() =>
        {
            var existing = tags.FindById(id) ?? throw new InvalidOperationException("The TAG no longer exists.");
            var renamed = !string.Equals(existing.Name, name, StringComparison.Ordinal);
            if (!renamed && string.Equals(existing.Color, normalizedColor, StringComparison.Ordinal))
            {
                return null;
            }

            var edited = existing.Clone();
            edited.Name = name;
            edited.Color = normalizedColor;

            // The carriers are found in memory: the store collation is ordinal, the TAG match ignores case (research Pattern 5).
            var beforeItems = new List<ItemTags>();
            var afterItems = new List<ItemTags>();
            if (renamed)
            {
                var oldKey = Tag.KeyOf(existing.Name);
                foreach (var item in ActiveCarriers(oldKey))
                {
                    beforeItems.Add(new ItemTags(item.Id, [.. item.Tags]));
                    afterItems.Add(new ItemTags(item.Id, [.. item.Tags.Select(tag => Tag.KeyOf(tag) == oldKey ? name : tag)]));
                }
            }

            var beforeState = new TagState(existing.Clone(), beforeItems);
            var afterState = new TagState(edited, afterItems);
            Restore(afterState, beforeState);
            return (Before: beforeState, After: afterState);
        });

        if (change is null)
        {
            return false;
        }

        // Pushed only after the commit succeeded: a failed edit leaves the history untouched.
        Record("Edit TAG " + StepNames.Quote(name), change.Value.Before, change.Value.After);
        return true;
    }

    // How many OPEN or SCHEDULED ITEMs carry the TAG, ignoring case: the delete confirmation names this number
    // (Delete TAG 4). ARCHIVED ITEMs do not count, they keep the name.
    public int CountActiveCarriers(Guid id)
    {
        var tag = tags.FindById(id);
        return tag is null ? 0 : ActiveCarriers(Tag.KeyOf(tag.Name)).Count();
    }

    // Delete TAG (SETT-07): the TAG leaves the global set and every OPEN or SCHEDULED ITEM in ONE transaction;
    // ARCHIVED ITEMs are left alone. One undoable step; its Redo removes a TAG again, so Redo asks the USER first
    // (Redo Last Undone Change flow 1b(b)). Undo restores the TAG and each ITEM's Tags exactly, or fails and changes
    // nothing when the data moved on, e.g. the same name was created again (D-OPEN-6).
    public void Delete(Guid id)
    {
        var (before, after, name) = data.InTransaction(() =>
        {
            var existing = tags.FindById(id) ?? throw new InvalidOperationException("The TAG no longer exists.");
            var key = Tag.KeyOf(existing.Name);

            var beforeItems = new List<ItemTags>();
            var afterItems = new List<ItemTags>();
            foreach (var item in ActiveCarriers(key))
            {
                beforeItems.Add(new ItemTags(item.Id, [.. item.Tags]));
                afterItems.Add(new ItemTags(item.Id, [.. item.Tags.Where(tag => Tag.KeyOf(tag) != key)]));
            }

            var beforeState = new TagState(existing.Clone(), beforeItems);
            var afterState = new TagState(null, afterItems);
            Restore(afterState, beforeState);
            return (beforeState, afterState, existing.Name);
        });

        // Pushed only after the commit succeeded: a failed delete leaves the history untouched.
        Record(
            "Delete TAG " + StepNames.Quote(name),
            before,
            after,
            redoRemoves: new RemovedEntity(RemovedEntityKind.Tag, StepNames.Shorten(name)));
    }

    // The OPEN and SCHEDULED ITEMs that carry the TAG with this key; ARCHIVED ITEMs keep their TAGs as they were.
    private IEnumerable<Item> ActiveCarriers(string key) =>
        items.GetAll().Where(item => item.Status != ItemStatus.Archived && item.Tags.Any(tag => Tag.KeyOf(tag) == key));

    // Writes the target state in ONE transaction: the TAG and the Tags of every ITEM the snapshots list, or nothing.
    // A step whose data no longer looks the way the step expects (changed outside the history) throws and rolls back,
    // and the history keeps the step (D-OPEN-6).
    private void Restore(TagState target, TagState current)
    {
        data.InTransaction(() =>
        {
            RestoreTag(target.Tag, current.Tag);
            RestoreItems(target.Items, current.Items);
        });
    }

    // Writes only the Tags list of exactly the listed ITEMs: never the modification date, never the ordering. An ITEM
    // whose Tags changed since the step was recorded (edited outside the history) makes the step fail.
    private void RestoreItems(IReadOnlyList<ItemTags> target, IReadOnlyList<ItemTags> current)
    {
        foreach (var wanted in target)
        {
            var expected = current.Single(candidate => candidate.ItemId == wanted.ItemId);
            var stored = items.FindById(wanted.ItemId) ?? throw NoLongerMatches();
            RequireMatch(stored.Tags.SequenceEqual(expected.Tags, StringComparer.Ordinal));

            stored.Tags = [.. wanted.Tags];
            RequireMatch(items.Update(stored));
        }
    }

    private void RestoreTag(Tag? target, Tag? current)
    {
        if (current is null && target is null)
        {
            return;
        }

        if (current is null)
        {
            // A TAG created again outside the history must not be overwritten or duplicated.
            if (tags.FindById(target!.Id) is not null || tags.FindByName(target.Name) is not null)
            {
                throw new InvalidOperationException("A TAG named '" + target.Name + "' exists again.");
            }

            tags.Insert(target.Clone());
            return;
        }

        var stored = tags.FindById(current.Id);
        RequireMatch(stored is not null
            && string.Equals(stored.Name, current.Name, StringComparison.Ordinal)
            && string.Equals(stored.Color, current.Color, StringComparison.Ordinal));

        if (target is null)
        {
            RequireMatch(tags.Remove(current.Id));
            return;
        }

        var sameName = tags.FindByName(target.Name);
        RequireMatch(sameName is null || sameName.Id == target.Id);
        RequireMatch(tags.Update(target.Clone()));
    }

    private static void RequireMatch(bool matched)
    {
        if (!matched)
        {
            throw NoLongerMatches();
        }
    }

    private static InvalidOperationException NoLongerMatches() =>
        new("The TAG no longer matches the session history.");

    // Every TAG change is made on the SETTINGS PAGE, so each step records it as its origin (Undo Last Change flow 1b(a)).
    private void Record(string description, TagState before, TagState after, RemovedEntity? undoRemoves = null, RemovedEntity? redoRemoves = null) =>
        history.Push(new HistoryStep(description, () => Restore(before, after), () => Restore(after, before))
        {
            OriginPage = SessionPage.Settings,
            UndoRemoves = undoRemoves,
            RedoRemoves = redoRemoves,
        });

    // The state a step moves between: the TAG (null when it does not exist) and the Tags list of each affected ITEM.
    private sealed record TagState(Tag? Tag, IReadOnlyList<ItemTags> Items);

    private sealed record ItemTags(Guid ItemId, string[] Tags);
}
