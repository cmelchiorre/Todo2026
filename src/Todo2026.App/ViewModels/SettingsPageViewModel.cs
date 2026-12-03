using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Todo2026.App.Services;
using Todo2026.App.ViewModels.Dialogs;
using Todo2026.Core.History;
using Todo2026.Core.Settings;
using Todo2026.Core.Startup;
using Todo2026.Core.Storage;
using Todo2026.Core.Tags;

namespace Todo2026.App.ViewModels;

// Shows the Data Path in an editable field with Change (D-24), why it cannot be used when it is unavailable, and the global TAG
// set below it. While the Data Path is unavailable the field and Change are the recovery path (Change Data Path 3b).
//
// Disposable because it subscribes to the singleton session history: the DASHBOARD disposes a replaced page, which
// unsubscribes it so a page nobody sees no longer reacts to Undo or Redo.
public sealed partial class SettingsPageViewModel : ObservableObject, IDisposable
{
    private const int StepNameLimit = 40;

    private readonly StartupResult _startup;
    private readonly DialogHost _dialogs;
    private readonly NotificationCenter _notifications;
    private readonly TagService? _tags;
    private readonly AppReloader? _reloader;
    private readonly IFileDialogs? _fileDialogs;

    // The TagService is null when the store is unavailable (it is registered only when the store is ready); the TAG
    // section is then not shown.
    public SettingsPageViewModel(
        StartupResult startup,
        SessionHistoryCommands history,
        DialogHost dialogs,
        NotificationCenter notifications,
        TagService? tags = null,
        AppReloader? reloader = null,
        IFileDialogs? fileDialogs = null)
    {
        _startup = startup;
        _dialogs = dialogs;
        _notifications = notifications;
        _tags = tags;
        _reloader = reloader;
        _fileDialogs = fileDialogs;
        History = history;
        DataPathText = startup.DataPath;

        Tags.CollectionChanged += OnTagsChanged;
        TryRefresh(dataChanged: true);

        // Subscribe after the first read, so a page that never came to be leaves no handler on the singleton history.
        History.Applied += OnHistoryApplied;
        _dialogs.PropertyChanged += OnDialogsChanged;
    }

    // The shared Undo/Redo pair of the page header.
    public SessionHistoryCommands History { get; }

    public string DataPath => _startup.DataPath;

    public bool IsDataPathAvailable => _startup.Status == StoreStatus.Ready;

    public bool IsDataPathUnavailable => !IsDataPathAvailable;

    public string? UnavailableCause => _startup.UnavailableCause;

    public string SettingsFilePath => _startup.SettingsFilePath;

    // The editable Data Path field (D-24): the full current path at first, then whatever the USER types or browses to.
    [ObservableProperty]
    public partial string DataPathText { get; set; }

    // False while the store is unavailable: the TAG section is not shown (Show SETTINGS PAGE 4).
    public bool HasTagList => _tags is not null;

    // The TAGs of the global set, alphabetical ignoring case (Show SETTINGS PAGE 4).
    public ObservableCollection<SettingsTagItem> Tags { get; } = [];

    // True with no TAG: the section shows the empty-state message (Show SETTINGS PAGE 4a).
    public bool IsTagListEmpty => Tags.Count == 0;

    public bool HasTags => Tags.Count > 0;

    public void Dispose()
    {
        History.Applied -= OnHistoryApplied;
        _dialogs.PropertyChanged -= OnDialogsChanged;
    }

    // Create new TAG (SETT-05): the dialog is awaited before any service call, so no transaction spans the await and the
    // store is untouched while the dialog is open. Cancel and every dismissal change nothing. A name that exists only
    // recolors that TAG (the service decides). A failure shows one calm notice and leaves the list as the store holds it.
    [RelayCommand(CanExecute = nameof(CanOpenTagDialog))]
    private async Task NewTagAsync()
    {
        if (_tags is null)
        {
            return;
        }

        TagEditorDialogViewModel dialog;
        try
        {
            var usedColors = _tags.GetAllSorted().Select(tag => tag.Color).ToList();
            dialog = new TagEditorDialogViewModel(
                TagEditorMode.Create,
                "",
                TagColors.PickUnused(usedColors, Random.Shared),
                TagColors.Palette,
                name => OtherTagName(name, exceptId: null));
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            _notifications.ShowRefreshFailed(ex);
            return;
        }

        if (await _dialogs.ShowAsync(dialog) is not { } result)
        {
            return;
        }

        try
        {
            _tags.CreateOrRecolor(result.Name, result.Color);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            _notifications.ShowError("The TAG could not be saved", StoreFailure.Describe(ex) + " Your data is unchanged.");
            TryRefresh(dataChanged: false);
            return;
        }

        TryRefresh(dataChanged: true);
    }

    // Edit TAG (SETT-06): the same dialog, prefilled. A rename reaches every OPEN or SCHEDULED ITEM that carries the TAG
    // (the service does that in one transaction).
    [RelayCommand(CanExecute = nameof(CanOpenTagDialog))]
    private async Task EditTagAsync(SettingsTagItem? tag)
    {
        if (_tags is null || tag is null)
        {
            return;
        }

        var dialog = new TagEditorDialogViewModel(
            TagEditorMode.Edit,
            tag.Name,
            tag.Color,
            TagColors.Palette,
            name => OtherTagName(name, tag.Id));
        if (await _dialogs.ShowAsync(dialog) is not { } result)
        {
            return;
        }

        try
        {
            _tags.Edit(tag.Id, result.Name, result.Color);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            _notifications.ShowError("The TAG could not be saved", StoreFailure.Describe(ex) + " Your data is unchanged.");
            TryRefresh(dataChanged: false);
            return;
        }

        TryRefresh(dataChanged: true);
    }

    // Delete TAG (SETT-07): at once when no OPEN or SCHEDULED ITEM carries it; otherwise the shared confirmation dialog (the
    // one of Undo and Redo, ui-ux-specs 2.1) names how many ITEMs lose it and the TAG goes only on Delete. The dialog is
    // awaited before the service runs, and Cancel changes nothing. The deletion is one undoable step.
    [RelayCommand(CanExecute = nameof(CanOpenTagDialog))]
    private async Task DeleteTagAsync(SettingsTagItem? tag)
    {
        if (_tags is null || tag is null)
        {
            return;
        }

        try
        {
            var carriers = _tags.CountActiveCarriers(tag.Id);
            if (carriers > 0)
            {
                var noun = carriers == 1 ? "ITEM" : "ITEMs";
                var question = new ConfirmationDialogViewModel(
                    "Delete TAG?",
                    $"The TAG '{Shorten(tag.Name)}' will be removed from {carriers} {noun} on the BACKLOG. Undo can bring it back until your next change.",
                    "Delete");
                if (!await _dialogs.ShowAsync(question))
                {
                    return;
                }
            }

            _tags.Delete(tag.Id);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            _notifications.ShowError("The TAG could not be deleted", StoreFailure.Describe(ex) + " Your data is unchanged.");
            TryRefresh(dataChanged: false);
            return;
        }

        TryRefresh(dataChanged: true);
    }

    // Change Data Path (D-24, D-25): 2a prepares the target (created if missing, probed for writing). A refusal changes nothing
    // and shows the three-part notice; a folder the check created is taken back.
    // - Available Data Path without data (3a, D-26): no confirmation; the reloader stores the target, reloads and removes the
    //   empty old store.
    // - Available Data Path with data (steps 3-7, D-27): the Move / Cancel confirmation, then the reloader moves the data and reloads.
    // - Unavailable Data Path (3b, 7a): the reloader stores the target in settings.yaml and reloads, nothing is moved.
    // Either reload replaces and disposes this page.
    [RelayCommand(CanExecute = nameof(CanChangeDataPath))]
    private async Task ChangeDataPathAsync()
    {
        if (_reloader is null)
        {
            return;
        }

        if (!DataPathChange.TryPrepareTarget(DataPathText, _reloader.BaseDirectory, out var target, out var cause))
        {
            ShowDataPathNotChanged(cause);
            return;
        }

        // 2b in both states, 2c only while the current Data Path is available (3b accepts a folder with data).
        if (DataPathChange.CheckTarget(DataPath, target.FullPath, IsDataPathAvailable) is { } refusal)
        {
            DataPathChange.RemoveCreatedFolder(target);
            ShowDataPathNotChanged(refusal);
            return;
        }

        // The move and 3a never go through a link under Files: refused here, with nothing changed. 3b removes nothing.
        if (IsDataPathAvailable && DataPathChange.CheckSource(DataPath) is { } linked)
        {
            DataPathChange.RemoveCreatedFolder(target);
            ShowDataPathNotChanged(linked);
            return;
        }

        if (IsDataPathAvailable && !_reloader.CurrentHoldsData())
        {
            // 3a (D-26): nothing to move, so no confirmation and no copy; the reloader stores the new Data Path, reloads and
            // removes the empty store at the old location. A failed settings.yaml write changes nothing.
            var changed = _reloader.ChangeToEmptyLocation(target);
            if (changed.Outcome == SettingsWriteOutcome.Failed)
            {
                DataPathChange.RemoveCreatedFolder(target);
                ShowDataPathNotChanged(changed.Problem ?? "the settings file could not be saved");
            }

            return;
        }

        if (IsDataPathAvailable)
        {
            var question = new ConfirmationDialogViewModel(
                "Move data?",
                $"Todo2026 will move all its data from {DataPath} to {target.FullPath}.",
                "Move");
            if (!await _dialogs.ShowAsync(question))
            {
                // 4a: nothing moves; the folder this run created goes again (only while empty, Pitfall 20) and the field shows
                // the current Data Path again.
                DataPathChange.RemoveCreatedFolder(target);
                DataPathText = DataPath;
                return;
            }

            // The move reloads the application: from here on this page belongs to a disposed root, so nothing of it is touched
            // after the hand-over (its notices go to the new root).
            await _reloader.MoveDataPathAsync(target);
            return;
        }

        var written = _reloader.SwitchDataPath(target.FullPath);
        if (written.Outcome == SettingsWriteOutcome.Failed)
        {
            DataPathChange.RemoveCreatedFolder(target);
            ShowDataPathNotChanged(written.Problem ?? "the settings file could not be saved");
        }

        // On success the reload has replaced this page: nothing of it is touched any more.
    }

    // The browse control of the Data Path field (D-24): the folder picker opens at the text of the field; the chosen folder
    // fills the field and nothing else happens until Change. A cancel leaves the field as it was.
    [RelayCommand(CanExecute = nameof(CanBrowse))]
    private void Browse()
    {
        if (_fileDialogs?.PickFolder(DataPathText, "Choose the Data Path folder") is { } folder)
        {
            DataPathText = folder;
        }
    }

    private bool CanBrowse() => _fileDialogs is not null && !_dialogs.IsOpen;

    // D-24: Change is offered for an available Data Path (the move) as well as for an unavailable one (the switch).
    private bool CanChangeDataPath() => _reloader is not null && !_dialogs.IsOpen;

    private void ShowDataPathNotChanged(string cause) =>
        _notifications.ShowError("The Data Path was not changed", Capitalized(cause) + ". Your data is unchanged.");

    private static string Capitalized(string text) =>
        text.Length == 0 ? text : char.ToUpperInvariant(text[0]) + text[1..];

    // A long name is cut to 39 characters plus an ellipsis in a sentence, as in the step names of the history (P2-07).
    private static string Shorten(string name) => name.Length > StepNameLimit ? name[..(StepNameLimit - 1)] + "…" : name;

    // The dialogs open only where there is a TAG set to change, and never behind another dialog.
    private bool CanOpenTagDialog() => HasTagList && !_dialogs.IsOpen;

    // The stored name of another TAG that matches the typed name, ignoring case, or null. The dialog calls this on every
    // keystroke for display only; a failed read simply means "no other TAG", and the service checks again before it writes.
    private string? OtherTagName(string name, Guid? exceptId)
    {
        try
        {
            return _tags?.Find(name) is { } found && found.Id != exceptId ? found.Name : null;
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            return null;
        }
    }

    private void OnDialogsChanged(object? sender, PropertyChangedEventArgs args)
    {
        if (args.PropertyName == nameof(DialogHost.IsOpen))
        {
            NewTagCommand.NotifyCanExecuteChanged();
            EditTagCommand.NotifyCanExecuteChanged();
            DeleteTagCommand.NotifyCanExecuteChanged();
            ChangeDataPathCommand.NotifyCanExecuteChanged();
            BrowseCommand.NotifyCanExecuteChanged();
        }
    }

    // Reads the TAG set and rebuilds the list. Reads only; nothing is written.
    public void Refresh()
    {
        if (_tags is null)
        {
            return;
        }

        var target = _tags.GetAllSorted().Select(tag => new SettingsTagItem(tag.Id, tag.Name, tag.Color)).ToList();
        if (target.SequenceEqual(Tags))
        {
            return;
        }

        Tags.Clear();
        foreach (var item in target)
        {
            Tags.Add(item);
        }
    }

    // After every Undo or Redo the list is re-read from the committed data, so the page shows the restored state.
    private void OnHistoryApplied(object? sender, HistoryAppliedEventArgs args) => TryRefresh(dataChanged: true);

    // The refresh that follows a write or a restore. A read failure never leaves the page: it would reach the global handler
    // and show a raw message. The notice is shown only when the data did change; after an unchanged store the list on screen
    // still matches the data, so a second notice would only add noise.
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

    private void OnTagsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        OnPropertyChanged(nameof(IsTagListEmpty));
        OnPropertyChanged(nameof(HasTags));
    }
}
