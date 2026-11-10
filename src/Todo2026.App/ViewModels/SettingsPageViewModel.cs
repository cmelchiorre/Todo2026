using CommunityToolkit.Mvvm.ComponentModel;
using Todo2026.Core.Startup;

namespace Todo2026.App.ViewModels;

// Shows the Data Path read-only. Change Data Path arrives in Phase 6.
public sealed class SettingsPageViewModel(StartupResult startup) : ObservableObject
{
    public string DataPath => startup.DataPath;
}
