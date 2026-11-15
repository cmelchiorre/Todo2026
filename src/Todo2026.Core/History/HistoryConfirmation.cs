namespace Todo2026.Core.History;

// The pure rule of Undo Last Change / Redo Last Undone Change flows 1b: an Undo or Redo asks for confirmation when the
// step was made on another page than the active one (a), or when the Undo or Redo removes an ITEM or a TAG (b).
public static class HistoryConfirmation
{
    public static bool IsRequired(HistoryStep step, bool isUndo, SessionPage? activePage)
    {
        ArgumentNullException.ThrowIfNull(step);

        if (step.OriginPage is { } origin && activePage is { } active && origin != active)
        {
            return true;
        }

        return (isUndo ? step.UndoRemoves : step.RedoRemoves) is not null;
    }
}
