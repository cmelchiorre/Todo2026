using System.Collections.ObjectModel;
using System.Collections.Specialized;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Todo2026.App.Services;
using Todo2026.Core.History;
using Todo2026.Core.Startup;
using Todo2026.Core.Tags;

namespace Todo2026.App.ViewModels;

// Shows the Data Path read-only (and why it cannot be used when it is unavailable) and the global TAG set below it.
// Change Data Path itself arrives in a later version.
//
// Disposable because it subscribes to the singleton session history: the DASHBOARD disposes a replaced page, which
// unsubscribes it so a page nobody sees no longer reacts to Undo or Redo.
public sealed partial class SettingsPageViewModel : ObservableObject, IDisposable
{
    private readonly StartupResult _startup;
    private readonly DialogHost _dialogs;
    private readonly NotificationCenter _notifications;
    private readonly TagService? _tags;

    // The TagService is null when the store is unavailable (it is registered only when the store is ready); the TAG
    // section is then not shown.
    public SettingsPageViewModel(
        StartupResult startup,
        SessionHistoryCommands history,
        DialogHost dialogs,
        NotificationCenter notifications,
        TagService? tags = null)
    {
        _startup = startup;
        _dialogs = dialogs;
        _notifications = notifications;
        _tags = tags;
        History = history;

        Tags.CollectionChanged += OnTagsChanged;
        TryRefresh(dataChanged: true);

        // Subscribe after the first read, so a page that never came to be leaves no handler on the singleton history.
        History.Applied += OnHistoryApplied;
    }

    // The shared Undo/Redo pair of the page header.
    public SessionHistoryCommands History { get; }

    public string DataPath => _startup.DataPath;

    public bool IsDataPathAvailable => _startup.Status == StoreStatus.Ready;

    public bool IsDataPathUnavailable => !IsDataPathAvailable;

    public string? UnavailableCause => _startup.UnavailableCause;

    public string SettingsFilePath => _startup.SettingsFilePath;

    public string RecoveryHint =>
        $"Reconnect the drive or restore the folder, or set dataPath in {SettingsFilePath} to another folder, then restart Todo2026.";

    // False while the store is unavailable: the TAG section is not shown (Show SETTINGS PAGE 4).
    public bool HasTagList => _tags is not null;

    // The TAGs of the global set, alphabetical ignoring case (Show SETTINGS PAGE 4).
    public ObservableCollection<SettingsTagItem> Tags { get; } = [];

    // True with no TAG: the section shows the empty-state message (Show SETTINGS PAGE 4a).
    public bool IsTagListEmpty => Tags.Count == 0;

    public bool HasTags => Tags.Count > 0;

    public void Dispose() => History.Applied -= OnHistoryApplied;

    // Compile-only stubs of the RED step: the behavior arrives with the GREEN step.
    [RelayCommand]
    private Task NewTagAsync() => _dialogs.IsOpen ? Task.CompletedTask : Task.CompletedTask;

    [RelayCommand]
    private Task EditTagAsync(SettingsTagItem tag) => _dialogs.IsOpen ? Task.CompletedTask : Task.CompletedTask;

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
