using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Todo2026.App.Services;
using Todo2026.App.Services.Email;
using Todo2026.App.Services.ItemExport;
using Todo2026.App.Services.Links;
using Todo2026.Core.Backlog;
using Todo2026.Core.Domain;
using Todo2026.Core.Links;
using Todo2026.Core.Storage;
using Todo2026.Core.Tags;

namespace Todo2026.App.ViewModels;

// The editable ITEM PAGE. The fields live in an immutable ItemDraft that is compared by value with its baseline (the last
// persisted values), so "has unsaved changes" is simply draft != baseline (D-14). Nothing is written while the USER types:
// only Save writes, through ItemEditService. The page is disposable because it listens to the singleton DialogHost.
public sealed partial class ItemPageViewModel : ObservableObject, IPendingEdit, IDisposable
{
    private readonly ItemEditService _editService;
    private readonly DialogHost _dialogs;
    private readonly NotificationCenter _notifications;
    private readonly PageNavigator _navigator;
    private readonly TagService _tagService;
    private readonly TargetOpener _opener;
    private readonly ManagedFileStore _files;
    private readonly IEmailConverter _emailConverter;
    private ItemDraft _baseline;
    private Func<Guid, ItemDraft, Item>? _create;
    private readonly bool _isReadOnly;
    private readonly DateOnly? _archivedDate;

    public ItemPageViewModel(
        Item item,
        ItemEditService editService,
        DialogHost dialogs,
        NotificationCenter notifications,
        PageNavigator navigator,
        TagService tagService,
        TargetOpener opener,
        ManagedFileStore files,
        IEmailConverter? emailConverter = null,
        IItemClipboard? clipboard = null)
    {
        // Where "Copy item" writes; the real clipboard unless a test passes its own.
        _clipboard = clipboard ?? new SystemItemClipboard();
        _tagService = tagService;
        _opener = opener;
        _files = files;

        // The converter of dragged emails (ITEM-13, D-20, D-22). The composition root passes the registered one; a page built
        // without it (the tests of other features) gets the real converter, which is stateless and touches neither disk nor network.
        _emailConverter = emailConverter ?? new MsgEmailConverter();
        _editService = editService;
        _dialogs = dialogs;
        _notifications = notifications;
        _navigator = navigator;

        // The page history and its Undo/Redo commands (ItemPageViewModel.History.cs); built before the draft is first set.
        History = new SessionHistoryCommands(_pageHistory, dialogs, notifications) { PendingEdit = this };

        Suggestions.Accepted += OnSuggestionAccepted;
        Suggestions.PropertyChanged += OnSuggestionsChanged;

        Id = item.Id;
        _archivedDate = item.ArchivedDate;
        LoadTagColors();
        _baseline = ItemDraft.From(item);
        Draft = _baseline;

        _dialogs.PropertyChanged += OnDialogsChanged;
    }

    public Guid Id { get; }

    // Create New ITEM: set for a page on a new ITEM. It writes the ITEM at the first Save; later Saves update it.
    public Func<Guid, ItemDraft, Item>? Create
    {
        get => _create;
        init => _create = value;
    }

    // True until the new ITEM has been saved for the first time.
    public bool IsNew => _create is not null;

    // True when the page shows the ITEM for viewing only (Open ITEM for Viewing, D-09): the view-page factory sets it. The Links
    // commands consult it (D-05), Save and the change flags ignore everything (D-10, D-12), and the page history is unavailable,
    // so the page Undo and Redo buttons are disabled.
    public bool IsReadOnly
    {
        get => _isReadOnly;
        init
        {
            _isReadOnly = value;
            History.IsAvailable = !value;
        }
    }

    // The pill of the top bar in Viewing mode (D-11), with the ArchivedDate in the USER's short date format; empty on an editable
    // page. A record written by another program without an ArchivedDate still says it is read only.
    public string ReadOnlyIndicatorText => !IsReadOnly
        ? ""
        : _archivedDate is { } archived ? "Read only · archived " + DateText.Format(archived) : "Read only";

    public bool IsReadOnlyIndicatorVisible => IsReadOnly;

    // The "Scheduled" pill of the top bar (§1.11): shown on an editable page whose DRAFT has Status SCHEDULED (Ctrl+P changes it).
    // An archived ITEM (Viewing) has the lock pill instead.
    public bool IsScheduledIndicatorVisible => !IsReadOnly && Draft.Status == ItemStatus.Scheduled;

    [ObservableProperty]
    public partial ItemDraft Draft { get; private set; }

    // True when the draft differs from the persisted values by value (typing the persisted text back is no change), or the
    // Contents editor holds typing that is not in the draft yet (it is synced before any decision that matters). Never in Viewing
    // mode (Pitfall 9): nothing there can change the ITEM, and the Contents editor may report its first load as a change.
    public bool HasChanges => !IsReadOnly && (Draft != _baseline || ContentsDirty);

    public string Title
    {
        get => Draft.Title;
        set => Draft = Draft with { Title = value ?? "" };
    }

    public string Description
    {
        get => Draft.Description;
        set => Draft = Draft with { Description = value ?? "" };
    }

    // D-01: a blank or whitespace-only Title is accepted in the draft; this signals it and disables Save.
    public bool IsTitleRequiredVisible => !Draft.IsTitleValid;

    // The sentence of the pill under the Title; empty while the Title is valid (the pill is then collapsed anyway).
    public string TitleRequiredMessage => IsTitleRequiredVisible ? ItemDraft.TitleRequiredMessage : "";

    public string SaveToolTip => Draft.IsTitleValid ? "Save (Ctrl+S)" : ItemDraft.TitleRequiredMessage;

    // Raised when something asks the view to put the caret in the Title and select its text (Ctrl+T, D-11).
    public event EventHandler? TitleFocusRequested;

    // Raised after a successful Save, once the draft is the new baseline.
    public event EventHandler? Saved;

    public void FocusTitle() => TitleFocusRequested?.Invoke(this, EventArgs.Empty);

    public void Dispose()
    {
        _disposed = true;
        _dialogs.PropertyChanged -= OnDialogsChanged;
        History.Dispose();
    }

    [RelayCommand(CanExecute = nameof(CanSave))]
    private void Save() => TrySave();

    // Never behind an open dialog (the Phase 2 rule); only a changed draft with a valid Title can be saved; never in Viewing mode
    // (D-10, T-06-06).
    private bool CanSave() => !IsReadOnly && HasChanges && Draft.IsTitleValid && !_dialogs.IsOpen;

    // Writes the draft. On success the saved (normalized) values become the draft and the baseline. On failure one calm
    // notice is shown and the draft stays exactly as the USER typed it.
    public bool TrySave()
    {
        // The Contents typed so far enter the draft first, so Ctrl+S with the caret still in the editor saves what was typed.
        SyncContents();

        // A Contents the serializer could not write is still dirty (its notice is shown): nothing is written, the draft and the
        // editor keep what the USER typed (D-30, WR-04).
        if (ContentsDirty)
        {
            return false;
        }

        // The text being typed is committed first, so a failed Save keeps it as a step and a successful one empties it with the rest.
        FlushTextEdit();

        // The files the USER chose to delete, captured before the record is written (the rebase below empties the staging).
        var staged = Draft.StagedDeletions;

        Item saved;
        try
        {
            saved = _create is null ? _editService.Save(Id, Draft) : _create(Id, Draft);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            // Save ITEM 2a: nothing was written, so no staged file is deleted; the draft keeps its staging.
            // A draft the Core refused says why itself (code review 03 WR-02); StoreFailure reads an ArgumentException as a bad path.
            var cause = ex is ArgumentException { ParamName: "draft" } refused
                ? refused.Message.Replace(" (Parameter 'draft')", "", StringComparison.Ordinal)
                : StoreFailure.Describe(ex);
            _notifications.ShowError("The ITEM could not be saved", cause + " Your data is unchanged.");
            return false;
        }

        _create = null;

        // D-13: a Save leaves nothing to undo in either history (the service emptied the session history after its commit).
        // An open text visit is re-based on the saved draft, so leaving the field afterwards records no step.
        _baseline = ItemDraft.From(saved);
        RebaseTextEdit(_baseline);
        _pageHistory.Clear();
        Draft = _baseline;
        RaiseDraftChanged();

        // Save ITEM postcondition (D-13): the files created on this page are now saved with the ITEM, so none was created "since
        // the last save" any more; Discard (plan 05-18) deletes only what is still in the set.
        // A created file the saved ITEM does not link (its "Add LINK" was undone) belongs to nothing: it is deleted with the staged
        // files, unless the USER kept it with "Remove link only" or by editing its LINK to another target (CR-02).
        var unlinked = UnlinkedCreatedFiles(saved.Links.Select(link => link.Target), saved.Contents);
        _createdFiles.Clear();
        _keptCreatedFiles.Clear();

        // Save ITEM 3 (D-13, D-26): only now, after the commit, the staged files are deleted, in the order they were staged.
        DeleteStagedFiles(staged, saved, unlinked);
        Saved?.Invoke(this, EventArgs.Empty);
        return true;
    }

    // Deletes the staged files and the unlinked created files that nothing still references (code review WR-07): no LINK and no
    // embedded link of the saved ITEM (a LINK to the same file added back before Save keeps it), and no LINK and no embedded link of
    // any other stored ITEM. A file left on disk never fails the Save: one notice names each file with its cause (Save ITEM 3a).
    private void DeleteStagedFiles(StagedDeletions staged, Item saved, List<string> unlinkedCreated)
    {
        if (staged.Keys.Count == 0 && unlinkedCreated.Count == 0)
        {
            return;
        }

        List<string> candidates = [.. staged.Keys.Concat(unlinkedCreated).Distinct(ManagedPath.KeyComparer)];
        var stillReferenced = ManagedFileReferences.ReferencedIn(saved.Links.Select(link => link.Target), saved.Contents, candidates);
        stillReferenced.UnionWith(ManagedFilesReferencedByOtherItems([.. candidates.Where(key => !stillReferenced.Contains(key))]));
        var leftovers = _files.DeleteFiles(candidates.Where(key => !stillReferenced.Contains(ManagedPath.Normalize(key) ?? key)));
        if (leftovers.Count == 0)
        {
            return;
        }

        var title = leftovers.Count == 1 ? "A file was left on disk" : "Files were left on disk";
        var detail = string.Join(" ", leftovers.Select(leftover => leftover.FileName + ": " + leftover.Cause)) + " The ITEM was saved.";
        _notifications.ShowError(title, detail);
    }

    partial void OnDraftChanged(ItemDraft value)
    {
        RaiseDraftChanged();

        // The typing of an open text visit is a pending edit: Undo offers and names it while the USER types.
        if (_visit is not null)
        {
            History.NotifyPendingChanged();
        }
    }

    private void RaiseDraftChanged()
    {
        OnPropertyChanged(nameof(Title));
        OnPropertyChanged(nameof(Description));
        OnPropertyChanged(nameof(HasChanges));
        OnPropertyChanged(nameof(IsTitleRequiredVisible));
        OnPropertyChanged(nameof(TitleRequiredMessage));
        OnPropertyChanged(nameof(SaveToolTip));
        SaveCommand.NotifyCanExecuteChanged();
        RaisePropertiesChanged();
        RefreshTagBadges();
        RefreshLinkRows();
    }

    // True while a dialog is open; the tag bar ends a badge drag when it opens (ui-ux-specs 1.10).
    public bool IsDialogOpen => _dialogs.IsOpen;

    private void OnDialogsChanged(object? sender, PropertyChangedEventArgs args)
    {
        if (args.PropertyName == nameof(DialogHost.IsOpen))
        {
            OnPropertyChanged(nameof(IsDialogOpen));
            SaveCommand.NotifyCanExecuteChanged();
            EditLinkCommand.NotifyCanExecuteChanged();
            NotifyLinkCommandsChanged();
            NewDocumentCommand.NotifyCanExecuteChanged();
        }
    }
}
