using Todo2026.App.Services;
using Todo2026.Core.Backlog;
using Todo2026.Core.History;

namespace Todo2026.App.ViewModels;

// The text fields of the ITEM PAGE whose typing is recorded in the page history.
public enum ItemTextField
{
    Title,
    Description,
    Contents,
}

// The page history of the ITEM PAGE (*Undo Last Change*, page history), a second ChangeHistory owned by the page.
// All the typing of one focus visit of Title or Description is ONE step (D-04), recorded when the field loses focus or
// when another command runs. Steps are whole-draft snapshots that carry no origin page and remove nothing, so no page
// Undo or Redo ever asks for a confirmation (D-14).
public sealed partial class ItemPageViewModel
{
    private const string EditTitleStep = "Edit title";
    private const string EditDescriptionStep = "Edit description";
    private const string EditContentsStep = "Edit contents";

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

        if (visit.Field == ItemTextField.Contents)
        {
            // The typing of the Contents enters the draft now. Line breaks belong to rich text: no single-line rule (D-09
            // is for Title and Description only).
            SyncContents();
        }
        else
        {
            // D-09: a run of line breaks in the visited field becomes one space when the visit is committed.
            var single = visit.Field == ItemTextField.Title
                ? Draft with { Title = ItemDraft.SingleLine(Draft.Title) }
                : Draft with { Description = ItemDraft.SingleLine(Draft.Description) };
            if (single != Draft)
            {
                Draft = single;
            }
        }

        if (Draft != visit.Before)
        {
            PushStep(StepName(visit.Field), visit.Before, Draft);
        }

        _visit = visit with { Before = Draft };
    }

    private static string StepName(ItemTextField field) => field switch
    {
        ItemTextField.Title => EditTitleStep,
        ItemTextField.Description => EditDescriptionStep,
        _ => EditContentsStep,
    };

    private void PushStep(string name, ItemDraft before, ItemDraft after) =>
        _pageHistory.Push(new HistoryStep(name, () => Restore(before), () => Restore(after)));

    // Undo and Redo of a step: the draft becomes the snapshot. It never pushes a step and cannot fail (nothing persists).
    private void Restore(ItemDraft snapshot)
    {
        // The restored string is the truth: whatever the editor still holds unsynced is replaced by it (the view reloads it).
        ContentsDirty = false;
        RebaseTextEdit(snapshot);
        Draft = snapshot;
        DraftRestored?.Invoke(this, EventArgs.Empty);
    }

    // An open visit continues from the given draft: what it holds as "before" is the draft that was just restored or saved.
    private void RebaseTextEdit(ItemDraft draft)
    {
        if (_visit is { } visit)
        {
            _visit = visit with { Before = draft };
        }
    }

    // True while a text field of the page has the keyboard focus (a visit is open, or the entry of the tag bar has it): the undo
    // shortcuts then act on the field. The tag entry has no visit: what it holds is not in the draft until a terminator adds it.
    public bool IsTextFieldFocused => _visit is not null || IsTagEntryFocused;

    // IPendingEdit: the typing of the open visit that is not yet a step. The Undo button offers it and names it.
    public string? PendingDescription =>
        _visit is { } visit && (Draft != visit.Before || (visit.Field == ItemTextField.Contents && ContentsDirty))
            ? StepName(visit.Field)
            : null;

    // IPendingEdit: commits the typing as a step before an Undo or Redo runs. False when the Contents typed could not be
    // serialized (its notice is shown): the Undo or Redo must not run, or its restore would replace the typing (D-30, WR-04).
    public bool Flush()
    {
        // The Contents typed after the visit ended (the leave-sync failed) still wait in the editor: retry them too.
        var visitSyncs = _visit is { Field: ItemTextField.Contents };
        FlushTextEdit();
        if (!visitSyncs)
        {
            SyncContents();
        }

        return !ContentsDirty;
    }

    // Raised when an undo or redo shortcut arrives while a text field has the focus: the view performs the field's own
    // native undo or redo (D-04). Nothing else happens, so the page history is never touched in that case.
    public event EventHandler? NativeUndoRequested;

    public event EventHandler? NativeRedoRequested;

    // Ctrl+Z on the ITEM PAGE: the focused text field's native undo, or the page history when no text field has focus. Nothing in
    // Viewing mode (D-10, T-06-07): there is nothing to undo, in a field or on the page.
    public void UndoFromShortcut()
    {
        if (IsReadOnly)
        {
            return;
        }

        if (IsTextFieldFocused)
        {
            NativeUndoRequested?.Invoke(this, EventArgs.Empty);
        }
        else if (History.UndoCommand.CanExecute(null))
        {
            History.UndoCommand.Execute(null);
        }
    }

    // Ctrl+Y and Ctrl+Shift+Z on the ITEM PAGE, the same way; nothing in Viewing mode.
    public void RedoFromShortcut()
    {
        if (IsReadOnly)
        {
            return;
        }

        if (IsTextFieldFocused)
        {
            NativeRedoRequested?.Invoke(this, EventArgs.Empty);
        }
        else if (History.RedoCommand.CanExecute(null))
        {
            History.RedoCommand.Execute(null);
        }
    }

    // The number of page-history steps Undo and Redo would still run.
    public int PageUndoCount => _pageHistory.UndoCount;

    public int PageRedoCount => _pageHistory.RedoCount;
}
