using CommunityToolkit.Mvvm.Input;
using Todo2026.App.Services.Links;
using Todo2026.App.ViewModels.Dialogs;
using Todo2026.Core.Links;

namespace Todo2026.App.ViewModels;

// Close ITEM PAGE lives in its own partial file. With unsaved changes the USER decides first (Save, Discard or Cancel,
// D-05); with none the page closes at once. The dialog is awaited BEFORE any write, so no store transaction spans an await.
public sealed partial class ItemPageViewModel
{
    // The created files a Discard could not delete (Word holds one open), reported once the page has closed.
    private IReadOnlyList<FileLeftOnDisk> _discardLeftovers = [];

    // Page operations that change the draft only after an await, such as "New document" (create, then launch, then the LINK). Used on
    // the UI thread only. A leave must not overtake them: a note created and opened but linked after the page has gone would belong
    // to no draft and no created-files set, an orphan neither Save nor Discard accounts for.
    private readonly List<Task> _pendingOperations = [];

    // True while such an operation is in flight. The window close asks this as well as HasChanges (MainWindow). Never in Viewing
    // mode: no such operation can start there (Pitfall 9).
    public bool HasPendingOperations => !IsReadOnly && _pendingOperations.Exists(operation => !operation.IsCompleted);

    // Created files the USER chose to keep with "Remove link only", or whose LINK an Edit LINK pointed elsewhere (CR-02), as their
    // ManagedPath keys: no Save or leave deletes them later.
    private readonly HashSet<string> _keptCreatedFiles = new(ManagedPath.KeyComparer);

    // True when a file this page created since the last save is linked by no LINK and no embedded link of the draft any more (its
    // "Add LINK" was undone) and the USER did not choose to keep it. Such a file belongs to nothing, so a leave without changes still
    // removes it; the window close (MainWindow) asks this as well as HasChanges and HasPendingOperations. Never in Viewing mode: a
    // page opened for viewing creates no file (Pitfall 9).
    public bool HasUnlinkedCreatedFiles =>
        !IsReadOnly && UnlinkedCreatedFiles(Draft.Links.Items.Select(link => link.Target), Draft.Contents).Count > 0;

    // The generated CloseCommand is an AsyncRelayCommand: it refuses a second execution while one is running.
    [RelayCommand]
    private async Task CloseAsync()
    {
        // Viewing mode (D-12, Pitfall 9): nothing on the page can change the ITEM, so Close never asks, syncs or saves. It does not
        // rely on HasChanges: the Contents editor may report its first load as a change.
        if (IsReadOnly)
        {
            _navigator.CloseItem();
            return;
        }

        if (await ConfirmLeaveAsync())
        {
            _navigator.CloseItem();
            ShowDiscardLeftovers();
        }
    }

    // Ctrl+Enter: Save ITEM, then Close ITEM PAGE, without a question. With nothing to save it only closes. A draft that
    // cannot be saved (blank Title, or a failed write) keeps the page open. Never in Viewing mode.
    [RelayCommand(CanExecute = nameof(CanSaveAndClose))]
    private async Task SaveAndCloseAsync()
    {
        // As in Close: an operation in flight finishes first, so its LINK is part of what is saved.
        if (HasPendingOperations)
        {
            await WaitForPendingOperationsAsync();
        }

        SyncContents();
        if (HasChanges && (!Draft.IsTitleValid || !TrySave()))
        {
            return;
        }

        await CloseAsync();
    }

    private bool CanSaveAndClose() => !IsReadOnly && !_dialogs.IsOpen;

    // True when the USER may leave the page (or the application): nothing to lose, Discard, or a successful Save.
    // False for Cancel (also every dismissal) and for a Save that failed (its notice is TrySave's, the draft is kept).
    public async Task<bool> ConfirmLeaveAsync()
    {
        // A page opened for viewing has nothing to lose: leaving it never asks (the window close reaches here too).
        if (IsReadOnly)
        {
            return true;
        }

        // An operation in flight finishes first (orchestrator decision for ITEM-20): afterwards its file is linked and in the
        // created-files set, or already removed by its own failure path, so the usual Save / Discard / Cancel decision covers it.
        if (HasPendingOperations)
        {
            await WaitForPendingOperationsAsync();
        }

        // The Contents typed so far enter the draft first: type-then-delete leaves nothing to lose, an unsynced edit does.
        SyncContents();
        if (!HasChanges)
        {
            // The draft is the saved ITEM: a created file it does not link (an undone "Add LINK") is removed, best effort.
            RemoveUnlinkedCreatedFiles();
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
        _discardLeftovers = _files.DeleteFiles(_createdFiles);
        _createdFiles.Clear();
        _keptCreatedFiles.Clear();

        // Discard takes effect on the page itself (code review 03 WR-01): leaving can fail (the return page reads the store), and
        // the page that then stays must not offer to save LINKs to the files just deleted, or bring them back with Undo.
        _pageHistory.Clear();
        Restore(_baseline);
        return true;
    }

    // The created files (as ManagedPath keys) that none of the LINK `targets` and no embedded link of `contents` references (code
    // review WR-07), and that the USER did not keep with "Remove link only". No other ITEM can reference a file created during this
    // page session, so the store is not read here; Save checks the other ITEMs anyway before it deletes anything.
    private List<string> UnlinkedCreatedFiles(IEnumerable<string> targets, string contents)
    {
        List<string> candidates = [.. _createdFiles
            .Select(file => ManagedPath.Normalize(file) ?? file)
            .Where(key => !_keptCreatedFiles.Contains(key))];
        if (candidates.Count == 0)
        {
            return candidates;
        }

        var referenced = ManagedFileReferences.ReferencedIn(targets, contents, candidates);
        return [.. candidates.Where(key => !referenced.Contains(key))];
    }

    private void RemoveUnlinkedCreatedFiles()
    {
        var unlinked = UnlinkedCreatedFiles(Draft.Links.Items.Select(link => link.Target), Draft.Contents);
        if (unlinked.Count > 0)
        {
            _discardLeftovers = _files.DeleteFiles(unlinked);
        }

        _createdFiles.Clear();
        _keptCreatedFiles.Clear();
    }

    // Registers an operation that a leave must wait for, and returns it to be awaited by its caller.
    private Task TrackPendingOperation(Task operation)
    {
        _pendingOperations.RemoveAll(pending => pending.IsCompleted);
        _pendingOperations.Add(operation);
        return operation;
    }

    // Awaits every tracked operation, without blocking the UI thread. Their failures are their own (each shows its notice), so they
    // are not rethrown here; an operation started meanwhile is awaited too.
    private async Task WaitForPendingOperationsAsync()
    {
        while (HasPendingOperations)
        {
            Task[] pending = [.. _pendingOperations];
            await Task.WhenAll(pending)
                .ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing | ConfigureAwaitOptions.ContinueOnCapturedContext);
            _pendingOperations.RemoveAll(operation => operation.IsCompleted);
        }
    }

    // Close ITEM PAGE 2b.3a: the page closes anyway; afterwards one notice, on the page the USER returns to, names each file left
    // on disk with its cause. A file that was already gone is no leftover (idempotency). On the application close there is no page
    // to return to, so the window path (MainWindow) does not call this.
    private void ShowDiscardLeftovers()
    {
        var leftovers = _discardLeftovers;
        _discardLeftovers = [];
        if (leftovers.Count == 0)
        {
            return;
        }

        var title = leftovers.Count == 1 ? "A file was left on disk" : "Files were left on disk";
        var detail = string.Join(" ", leftovers.Select(leftover => leftover.FileName + ": " + leftover.Cause))
            + " Your changes were discarded.";
        _notifications.ShowError(title, detail);
    }
}
