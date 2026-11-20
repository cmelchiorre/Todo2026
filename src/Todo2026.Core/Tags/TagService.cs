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
public sealed class TagService(DataStore data, TagRepository tags, ItemRepository items, ChangeHistory history)
{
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
    // color, nothing is written and no step is pushed (Create new TAG 4a).
    public TagWriteResult CreateOrRecolor(string name, string color)
    {
        var nameError = TagRules.NameError(name);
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

    // RED stub: replaced by the implementation in the next commit.
    public bool Edit(Guid id, string name, string color) => throw new NotImplementedException();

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
            // A TAG that exists again (created outside the history) must not be overwritten or duplicated.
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
