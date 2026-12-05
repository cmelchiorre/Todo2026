using System.Collections.ObjectModel;
using System.Collections.Specialized;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Todo2026.App.Services;
using Todo2026.App.Services.Links;
using Todo2026.App.ViewModels.Dialogs;
using Todo2026.Core.Backlog;
using Todo2026.Core.Domain;
using Todo2026.Core.History;
using Todo2026.Core.Links;
using Todo2026.Core.Storage;
using Todo2026.Core.Tags;

namespace Todo2026.App.ViewModels;

// A completed grip drag: move the ITEM to the zero-based index it occupies in the resulting list.
public sealed record MoveRequest(Guid ItemId, int TargetIndex);

// Disposable because it subscribes to the singleton session history: the DASHBOARD disposes a replaced page, which
// unsubscribes it so a page nobody sees no longer reacts to Undo or Redo.
public sealed partial class BacklogPageViewModel : ObservableObject, ICardPage, IDisposable
{
    private readonly BacklogService _service;
    private readonly BacklogRepository _backlog;
    private readonly DialogHost _dialogs;
    private readonly PageNavigator _navigator;
    private readonly NotificationCenter _notifications;
    private readonly TagService _tags;
    private readonly ManagedFileStore _files;

    public BacklogPageViewModel(
        BacklogService service,
        BacklogRepository backlog,
        DialogHost dialogs,
        PageNavigator navigator,
        SessionHistoryCommands history,
        NotificationCenter notifications,
        TagService tags,
        ManagedFileStore files)
    {
        _service = service;
        _backlog = backlog;
        _dialogs = dialogs;
        _navigator = navigator;
        _notifications = notifications;
        _tags = tags;
        _files = files;
        History = history;

        Items.CollectionChanged += OnItemsChanged;
        Suggestions.Accepted += OnSuggestionAccepted;
        Refresh();

        // Subscribe only after the first read succeeded, so a constructor that throws leaves no handler on the singleton history.
        History.Applied += OnHistoryApplied;
    }

    // The Undo/Redo pair shown in the page header (D-15).
    public SessionHistoryCommands History { get; }

    public void Dispose() => History.Applied -= OnHistoryApplied;

    // Asks the view to scroll a card into view and highlight it softly (D-17). Raised only for a card that is listed.
    public event EventHandler<Guid>? RevealRequested;

    public void Reveal(Guid itemId)
    {
        if (Items.Any(card => card.Id == itemId))
        {
            RevealRequested?.Invoke(this, itemId);
        }
    }

    // One card per OPEN or SCHEDULED ITEM in the persisted current ordering (BKLG-01). Empty means no such ITEM (BKLG-02).
    public ObservableCollection<BacklogCardViewModel> Items { get; } = [];

    // The day the list was last built or refreshed; expiry is judged against it, with no timer (D-24).
    public DateOnly Today { get; private set; }

    public bool IsDialogOpen => _dialogs.IsOpen;

    public Guid? PendingSelection { get; set; }

    public int IndexOfItem(Guid itemId) => IndexOfCard(itemId, 0);

    // True when the BACKLOG itself holds no ITEM, whatever the filter shows (BKLG-02). A filter with no result is HasNoMatches.
    public bool IsEmpty => TotalCount == 0;

    public bool HasItems => Items.Count > 0;

    // Reads the BACKLOG and reconciles the card list against it: cards are moved, inserted or removed, never rebuilt,
    // so scroll position and containers survive. The target is the whole ordering or, while a filter is applied, the
    // ITEMs it matches in rank order: every refresh re-applies the stored query, so the results follow the data
    // (Filter BACKLOG, Additional Information). Reads only; nothing is written.
    public void Refresh()
    {
        Today = _service.Today();
        var ordered = _backlog.GetOrderedBacklog();
        var target = _appliedFilter is { } query ? Match(ordered, query) : ordered;

        var tags = _tags.GetAllSorted();
        var colors = tags.ToDictionary(tag => Tag.KeyOf(tag.Name), tag => tag.Color);
        SetTagNames([.. tags.Select(tag => tag.Name)]);

        TotalCount = ordered.Count;
        Reconcile(target, colors);
        foreach (var card in Items)
        {
            card.NotifyFilteredChanged();
        }

        NotifyListState();
    }

    private void Reconcile(IReadOnlyList<Item> target, IReadOnlyDictionary<string, string> colors)
    {
        var ids = target.Select(item => item.Id).ToHashSet();
        for (var i = Items.Count - 1; i >= 0; i--)
        {
            if (!ids.Contains(Items[i].Id))
            {
                Items.RemoveAt(i);
            }
        }

        for (var i = 0; i < target.Count; i++)
        {
            var item = target[i];
            if (i < Items.Count && Items[i].Id == item.Id)
            {
                Items[i].Update(item, colors);
                continue;
            }

            var from = IndexOfCard(item.Id, i + 1);
            if (from >= 0)
            {
                Items.Move(from, i);
                Items[i].Update(item, colors);
            }
            else
            {
                Items.Insert(i, new BacklogCardViewModel(item, this, colors));
            }
        }
    }

    [RelayCommand]
    private async Task NewItemAsync()
    {
        var result = await _dialogs.ShowAsync(new CaptureItemDialogViewModel());
        if (result is null)
        {
            return;
        }

        Item item;
        try
        {
            item = _service.Create(result.Title, result.Description);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            _notifications.ShowError("The ITEM could not be created", StoreFailure.Describe(ex) + " Your data is unchanged.");
            TryRefresh(dataChanged: false);
            return;
        }

        TryRefresh(dataChanged: true);

        // Create New ITEM step 7: the new ITEM opens on the ITEM PAGE. If that fails the ITEM stays created and first on
        // the BACKLOG (and undoable); nothing is rolled back.
        try
        {
            _navigator.OpenItem(item.Id);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            _notifications.ShowError("The ITEM could not be opened", StoreFailure.Describe(ex) + " The new ITEM is first on the BACKLOG.");
        }
    }

    // Toggle ITEM Status from a card. The card view model is updated in place by Refresh, never re-created, so the card
    // keeps its position and container. A failure shows one calm notice and leaves the data as it was.
    public void ToggleStatus(Guid id)
    {
        var dataChanged = true;
        try
        {
            _service.ToggleStatus(id);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            _notifications.ShowError("The status could not be changed", StoreFailure.Describe(ex) + " Your data is unchanged.");
            dataChanged = false;
        }

        TryRefresh(dataChanged);
    }

    // Unschedule All ITEMs: reaches every SCHEDULED ITEM, also the ones a filter hides. Cards are updated in place.
    // The dialog is awaited before the write, so no transaction spans the await; Cancel and every dismissal change nothing.
    [RelayCommand]
    private async Task UnscheduleAllAsync()
    {
        if (_dialogs.IsOpen)
        {
            return;
        }

        var dataChanged = false;
        try
        {
            // Counted on the whole BACKLOG, not on the cards shown: a filter may hide SCHEDULED ITEMs.
            var count = _backlog.GetOrderedBacklog().Count(item => item.Status == ItemStatus.Scheduled);
            if (count == 0)
            {
                return;
            }

            var message = count == 1 ? "1 scheduled item will be set back to open." : $"{count} scheduled items will be set back to open.";
            if (!await _dialogs.ShowAsync(new ConfirmationDialogViewModel("Unschedule all?", message, "Unschedule all")))
            {
                return;
            }

            dataChanged = _service.UnscheduleAll();
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            _notifications.ShowError("The statuses could not be changed", StoreFailure.Describe(ex) + " Your data is unchanged.");
        }

        TryRefresh(dataChanged);
    }

    // Order BACKLOG, Default Ordering (BKLG-09). The reconcile in Refresh moves the existing card view models, so their
    // containers and the scroll position survive. Disabled while filtered results are shown (BKLG-13), and the body refuses
    // too: the persisted ordering is never written from a filtered view. A failure shows one calm notice and leaves the
    // ordering and the history as they were.
    [RelayCommand(CanExecute = nameof(CanReorder))]
    private void ApplyDefaultOrder()
    {
        if (IsFiltered)
        {
            return;
        }

        var dataChanged = false;
        try
        {
            dataChanged = _service.ApplyDefaultOrder();
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            _notifications.ShowError("The order could not be changed", StoreFailure.Describe(ex) + " Your data is unchanged.");
        }

        TryRefresh(dataChanged);
    }

    // Order BACKLOG, Manual Ordering (BKLG-10): the grip drag reports the card and the zero-based index it should occupy.
    // The reconcile in Refresh moves the existing card view model. A failure shows one calm notice and changes nothing.
    [RelayCommand(CanExecute = nameof(CanReorder))]
    private void MoveItem(MoveRequest request)
    {
        // Safety net: a drop that completes behind a modal dialog, or while filtered results are shown, writes nothing
        // (the dialog's capture release normally cancels the drag first). No notice and no refresh: nothing happened.
        if (_dialogs.IsOpen || IsFiltered)
        {
            return;
        }

        var dataChanged = false;
        try
        {
            dataChanged = _service.MoveItem(request.ItemId, request.TargetIndex);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            _notifications.ShowError("The ITEM could not be moved", StoreFailure.Describe(ex) + " Your data is unchanged.");
        }

        TryRefresh(dataChanged);
    }

    // Delete or Archive ITEM (BKLG-06): the dialog is awaited before any service call, so no transaction spans the await
    // and the store is untouched while the dialog is open. Cancel (also the default and every dismissal) changes nothing.
    // No toast on success (D-17): the card simply leaves the list.
    public async Task ArchiveOrDeleteAsync(Guid id)
    {
        var card = Items.FirstOrDefault(candidate => candidate.Id == id);
        // A second Ctrl+Delete can arrive before the dialog takes the focus off the card.
        if (card is null || _dialogs.IsOpen)
        {
            return;
        }

        var choice = await _dialogs.ShowAsync(new ArchiveDeleteDialogViewModel(card.Title));
        switch (choice)
        {
            case ArchiveDeleteChoice.Archive:
            {
                var archived = true;
                try
                {
                    _service.Archive(id);
                }
                catch (Exception ex) when (ex is not OutOfMemoryException)
                {
                    _notifications.ShowError("The ITEM could not be archived", StoreFailure.Describe(ex) + " Your data is unchanged.");
                    archived = false;
                }

                TryRefresh(archived);
                break;
            }

            case ArchiveDeleteChoice.Delete:
                await DeleteAsync(id, card.Title);
                break;

            case ArchiveDeleteChoice.Cancel:
            default:
                // Use case 3b: Cancel, Esc and every dismissal change nothing.
                break;
        }
    }

    // Delete or Archive ITEM 3a (BKLG-07, BKLG-08; D-13, D-26). The managed files of the ITEM are read before the managed-files
    // dialog and nothing is written while it is open. An ITEM without managed files is deleted with no further question (3a.1):
    // the Delete choice was the deliberate act. Otherwise the USER chooses "Delete ITEM and files", "Delete ITEM only" or Cancel
    // (3a.2-3a.5). Both delete choices reach the same single deletion of the record below; the files follow only after the record
    // is gone, only for "Delete ITEM and files", and only through ManagedFileStore, best effort (3a.3a).
    private async Task DeleteAsync(Guid id, string title)
    {
        IReadOnlyList<ManagedLinkFile> managed;
        try
        {
            // Only the files no other ITEM references (code review WR-07): a file another ITEM still links to is neither listed nor
            // deleted, and an ITEM left with none is deleted through the plain flow (3a.1). A folder under Files\ is no managed file
            // (code review IN-05): it is left out, so it is never listed and never reported as deleted.
            managed = [.. _service.ManagedFilesToDeleteWith(id).Where(file => !_files.IsFolder(file.RelativeTarget))];
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            _notifications.ShowError("The ITEM could not be deleted", StoreFailure.Describe(ex) + " Your data is unchanged.");
            TryRefresh(dataChanged: false);
            return;
        }

        var choice = DeleteItemFilesChoice.ItemOnly;
        if (managed.Count > 0)
        {
            choice = await _dialogs.ShowAsync(new DeleteItemFilesDialogViewModel(title, managed));
            if (choice is not (DeleteItemFilesChoice.ItemOnly or DeleteItemFilesChoice.ItemAndFiles))
            {
                return; // 3a.5: Cancel, Esc and every dismissal change nothing and touch no file
            }
        }

        // The single call site of the permanent deletion (STORE-05). The service empties the session history.
        var deleted = true;
        try
        {
            _service.DeletePermanently(id);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            // 3c: the ITEM is gone (or the store failed); no file is touched.
            _notifications.ShowError("The ITEM could not be deleted", StoreFailure.Describe(ex) + " Your data is unchanged.");
            deleted = false;
        }

        if (deleted && choice == DeleteItemFilesChoice.ItemAndFiles)
        {
            ReportFilesLeftOnDisk(_files.DeleteFiles(managed.Select(file => file.RelativeTarget)));
        }

        TryRefresh(deleted);
    }

    // 3a.3a: a file that could not be deleted never undoes the deletion of the ITEM; one notice names each file left on disk with
    // its cause, in the order of the LINKs, and says the ITEM was deleted ("Your data is unchanged." would be false here). A file
    // that no longer exists is not a leftover.
    private void ReportFilesLeftOnDisk(IReadOnlyList<FileLeftOnDisk> leftovers)
    {
        if (leftovers.Count == 0)
        {
            return;
        }

        var title = leftovers.Count == 1 ? "A file was left on disk" : "Files were left on disk";
        var detail = string.Join(" ", leftovers.Select(leftover => leftover.FileName + ": " + leftover.Cause)) + " The ITEM was deleted.";
        _notifications.ShowError(title, detail);
    }

    // Open ITEM for Editing (BKLG-16): a navigation, not a modification. The DASHBOARD shows the ITEM PAGE. An ITEM PAGE that cannot
    // be built (the ITEM vanished, a damaged record) gives one calm notice and the BACKLOG stays (D-30, Phase 2 review IN-06; the
    // ARCHIVE's Open ITEM for Viewing has the same guard).
    public void OpenItem(Guid id)
    {
        try
        {
            _navigator.OpenItem(id);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            _notifications.ShowError("The ITEM could not be opened", StoreFailure.Describe(ex) + " Your data is unchanged.");
        }
    }

    // After every Undo or Redo the list is re-read from the committed data, then the affected card is revealed (D-17).
    // A card is revealed only from a list that was actually re-read.
    private void OnHistoryApplied(object? sender, HistoryAppliedEventArgs args)
    {
        if (TryRefresh(dataChanged: true) && args.Step.AffectedItemId is { } affected)
        {
            Reveal(affected);
        }
    }

    // The refresh that follows a write or a restore. A read failure never leaves the page command: it would reach the
    // global handler and show a raw message (review WR-05). The notice is shown only when the data did change; after an
    // unchanged store the list on screen still matches the data, so a second notice would only add noise.
    private bool TryRefresh(bool dataChanged)
    {
        try
        {
            Refresh();
            return true;
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            if (dataChanged)
            {
                _notifications.ShowRefreshFailed(ex);
            }

            return false;
        }
    }

    private int IndexOfCard(Guid id, int startAt)
    {
        for (var i = startAt; i < Items.Count; i++)
        {
            if (Items[i].Id == id)
            {
                return i;
            }
        }

        return -1;
    }

    private void OnItemsChanged(object? sender, NotifyCollectionChangedEventArgs e) => NotifyListState();
}
