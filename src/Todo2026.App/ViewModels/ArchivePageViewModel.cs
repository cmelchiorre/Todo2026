using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using Todo2026.App.Services;
using Todo2026.Core.Archive;
using Todo2026.Core.Domain;
using Todo2026.Core.History;
using Todo2026.Core.Storage;
using Todo2026.Core.Tags;

namespace Todo2026.App.ViewModels;

// The ARCHIVE PAGE (Show ARCHIVE PAGE, ARCH-01): every ARCHIVED ITEM as a card, in the ARCHIVE order the Core service gives.
// Disposable because it subscribes to the singleton session history: the DASHBOARD disposes a replaced page, which unsubscribes
// it so a page nobody sees no longer reacts to Undo or Redo (Pitfall 7).
public sealed partial class ArchivePageViewModel : ObservableObject, IDisposable
{
    private readonly ArchiveService _archive;
    private readonly TagService _tags;
    private readonly NotificationCenter _notifications;

    // The View flow opens the ITEM PAGE through the navigator; Reopen (plan 06-06) opens the confirmation dialog through these.
    private readonly DialogHost _dialogs;
    private readonly PageNavigator _navigator;

    public ArchivePageViewModel(
        ArchiveService archive,
        TagService tags,
        SessionHistoryCommands history,
        NotificationCenter notifications,
        DialogHost dialogs,
        PageNavigator navigator)
    {
        _archive = archive;
        _tags = tags;
        _notifications = notifications;
        _dialogs = dialogs;
        _navigator = navigator;
        History = history;

        Refresh();

        // Subscribe only after the first read succeeded, so a constructor that throws leaves no handler on the singleton history.
        History.Applied += OnHistoryApplied;
    }

    // The Undo/Redo pair shown in the page header.
    public SessionHistoryCommands History { get; }

    // One card per ARCHIVED ITEM, ArchivedDate most recent first, then CreatedDate most recent first (ARCH-01).
    public ObservableCollection<ArchiveCardViewModel> Items { get; } = [];

    // The number of ARCHIVED ITEMs in the store.
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEmpty))]
    public partial int TotalCount { get; private set; }

    // No ARCHIVED ITEM: the page shows the empty state in place of the list (Show ARCHIVE PAGE 3a, D-05).
    public bool IsEmpty => TotalCount == 0;

    public void Dispose() => History.Applied -= OnHistoryApplied;

    // Open ITEM for Viewing (ARCH-02): the ITEM PAGE opens in Viewing mode. An ITEM that cannot be opened (it vanished, or its
    // record is damaged) gives one calm notice and the ARCHIVE PAGE stays as it is (IN-06 pattern): nothing was written.
    public void OpenItem(Guid id)
    {
        try
        {
            _navigator.ViewItem(id);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            _notifications.ShowError("The ITEM could not be opened", StoreFailure.Describe(ex) + " Your data is unchanged.");
        }
    }

    public Task ReopenAsync(Guid id) => _dialogs.IsOpen && id == Guid.Empty ? Task.CompletedTask : Task.CompletedTask;

    // Reads the ARCHIVE and reconciles the card list against it: cards are moved, inserted or removed, never rebuilt, so the
    // scroll position and the recycled containers survive. Reads only; nothing is written.
    public void Refresh()
    {
        var archive = _archive.GetArchive();
        var colors = _tags.GetAllSorted().ToDictionary(tag => Tag.KeyOf(tag.Name), tag => tag.Color);

        Reconcile(archive, colors);
        TotalCount = archive.Count;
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
                Items.Insert(i, new ArchiveCardViewModel(item, this, colors));
            }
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

    // After every Undo or Redo the list is re-read from the committed data (an Undo on another page can archive or bring back
    // an ITEM, or change a TAG color).
    private void OnHistoryApplied(object? sender, HistoryAppliedEventArgs args) => TryRefresh(dataChanged: true);

    // The refresh that follows a write or a restore. A read failure never leaves the page: it would reach the global handler and
    // show a raw message. The notice is shown only when the data did change ("The list could not be refreshed").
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
}
