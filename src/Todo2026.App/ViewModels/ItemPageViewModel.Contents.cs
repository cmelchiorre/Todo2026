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
        var context = editor.GetLinkContext();
        var result = await _dialogs.ShowAsync(new LinkDialogViewModel(context));
        if (result is null || !ReferenceEquals(editor, _contentsEditor))
        {
            return;
        }

        editor.ApplyLink(context, result.Caption, result.Target);
        var xaml = editor.Serialize();
        ContentsDirty = false;
        Edit(context.IsExisting ? "Edit link" : "Set link", draft => draft with { Contents = xaml });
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
    // what was typed (research Pitfall 1).
    public void SyncContents()
    {
        if (!ContentsDirty || _contentsEditor is null || IsReadOnly)
        {
            return;
        }

        var xaml = _contentsEditor.Serialize();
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
