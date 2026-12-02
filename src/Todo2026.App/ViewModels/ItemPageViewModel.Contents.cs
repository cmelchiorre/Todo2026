using CommunityToolkit.Mvvm.Input;
using Todo2026.App.ViewModels.Dialogs;

namespace Todo2026.App.ViewModels;

// The Contents of the draft (ITEM-06, STORE-04). The editor is a RichTextBox whose document is only serialized on demand:
// typing marks the Contents dirty (cheap), and the draft takes the serialized string at the moments listed on SyncContents.
public sealed partial class ItemPageViewModel
{
    private IContentsEditor? _contentsEditor;

    // True while the editor holds typing that the draft does not hold yet. Counts as an unsaved change (HasChanges).
    public bool ContentsDirty { get; private set; }

    // False on a page opened for viewing (D-10): the editor is a read-only RichTextBox (a plain click on an embedded link opens
    // it, Phase 5 D-03) and its formatting toolbar is disabled.
    public bool CanModifyContents => !IsReadOnly;

    // The view announces its editor when it takes this page as its DataContext, and withdraws it (null) when it lets go.
    public void AttachContentsEditor(IContentsEditor? editor)
    {
        _contentsEditor = editor;
        if (editor is null)
        {
            ContentsDirty = false;
        }

        EditLinkCommand.NotifyCanExecuteChanged();
    }

    private bool _unreadableContentsReported;

    // The stored Contents could not be shown with their formatting, so the editor shows their plain text (T-4-04). One notice
    // per page, however often the editor reloads (Undo and Redo reload it). Nothing else changes: the draft keeps the stored
    // string and the Contents are not dirty, so a Save writes the raw string back until the USER edits the Contents.
    public void ReportUnreadableContents(string cause)
    {
        if (_unreadableContentsReported)
        {
            return;
        }

        _unreadableContentsReported = true;
        _notifications.ShowError("The Contents could not be shown with their formatting", cause + " Your data is unchanged.");
    }

    // Ctrl+K and the link button of the Contents toolbar (Edit ITEM Contents 3, 3a, 3b): the link dialog opens on the selection or
    // on the embedded link at it, and a confirmed result is put in the document. The answer is awaited BEFORE anything changes,
    // so no edit spans an await; Cancel (null) changes nothing and records nothing (3b).
    //
    // A link edit is its own page step ("Set link", "Edit link"; P4-12, D-OPEN-5): the typing of the open Contents visit is
    // committed first as its own "Edit contents" step, so a page Undo takes the link back before the typing. The editor applies
    // the link without marking the Contents dirty (IContentsEditor.ApplyLink), so the draft takes the serialized document here.
    [RelayCommand(CanExecute = nameof(CanEditLink))]
    private async Task EditLinkAsync()
    {
        if (_contentsEditor is not { } editor || _dialogs.IsOpen || IsReadOnly)
        {
            return;
        }

        FlushTextEdit();

        // The typing before the link could not be serialized (its notice is shown): the dialog would only fail the same way.
        if (ContentsDirty)
        {
            return;
        }

        var context = editor.GetLinkContext();
        var result = await _dialogs.ShowAsync(new LinkDialogViewModel(context));
        if (result is null || !ReferenceEquals(editor, _contentsEditor))
        {
            return;
        }

        string xaml;
        try
        {
            editor.ApplyLink(context, result.Caption, result.Target);
            xaml = editor.Serialize();
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            // D-30 (WR-04): the editor may hold a link the draft does not hold, so the Contents count as typed and unsaved; no
            // "Set link" step is recorded and nothing reaches the global handler.
            MarkContentsDirty();
            ReportContentsNotSaved(ex);
            return;
        }

        ContentsDirty = false;
        Edit(context.IsExisting ? "Edit link" : "Set link", draft => draft with { Contents = xaml });
    }

    // D-30 (Phase 4 review WR-04): the editor's document could not be serialized (Save, Close, Undo, Redo, the typing debounce and
    // the link dialog all reach the serializer). One calm notice; the Contents stay dirty, so the typing is neither lost nor
    // written, and a later Save serializes it again. The cause is the exception's own message: it is not a storage failure.
    private void ReportContentsNotSaved(Exception ex)
    {
        var cause = ex.Message.Trim();
        if (cause.Length > 0 && cause[^1] is not ('.' or '!' or '?'))
        {
            cause += ".";
        }

        _notifications.ShowError("The Contents could not be saved", (cause.Length > 0 ? cause + " " : "") + "Your data is unchanged.");
    }

    // An editor is attached and no dialog is open (the command is re-evaluated when either changes); never on a page opened for
    // viewing, so the registry's Ctrl+K does nothing there (D-10).
    private bool CanEditLink() => !IsReadOnly && _contentsEditor is not null && !_dialogs.IsOpen;

    // The editor changed its document. Nothing is serialized here: the Save button lights up, the pending step is offered,
    // and the view's debounce (or any forced sync) brings the string into the draft later.
    public void MarkContentsDirty()
    {
        // A viewed page never marks itself dirty (D-10, Pitfall 9): its editor is read-only and a load is not an edit.
        if (ContentsDirty || IsReadOnly)
        {
            return;
        }

        ContentsDirty = true;
        OnPropertyChanged(nameof(HasChanges));
        SaveCommand.NotifyCanExecuteChanged();
        if (_visit is not null)
        {
            History.NotifyPendingChanged();
        }
    }

    // Brings the typed Contents into the draft: serializes once, clears the flag, and replaces Draft.Contents only when the
    // string differs (typing a character and deleting it again leaves the draft equal to the baseline). Called by the debounce
    // tick and forced by Save, Close, Undo, Redo and leaving the editor, so Ctrl+S with the caret still in the editor saves
    // what was typed (research Pitfall 1). A document the serializer cannot write leaves the Contents dirty (WR-04, see
    // ReportContentsNotSaved): the draft is unchanged and Save refuses until a later sync succeeds.
    public void SyncContents()
    {
        if (!ContentsDirty || _contentsEditor is null || IsReadOnly)
        {
            return;
        }

        string xaml;
        try
        {
            xaml = _contentsEditor.Serialize();
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            ReportContentsNotSaved(ex);
            return;
        }

        ContentsDirty = false;
        if (xaml != Draft.Contents)
        {
            Draft = Draft with { Contents = xaml };
        }
        else
        {
            RaiseDraftChanged();
        }
    }
}
