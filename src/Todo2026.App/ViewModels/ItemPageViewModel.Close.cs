using CommunityToolkit.Mvvm.Input;
using Todo2026.App.ViewModels.Dialogs;

namespace Todo2026.App.ViewModels;

// Close ITEM PAGE lives in its own partial file. With unsaved changes the USER decides first (Save, Discard or Cancel,
// D-05); with none the page closes at once. The dialog is awaited BEFORE any write, so no store transaction spans an await.
public sealed partial class ItemPageViewModel
{
    // The generated CloseCommand is an AsyncRelayCommand: it refuses a second execution while one is running.
    [RelayCommand]
    private async Task CloseAsync()
    {
        if (await ConfirmLeaveAsync())
        {
            _navigator.CloseItem();
        }
    }

    // True when the USER may leave the page (or the application): nothing to lose, Discard, or a successful Save.
    // False for Cancel (also every dismissal) and for a Save that failed (its notice is TrySave's, the draft is kept).
    public async Task<bool> ConfirmLeaveAsync()
    {
        // The Contents typed so far enter the draft first: type-then-delete leaves nothing to lose, an unsynced edit does.
        SyncContents();
        if (!HasChanges)
        {
            return true;
        }

        // One unsaved-changes dialog at a time: a second close request (Esc, "×", the window) changes nothing.
        if (_dialogs.Current is UnsavedChangesDialogViewModel)
        {
            return false;
        }

        // Any other open dialog is cancelled first (D-08, the window close): every dialog's Cancel changes nothing.
        _dialogs.Current?.CancelCommand.Execute(null);

        var choice = await _dialogs.ShowAsync(new UnsavedChangesDialogViewModel(Draft.IsTitleValid));
        return choice switch
        {
            UnsavedChangesChoice.Discard => DiscardCreatedFiles(),
            UnsavedChangesChoice.Save => TrySave(),
            _ => false,
        };
    }

    // Close ITEM PAGE 2b.3 (D-13, ITEM-20): Discard throws the draft away, and with it the managed files this page created since the
    // last successful Save (New document; their LINKs exist only in the discarded draft). Nothing else is deleted: a file a saved
    // LINK references was removed from _createdFiles by that Save, a USER's own file is never in it, and files staged for deletion
    // are simply dropped with the draft and stay on disk (D-24). The deletion is ManagedFileStore's, best effort, re-checking that
    // each file lies inside the managed files folder (D-26); this page deletes nothing itself.
    private bool DiscardCreatedFiles()
    {
        _files.DeleteFiles(_createdFiles);
        _createdFiles.Clear();
        return true;
    }
}
