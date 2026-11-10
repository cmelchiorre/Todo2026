namespace Todo2026.Core.History;

// One reversible change: Undo restores the state before it, Redo applies it again.
public sealed record HistoryStep(string Description, Action Undo, Action Redo);
