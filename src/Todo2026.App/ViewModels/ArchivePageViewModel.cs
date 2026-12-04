using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using Todo2026.App.Services;
using Todo2026.App.Services.Export;
using Todo2026.App.Services.Links;
using Todo2026.App.ViewModels.Dialogs;
using Todo2026.Core.Archive;
using Todo2026.Core.Domain;
using Todo2026.Core.History;
using Todo2026.Core.Storage;
using Todo2026.Core.Tags;

namespace Todo2026.App.ViewModels;

// The ARCHIVE PAGE (Show ARCHIVE PAGE, ARCH-01): every ARCHIVED ITEM as a card, in the ARCHIVE order the Core service gives.
// Disposable because it subscribes to the singleton session history: the DASHBOARD disposes a replaced page, which unsubscribes
// it so a page nobody sees no longer reacts to Undo or Redo (Pitfall 7).
public sealed partial class ArchivePageViewModel : ObservableObject, ICardPage, IDisposable
{
    private readonly ArchiveService _archive;
    private readonly TagService _tags;
    // The name rule of every dialog and step text: a name longer than 40 characters is cut to 39 plus an ellipsis.
    private const int NameLimit = 40;

    private readonly NotificationCenter _notifications;

    // The View flow opens the ITEM PAGE through the navigator; Reopen opens its confirmation dialog through the dialog host.
    private readonly DialogHost _dialogs;
    private readonly PageNavigator _navigator;

    // Export ARCHIVE (ARCH-05, D-22): Save As and the file write. Optional, so the plan 06-01 constructor stays callable; the
    // composition root resolves both, and Export is disabled while either is missing.
    private readonly IFileDialogs? _fileDialogs;
    private readonly ArchiveExporter? _exporter;

    // Export ARCHIVE 6b with "Delete ITEMs and files" (D-21): the managed files folder. Optional like the two above; without it the
    // exported ITEMs can still be deleted, but no file is offered for deletion.
    private readonly ManagedFileStore? _files;

    public ArchivePageViewModel(
        ArchiveService archive,
        TagService tags,
        SessionHistoryCommands history,
        NotificationCenter notifications,
        DialogHost dialogs,
        PageNavigator navigator,
        IFileDialogs? fileDialogs = null,
        ArchiveExporter? exporter = null,
        ManagedFileStore? files = null)
    {
        _fileDialogs = fileDialogs;
        _exporter = exporter;
        _files = files;
        _archive = archive;
        _tags = tags;
        _notifications = notifications;
        _dialogs = dialogs;
        _navigator = navigator;
        History = history;

        Suggestions.Accepted += OnSuggestionAccepted;
        Refresh();

        // Subscribe only after the first read succeeded, so a constructor that throws leaves no handler on the singleton history.
        History.Applied += OnHistoryApplied;
        _dialogs.PropertyChanged += OnDialogsChanged;
    }

    // The Undo/Redo pair shown in the page header.
    public SessionHistoryCommands History { get; }

    // One card per ARCHIVED ITEM, ArchivedDate most recent first, then CreatedDate most recent first (ARCH-01); while a filter is
    // applied, one card per matching ITEM in the order of the sort choice (Filter ARCHIVE step 4).
    public ObservableCollection<ArchiveCardViewModel> Items { get; } = [];

    // The number of ARCHIVED ITEMs in the store, filtered or not, as of the last refresh.
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEmpty))]
    [NotifyPropertyChangedFor(nameof(HasNoMatches))]
    [NotifyCanExecuteChangedFor(nameof(ExportCommand))]
    public partial int TotalCount { get; private set; }

    public bool IsDialogOpen => _dialogs.IsOpen;

    public Guid? PendingSelection { get; set; }

    public int IndexOfItem(Guid itemId) => IndexOfCard(itemId, 0);

    // No ARCHIVED ITEM: the page shows the empty state in place of the list (Show ARCHIVE PAGE 3a, D-05).
    public bool IsEmpty => TotalCount == 0;

    public void Dispose()
    {
        History.Applied -= OnHistoryApplied;
        _dialogs.PropertyChanged -= OnDialogsChanged;
    }

    // Raised after a reopened card left the list, with the index the card had (D-14): the view focuses the Reopen button of the
    // card now at that index, else of the previous card, else the filter field.
    public event EventHandler<int>? ReopenFocusRequested;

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

    // Reopen ITEM (ARCH-03, D-13, D-14): one confirmation, then one Core transaction puts the ITEM first on the BACKLOG as OPEN and
    // creates its missing TAGs again. The card leaves the list; the other cards keep their order (no re-sort, no re-read). Cancel
    // or a dismissal changes nothing. A Reopen the store refuses gives one calm notice, and nothing was written. While a dialog is
    // open nothing happens. The confirmation is awaited before the write, so no store transaction ever spans an await.
    public async Task ReopenAsync(Guid id)
    {
        if (_dialogs.IsOpen || Items.FirstOrDefault(candidate => candidate.Id == id) is not { } card)
        {
            return;
        }

        IReadOnlyList<string> missing;
        try
        {
            missing = _archive.MissingTagsOf(id);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            ShowReopenFailed(ex);
            return;
        }

        if (!await _dialogs.ShowAsync(new ConfirmationDialogViewModel("Reopen ITEM?", ReopenMessage(card.Title, missing), "Reopen")))
        {
            return;
        }

        try
        {
            _archive.Reopen(id);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            ShowReopenFailed(ex);
            return;
        }

        var index = Items.IndexOf(card);
        if (index >= 0)
        {
            Items.RemoveAt(index);
        }

        ForgetMatch(id);

        TotalCount = Math.Max(0, TotalCount - 1);
        ReopenFocusRequested?.Invoke(this, Math.Max(0, index));

        if (missing.Count > 0)
        {
            RefreshTagColors();
        }
    }

    // A Reopen that created TAGs again changes the badge color of the other ARCHIVED ITEMs that carry them (Edit TAG: the color of
    // the TAG with that name). The cards are updated where they are: no card moves, appears or leaves (Reopen ITEM 6).
    private void RefreshTagColors()
    {
        try
        {
            var tags = _tags.GetAllSorted();
            ReadTagData(tags, _archive.GetArchive());
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            _notifications.ShowRefreshFailed(ex);
            return;
        }

        foreach (var match in _matches)
        {
            Items.FirstOrDefault(card => card.Id == match.Item.Id)?.Update(match.Item, _colors);
        }
    }

    // D-13: "'Pay rent' will go back to the top of the BACKLOG as open." plus, when TAGs are created again,
    // " The TAG(s) 'a', 'b' will be created again." Names longer than 40 characters are cut as everywhere else (ui-ux-specs 2.1).
    private static string ReopenMessage(string title, IReadOnlyList<string> missingTags)
    {
        var message = $"'{Shorten(title)}' will go back to the top of the BACKLOG as open.";
        if (missingTags.Count > 0)
        {
            message += " The TAG(s) " + string.Join(", ", missingTags.Select(name => $"'{Shorten(name)}'")) + " will be created again.";
        }

        return message;
    }

    private static string Shorten(string name) => name.Length > NameLimit ? name[..(NameLimit - 1)] + "…" : name;

    private void ShowReopenFailed(Exception ex) =>
        _notifications.ShowError("The ITEM could not be reopened", StoreFailure.Describe(ex) + " Your data is unchanged.");

    // Reads the ARCHIVE and reconciles the card list against it: cards are moved, inserted or removed, never rebuilt, so the
    // scroll position and the recycled containers survive. The target is the whole ARCHIVE or, while a filter is applied, the
    // ITEMs it matches: every refresh re-applies the stored query, so the results follow the data. Reads only; nothing is written.
    public void Refresh()
    {
        var archive = _archive.GetArchive();
        var tags = _tags.GetAllSorted();

        ShowMatches(archive, tags);
        TotalCount = archive.Count;
        OnPropertyChanged(nameof(HasNoMatches));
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
