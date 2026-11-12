using CommunityToolkit.Mvvm.ComponentModel;
using Todo2026.App.Services;
using Todo2026.Core.Startup;

namespace Todo2026.App.ViewModels;

// Shows the Data Path read-only, and why it cannot be used when it is unavailable.
// Change Data Path itself arrives in a later version.
public sealed class SettingsPageViewModel(StartupResult startup, SessionHistoryCommands history) : ObservableObject
{
    // The shared Undo/Redo pair of the page header.
    public SessionHistoryCommands History { get; } = history;

    public string DataPath => startup.DataPath;

    public bool IsDataPathAvailable => startup.Status == StoreStatus.Ready;

    public bool IsDataPathUnavailable => !IsDataPathAvailable;

    public string? UnavailableCause => startup.UnavailableCause;

    public string SettingsFilePath => startup.SettingsFilePath;

    public string RecoveryHint =>
        $"Reconnect the drive or restore the folder, or set dataPath in {SettingsFilePath} to another folder, then restart Todo2026.";
}
