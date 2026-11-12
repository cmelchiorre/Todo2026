namespace Todo2026.Core.History;

// One reversible change: Undo restores the state before it, Redo applies it again.
// AffectedItemId names the ITEM whose card the view reveals after the step ran (D-17).
public sealed record HistoryStep(string Description, Action Undo, Action Redo, Guid? AffectedItemId = null);
