using System.ComponentModel;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Todo2026.App.ViewModels;

// Navigation state machine of the DASHBOARD: exactly one entry is active at any time.
public sealed partial class DashboardViewModel : ObservableObject
{
    private readonly bool _initialized;
    private bool _synchronizing;

    public DashboardViewModel(IReadOnlyList<NavigationEntry> entries, string initialActionId)
    {
        Entries = entries;

        var commands = new Dictionary<string, ICommand>(StringComparer.Ordinal);
        foreach (var entry in entries)
        {
            var current = entry;
            commands[current.ActionId] = new RelayCommand(() => Activate(current), () => current.IsEnabled);
            current.PropertyChanged += (_, args) => OnEntryPropertyChanged(current, args);
        }

        CommandsByActionId = commands;

        var initial = entries.Single(entry => entry.ActionId == initialActionId);
        ActivateCore(initial);
        _initialized = true;
    }

    public IReadOnlyList<NavigationEntry> Entries { get; }

    public IReadOnlyDictionary<string, ICommand> CommandsByActionId { get; }

    [ObservableProperty]
    public partial ObservableObject? ActivePage { get; private set; }

    // Commands and keyboard shortcuts call this. Disabled entries and the entry already active are ignored.
    public void Activate(NavigationEntry entry)
    {
        if (!entry.IsEnabled || entry.IsActive)
        {
            return;
        }

        ActivateCore(entry);
    }

    private void OnEntryPropertyChanged(NavigationEntry entry, PropertyChangedEventArgs args)
    {
        // A view-driven selection (RadioButton checked, keyboard, UI Automation) navigates like a click.
        if (!_initialized || _synchronizing || args.PropertyName != nameof(NavigationEntry.IsActive) || !entry.IsActive)
        {
            return;
        }

        if (entry.IsEnabled)
        {
            ActivateCore(entry);
        }
    }

    private void ActivateCore(NavigationEntry entry)
    {
        _synchronizing = true;
        try
        {
            foreach (var other in Entries)
            {
                other.IsActive = ReferenceEquals(other, entry);
            }
        }
        finally
        {
            _synchronizing = false;
        }

        ActivePage = entry.CreatePage?.Invoke();
    }
}
