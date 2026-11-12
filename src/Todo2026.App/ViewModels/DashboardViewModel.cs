using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Todo2026.App.Services;

namespace Todo2026.App.ViewModels;

// Navigation state machine of the DASHBOARD: exactly one entry is active at any time.
public sealed partial class DashboardViewModel : ObservableObject
{
    private readonly NotificationCenter _notifications;
    private readonly bool _initialized;
    private bool _synchronizing;

    public DashboardViewModel(IReadOnlyList<NavigationEntry> entries, string initialActionId)
        : this(entries, initialActionId, new NotificationCenter())
    {
    }

    public DashboardViewModel(IReadOnlyList<NavigationEntry> entries, string initialActionId, NotificationCenter notifications)
        : this(entries, initialActionId, notifications, new DialogHost())
    {
    }

    public DashboardViewModel(IReadOnlyList<NavigationEntry> entries, string initialActionId, NotificationCenter notifications, DialogHost dialogs)
    {
        Entries = entries;
        _notifications = notifications;
        Dialogs = dialogs;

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

    public ObservableCollection<Notification> Notifications => _notifications.Items;

    // The in-window modal host; DialogOverlay at the end of the DASHBOARD view renders its Current dialog.
    public DialogHost Dialogs { get; }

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

    [RelayCommand]
    private void DismissNotification(Notification notification) => _notifications.Dismiss(notification);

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
        // The page is created first: if its factory throws, the menu and the page stay as they were.
        var page = entry.CreatePage?.Invoke();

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

        ActivePage = page;
    }
}
