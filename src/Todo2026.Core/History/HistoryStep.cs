namespace Todo2026.Core.History;

// The pages that share the session history (Undo Last Change flow 1b).
public enum SessionPage
{
    Backlog,
    Archive,
    Settings,
}

public enum RemovedEntityKind
{
    Item,
    Tag,
}

// What an Undo or a Redo removes from the store. Name is the short display name, without quotes. Names, when set, lists every
// entity of the same kind the step removes (the TAGs a Reopen re-created, Pitfall 10), in order, Name being the first; null for
// a step that removes one entity, so every one-name confirmation text stays as it is.
public sealed record RemovedEntity(RemovedEntityKind Kind, string Name)
{
    public IReadOnlyList<string>? Names { get; init; }
}

// One reversible change: Undo restores the state before it, Redo applies it again.
// AffectedItemId names the ITEM whose card the view reveals after the step ran (D-17).
public sealed record HistoryStep(string Description, Action Undo, Action Redo, Guid? AffectedItemId = null)
{
    // The page the change was made on, for flow 1b(a); set on BACKLOG steps by plan 02-13.
    public SessionPage? OriginPage { get; init; }

    // The entity this step's Undo removes, for flow 1b(b); null when the Undo removes nothing.
    public RemovedEntity? UndoRemoves { get; init; }

    // The entity this step's Redo removes, for flow 1b(b); null when the Redo removes nothing.
    public RemovedEntity? RedoRemoves { get; init; }
}
