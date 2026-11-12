using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Todo2026.App.Services;

namespace Todo2026.App.ViewModels;

// Navigation state machine of the DASHBOARD: exactly one entry is active at any time.
// While the ITEM PAGE is open the menu is hidden and its commands cannot execute (DASH-03).
public sealed partial class DashboardViewModel : ObservableObject
{
    private readonly NotificationCenter _notifications;
    private readonly Func<Guid, ObservableObject>? _itemPageFactory;
    private readonly List<RelayCommand> _navigationCommands = [];
    private readonly bool _initialized;
    private bool _synchronizing;
    private NavigationEntry? _returnEntry;

    public DashboardViewModel(IReadOnlyList<NavigationEntry> entries, string initialActionId)
        : this(entries, initialActionId, new NotificationCenter())
    {
    }

    public DashboardViewModel(IReadOnlyList<NavigationEntry> entries, string initialActionId, NotificationCenter notifications)
        : this(entries, initialActionId, notifications, new DialogHost())
    {
    }

    public DashboardViewModel(IReadOnlyList<NavigationEntry> entries, string initialActionId, NotificationCenter notifications, DialogHost dialogs)
        : this(entries, initialActionId, notifications, dialogs, new PageNavigator(), null)
    {
    }

    public DashboardViewModel(
        IReadOnlyList<NavigationEntry> entries,
        string initialActionId,
        NotificationCenter notifications,
        DialogHost dialogs,
        PageNavigator navigator,
        Func<Guid, ObservableObject>? itemPageFactory)
    {
        Entries = entries;
        _notifications = notifications;
        _itemPageFactory = itemPageFactory;
        Dialogs = dialogs;

        var commands = new Dictionary<string, ICommand>(StringComparer.Ordinal);
        foreach (var entry in entries)
        {
            var current = entry;
            var command = new RelayCommand(() => Activate(current), () => current.IsEnabled && IsMenuVisible);
            _navigationCommands.Add(command);
            commands[current.ActionId] = command;
            current.PropertyChanged += (_, args) => OnEntryPropertyChanged(current, args);
        }

        CommandsByActionId = commands;

        navigator.ItemOpenRequested += (_, itemId) => ShowItemPage(itemId);
        navigator.ItemCloseRequested += (_, _) => CloseItemPage();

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

    // False while the ITEM PAGE is open: the menu is collapsed and its commands cannot execute.
    [ObservableProperty]
    public partial bool IsMenuVisible { get; private set; } = true;

    public bool IsItemPageOpen => ActivePage is ItemPageViewModel;

    // Commands and keyboard shortcuts call this. Disabled entries and the entry already active are ignored.
    public void Activate(NavigationEntry entry)
    {
        if (!entry.IsEnabled || entry.IsActive)
        {
            return;
        }

        ActivateCore(entry);
    }

    // Opens the ITEM PAGE for an ITEM (Create New ITEM step 7). The page is created first: if the factory throws,
    // the menu and the page stay as they were.
    public void ShowItemPage(Guid itemId)
    {
        if (_itemPageFactory is null)
        {
            throw new InvalidOperationException("No ITEM PAGE factory is available.");
        }

        var page = _itemPageFactory(itemId);
        var replaced = ActivePage;
        if (!IsItemPageOpen)
        {
            _returnEntry = Entries.FirstOrDefault(entry => entry.IsActive);
        }

        IsMenuVisible = false;
        ActivePage = page;
        DisposeIfDisposable(replaced);
    }

    // Closes the ITEM PAGE and shows a FRESH page of the entry the USER came from (D-25): it re-reads the store, so a
    // new ITEM is first and the list starts at the top. Does nothing when no ITEM PAGE is open.
    public void CloseItemPage()
    {
        if (!IsItemPageOpen)
        {
            return;
        }

        var target = _returnEntry ?? Entries.First(entry => entry.IsActive);
        var page = target.CreatePage?.Invoke();
        var closed = ActivePage;

        IsMenuVisible = true;
        ActivePage = page;
        _returnEntry = null;
        DisposeIfDisposable(closed);
    }

    [RelayCommand]
    private void DismissNotification(Notification notification) => _notifications.Dismiss(notification);

    partial void OnIsMenuVisibleChanged(bool value) => RefreshNavigationCommands();

    partial void OnActivePageChanged(ObservableObject? value)
    {
        OnPropertyChanged(nameof(IsItemPageOpen));
        RefreshNavigationCommands();
    }

    private void RefreshNavigationCommands()
    {
        foreach (var command in _navigationCommands)
        {
            command.NotifyCanExecuteChanged();
        }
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
        // The page is created first: if its factory throws, the menu and the page stay as they were.
        var page = entry.CreatePage?.Invoke();
        var replaced = ActivePage;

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
        DisposeIfDisposable(replaced);
    }

    private static void DisposeIfDisposable(ObservableObject? page)
    {
        if (page is IDisposable disposable)
        {
            disposable.Dispose();
        }
    }
}
