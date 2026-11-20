using CommunityToolkit.Mvvm.Input;

namespace Todo2026.App.ViewModels;

// The Contents of the draft (ITEM-06, STORE-04). The editor is a RichTextBox whose document is only serialized on demand:
// typing marks the Contents dirty (cheap), and the draft takes the serialized string at the moments listed on SyncContents.
public sealed partial class ItemPageViewModel
{
    private IContentsEditor? _contentsEditor;

    // True while the editor holds typing that the draft does not hold yet. Counts as an unsaved change (HasChanges).
    public bool ContentsDirty { get; private set; }

    // The view announces its editor when it takes this page as its DataContext, and withdraws it (null) when it lets go.
    public void AttachContentsEditor(IContentsEditor? editor)
    {
        _contentsEditor = editor;
        if (editor is null)
        {
            ContentsDirty = false;
        }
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

    // RED skeleton.
    [RelayCommand]
    private async Task EditLinkAsync() => await Task.FromResult(_contentsEditor);

    // The editor changed its document. Nothing is serialized here: the Save button lights up, the pending step is offered,
    // and the view's debounce (or any forced sync) brings the string into the draft later.
    public void MarkContentsDirty()
    {
        if (ContentsDirty)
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
        if (!ContentsDirty || _contentsEditor is null)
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
