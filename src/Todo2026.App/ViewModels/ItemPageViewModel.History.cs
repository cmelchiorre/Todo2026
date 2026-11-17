using Todo2026.App.Services;
using Todo2026.Core.Backlog;
using Todo2026.Core.History;

namespace Todo2026.App.ViewModels;

// The text fields of the ITEM PAGE whose typing is recorded in the page history.
public enum ItemTextField
{
    Title,
    Description,
}

// The page history of the ITEM PAGE (*Undo Last Change*, page history), a second ChangeHistory owned by the page.
// All the typing of one focus visit of Title or Description is ONE step (D-04), recorded when the field loses focus or
// when another command runs. Steps are whole-draft snapshots that carry no origin page and remove nothing, so no page
// Undo or Redo ever asks for a confirmation (D-14).
public sealed partial class ItemPageViewModel
{
    private const string EditTitleStep = "Edit title";
    private const string EditDescriptionStep = "Edit description";

    private readonly ChangeHistory _pageHistory = new();
    private TextVisit? _visit;

    // The page's Undo and Redo: the circular buttons of the top bar bind these (always the page history, never the session one).
    public SessionHistoryCommands History { get; }

    // Raised after a page Undo or Redo replaced the draft; the view resets the native undo of its text boxes.
    public event EventHandler? DraftRestored;

    // The focus visit of a text field: which field, and the draft as it was when the field took the focus.
    private readonly record struct TextVisit(ItemTextField Field, ItemDraft Before);

    // The field took the keyboard focus: a new visit starts at the current draft (an open one is committed first).
    public void BeginTextEdit(ItemTextField field)
    {
        FlushTextEdit();
        _visit = new TextVisit(field, Draft);
    }

    // The field lost the keyboard focus: its visit is committed as one step and ends.
    public void EndTextEdit()
    {
        FlushTextEdit();
        _visit = null;
    }

    // Pushes one step when the open visit changed the draft, and re-bases the visit on the current draft so the typing that
    // follows (focus still in the field) is a new step.
    private void FlushTextEdit()
    {
        if (_visit is not { } visit)
        {
            return;
        }

        if (Draft != visit.Before)
        {
            PushStep(StepName(visit.Field), visit.Before, Draft);
        }

        _visit = visit with { Before = Draft };
    }

    private static string StepName(ItemTextField field) => field == ItemTextField.Title ? EditTitleStep : EditDescriptionStep;

    private void PushStep(string name, ItemDraft before, ItemDraft after) =>
        _pageHistory.Push(new HistoryStep(name, () => Restore(before), () => Restore(after)));

    // Undo and Redo of a step: the draft becomes the snapshot. It never pushes a step and cannot fail (nothing persists).
    private void Restore(ItemDraft snapshot)
    {
        Draft = snapshot;
        if (_visit is { } visit)
        {
            _visit = visit with { Before = snapshot };
        }

        DraftRestored?.Invoke(this, EventArgs.Empty);
    }

    // The number of page-history steps Undo and Redo would still run.
    public int PageUndoCount => _pageHistory.UndoCount;

    public int PageRedoCount => _pageHistory.RedoCount;
}
