using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Todo2026.App.Services;
using Todo2026.Core.Actions;
using Todo2026.Core.History;
using Todo2026.Core.Storage;

namespace Todo2026.App.ViewModels;

// Navigation state machine of the DASHBOARD: exactly one entry is active at any time.
// While the ITEM PAGE is open the menu is hidden and its commands cannot execute (DASH-03).
public sealed partial class DashboardViewModel : ObservableObject
{
    private readonly NotificationCenter _notifications;
    private readonly Func<Guid, ObservableObject>? _itemPageFactory;

    // The ITEM PAGE in Viewing mode (Open ITEM for Viewing, D-09): the same page type, built by its own factory that sets the
    // mode, so the BACKLOG path can never open a page for viewing nor the ARCHIVE one for editing (Pitfall 8).
    private readonly Func<Guid, ObservableObject>? _viewPageFactory;
    private readonly Func<ObservableObject>? _newItemPageFactory;
    private readonly List<RelayCommand> _windowCommands = [];
    private readonly bool _initialized;
    private bool _synchronizing;
    private NavigationEntry? _returnEntry;

    // The entry whose page is ActivePage (or, while the ITEM PAGE is open, the entry under it). A failed menu selection puts the
    // highlight back on it.
    private NavigationEntry? _activeEntry;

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
        : this(entries, initialActionId, notifications, dialogs, navigator, itemPageFactory,
            new SessionHistoryCommands(new ChangeHistory(), dialogs, notifications))
    {
    }

    public DashboardViewModel(
        IReadOnlyList<NavigationEntry> entries,
        string initialActionId,
        NotificationCenter notifications,
        DialogHost dialogs,
        PageNavigator navigator,
        Func<Guid, ObservableObject>? itemPageFactory,
        SessionHistoryCommands sessionHistory,
        Func<Guid, ObservableObject>? viewPageFactory = null,
        Func<ObservableObject>? newItemPageFactory = null)
    {
        _newItemPageFactory = newItemPageFactory;
        SessionHistory = sessionHistory;
        Entries = entries;
        _notifications = notifications;
        _itemPageFactory = itemPageFactory;
        _viewPageFactory = viewPageFactory;
        Dialogs = dialogs;

        var commands = new Dictionary<string, ICommand>(StringComparer.Ordinal);
        foreach (var entry in entries)
        {
            var current = entry;
            var command = new RelayCommand(() => SelectFromMenu(current), () => current.IsEnabled && IsMenuVisible && !Dialogs.IsOpen);
            _windowCommands.Add(command);
            commands[current.ActionId] = command;
            current.PropertyChanged += (_, args) => OnEntryPropertyChanged(current, args);
        }

        // Window-level proxies: the keyboard binds one command per registry action, whichever page is active.
        // Each can execute only where its action applies and never behind an open dialog (D-08).
        // Ctrl+N is a router: Settings.CreateNewTag and Backlog.CreateItem share it on different pages, and one window
        // gesture can only reach one binding. On the BACKLOG it creates an ITEM, on the SETTINGS PAGE a TAG; elsewhere nothing.
        AddProxy(
            commands,
            ActionRegistry.BacklogCreateItem,
            () =>
            {
                switch (ActivePage)
                {
                    case BacklogPageViewModel backlog:
                        backlog.NewItemCommand.Execute(null);
                        break;
                    case SettingsPageViewModel settings:
                        settings.NewTagCommand.Execute(null);
                        break;
                }
            },
            () => !Dialogs.IsOpen && ActivePage switch
            {
                BacklogPageViewModel backlog => backlog.NewItemCommand.CanExecute(null),
                SettingsPageViewModel settings => settings.NewTagCommand.CanExecute(null),
                _ => false,
            });
        // Default order runs the BACKLOG page's own command, so it does nothing where the button is disabled.
        AddProxy(
            commands,
            ActionRegistry.BacklogApplyDefaultOrder,
            () => (ActivePage as BacklogPageViewModel)?.ApplyDefaultOrderCommand.Execute(null),
            () => ActivePage is BacklogPageViewModel page && !Dialogs.IsOpen && page.ApplyDefaultOrderCommand.CanExecute(null));
        AddProxy(
            commands,
            ActionRegistry.BacklogUnscheduleAll,
            () => (ActivePage as BacklogPageViewModel)?.UnscheduleAllCommand.Execute(null),
            () => ActivePage is BacklogPageViewModel && !Dialogs.IsOpen);
        // Ctrl+F is a router like Ctrl+N: Backlog.Filter:Focus and Archive.Filter:Focus share it on different pages.
        AddProxy(
            commands,
            ActionRegistry.BacklogFilterFocus,
            () =>
            {
                switch (ActivePage)
                {
                    case BacklogPageViewModel backlog:
                        backlog.FocusFilter();
                        break;
                    case ArchivePageViewModel archive:
                        archive.FocusFilter();
                        break;
                }
            },
            () => !Dialogs.IsOpen && ActivePage is BacklogPageViewModel or ArchivePageViewModel);
        // Close runs the page's own command: the page decides whether and how to close (plan 03-05 adds the
        // unsaved-changes flow there). CloseItemPage stays the unconditional close the navigator triggers.
        AddProxy(
            commands,
            ActionRegistry.EditItemClose,
            () => (ActivePage as ItemPageViewModel)?.CloseCommand.Execute(null),
            () => IsItemPageOpen && !Dialogs.IsOpen);
        AddProxy(
            commands,
            ActionRegistry.EditItemSave,
            () => (ActivePage as ItemPageViewModel)?.SaveCommand.Execute(null),
            () => ActivePage is ItemPageViewModel page && !Dialogs.IsOpen && page.SaveCommand.CanExecute(null));
        AddProxy(
            commands,
            ActionRegistry.EditItemSaveAndClose,
            () => (ActivePage as ItemPageViewModel)?.SaveAndCloseCommand.Execute(null),
            () => ActivePage is ItemPageViewModel page && !Dialogs.IsOpen && page.SaveAndCloseCommand.CanExecute(null));
        // Toggle Scheduled changes the draft, so it is enabled on an editable page only.
        AddProxy(
            commands,
            ActionRegistry.EditItemToggleStatus,
            () => (ActivePage as ItemPageViewModel)?.ToggleStatus(),
            () => ActivePage is ItemPageViewModel { IsReadOnly: false } && !Dialogs.IsOpen);
        // Priority up / down change the draft: editable page only, and not while a popup (calendar, Priority) or a dialog is open.
        AddProxy(
            commands,
            ActionRegistry.EditItemPriorityUp,
            () => (ActivePage as ItemPageViewModel)?.StepPriority(1),
            () => ActivePage is ItemPageViewModel { IsReadOnly: false, IsPopupOpen: false } && !Dialogs.IsOpen);
        AddProxy(
            commands,
            ActionRegistry.EditItemPriorityDown,
            () => (ActivePage as ItemPageViewModel)?.StepPriority(-1),
            () => ActivePage is ItemPageViewModel { IsReadOnly: false, IsPopupOpen: false } && !Dialogs.IsOpen);
        // Copy item works on a viewed (read-only) page too: it changes nothing.
        AddProxy(
            commands,
            ActionRegistry.EditItemCopyItem,
            () => (ActivePage as ItemPageViewModel)?.CopyItem(),
            () => IsItemPageOpen && !Dialogs.IsOpen);
        AddProxy(
            commands,
            ActionRegistry.EditItemEditTitle,
            () => (ActivePage as ItemPageViewModel)?.FocusTitle(),
            () => IsItemPageOpen && !Dialogs.IsOpen);

        // Help: the BACKLOG, ARCHIVE and ITEM PAGE have one; the SETTINGS PAGE does not. Informational, so it is open to a viewed ITEM.
        AddProxy(
            commands,
            ActionRegistry.ShowHelp,
            () =>
            {
                if (HelpContent.For(ActivePage) is { } help)
                {
                    _ = Dialogs.ShowAsync(help);
                }
            },
            () => ActivePage is BacklogPageViewModel or ArchivePageViewModel or ItemPageViewModel && !Dialogs.IsOpen);

        // Undo and Redo are routers (D-04): on the ITEM PAGE the shortcut reaches the focused field's native undo or the page
        // history; on every other page it runs the very command objects of the header buttons, so button and shortcut can
        // never disagree there (D-20 of Phase 2, confirmations included). On the ITEM PAGE they are enabled whenever no
        // dialog is open, so Ctrl+Shift+Z (which a TextBox does not handle itself) still reaches the native redo.
        var undoRouter = AddProxy(
            commands,
            ActionRegistry.Undo,
            () =>
            {
                if (ActivePage is ItemPageViewModel page)
                {
                    page.UndoFromShortcut();
                }
                else
                {
                    SessionHistory.UndoCommand.Execute(null);
                }
            },
            () => ActivePage is ItemPageViewModel ? !Dialogs.IsOpen : SessionHistory.UndoCommand.CanExecute(null));
        var redoRouter = AddProxy(
            commands,
            ActionRegistry.Redo,
            () =>
            {
                if (ActivePage is ItemPageViewModel page)
                {
                    page.RedoFromShortcut();
                }
                else
                {
                    SessionHistory.RedoCommand.Execute(null);
                }
            },
            () => ActivePage is ItemPageViewModel ? !Dialogs.IsOpen : SessionHistory.RedoCommand.CanExecute(null));
        sessionHistory.UndoCommand.CanExecuteChanged += (_, _) => undoRouter.NotifyCanExecuteChanged();
        sessionHistory.RedoCommand.CanExecuteChanged += (_, _) => redoRouter.NotifyCanExecuteChanged();

        CommandsByActionId = commands;

        Dialogs.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(DialogHost.IsOpen))
            {
                RefreshCommands();
            }
        };

        navigator.ItemOpenRequested += (_, itemId) => ShowItemPage(itemId);
        navigator.ItemViewRequested += (_, itemId) => ShowItemPage(itemId, ItemPageMode.Viewing);
        navigator.ItemCloseRequested += (_, _) => CloseItemPage();
        navigator.NewItemRequested += (_, _) => ShowNewItemPage();

        var initial = entries.Single(entry => entry.ActionId == initialActionId);
        ActivateCore(initial);
        _initialized = true;
    }

    public IReadOnlyList<NavigationEntry> Entries { get; }

    // The singleton session history shared with the page header buttons and the window shortcuts.
    public SessionHistoryCommands SessionHistory { get; }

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

    // Programmatic navigation. Disabled entries and the entry already active are ignored. A page factory that throws reaches the
    // caller, with the menu and the page as they were; the USER's selections (menu command, Ctrl+1..3, the menu RadioButtons, UI
    // Automation) go through SelectFromMenu, which turns that failure into a notice.
    public void Activate(NavigationEntry entry)
    {
        if (!entry.IsEnabled || entry.IsActive)
        {
            return;
        }

        ActivateCore(entry);
    }

    // Opens the ITEM PAGE for an ITEM, editable (Create New ITEM step 7, Open ITEM for Editing) or for viewing (Open ITEM for
    // Viewing). The page is created first: if the factory throws, the menu and the page stay as they were. Close returns to the
    // entry the USER came from, so a viewed ITEM returns to a fresh ARCHIVE PAGE (filter and sort reset, D-12).
    public void ShowItemPage(Guid itemId, ItemPageMode mode = ItemPageMode.Editable)
    {
        var factory = mode == ItemPageMode.Viewing ? _viewPageFactory : _itemPageFactory;
        if (factory is null)
        {
            throw new InvalidOperationException("No ITEM PAGE factory is available.");
        }

        Show(factory(itemId));
    }

    // Create New ITEM step 2: the editable ITEM PAGE on a new draft; nothing is stored until the first Save.
    public void ShowNewItemPage() =>
        Show((_newItemPageFactory ?? throw new InvalidOperationException("No ITEM PAGE factory is available."))());

    private void Show(ObservableObject page)
    {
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
    // new ITEM is first; the card of the ITEM that was shown is selected. Does nothing when no ITEM PAGE is open.
    public void CloseItemPage()
    {
        if (!IsItemPageOpen)
        {
            return;
        }

        var target = _returnEntry ?? Entries.First(entry => entry.IsActive);
        ObservableObject? page;
        try
        {
            page = target.CreatePage?.Invoke();
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            // D-30, Phase 2 review IN-06: the return page reads the store. When it cannot be built, the ITEM PAGE, the hidden menu
            // and the return entry stay as they are and nothing is disposed. The Close may follow a committed Save, so the notice
            // does not claim "Your data is unchanged."
            _notifications.ShowError(
                "The page could not be opened",
                StoreFailure.Describe(ex) + " The ITEM PAGE stays open; close it again to try once more.");
            return;
        }

        var closed = ActivePage;
        if (closed is ItemPageViewModel shown && page is ICardPage cards)
        {
            cards.PendingSelection = shown.Id;
        }

        IsMenuVisible = true;
        ActivePage = page;
        _returnEntry = null;
        DisposeIfDisposable(closed);
    }

    [RelayCommand]
    private void DismissNotification(Notification notification) => _notifications.Dismiss(notification);

    partial void OnIsMenuVisibleChanged(bool value) => RefreshCommands();

    partial void OnActivePageChanged(ObservableObject? value)
    {
        // The session history is not available while the ITEM PAGE is the active view (Undo Last Change, scope).
        SessionHistory.IsAvailable = value is not ItemPageViewModel;

        // Flow 1b(a) compares a step's origin with the page of the active view; the ITEM PAGE has none. The history
        // itself is shared and never cleared or replaced on navigation.
        SessionHistory.ActivePage = value switch
        {
            BacklogPageViewModel => SessionPage.Backlog,
            ArchivePageViewModel => SessionPage.Archive,
            SettingsPageViewModel => SessionPage.Settings,
            _ => null,
        };
        OnPropertyChanged(nameof(IsItemPageOpen));
        RefreshCommands();
    }

    // Execute re-checks canExecute, so a proxy run directly (not through a key binding, which checks it first) still
    // does nothing where its action does not apply, for example behind an open dialog.
    private RelayCommand AddProxy(Dictionary<string, ICommand> commands, ActionDefinition action, Action execute, Func<bool> canExecute)
    {
        var command = new RelayCommand(
            () =>
            {
                if (canExecute())
                {
                    execute();
                }
            },
            canExecute);
        _windowCommands.Add(command);
        commands[action.Id] = command;
        return command;
    }

    // Every window-level command re-evaluates when the page, the menu or the dialog state changes.
    private void RefreshCommands()
    {
        foreach (var command in _windowCommands)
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

        SelectFromMenu(entry);
    }

    // A USER's menu selection: the menu command (Ctrl+1..3) or the view-driven selection (the RadioButton's TwoWay IsChecked
    // binding, UI Automation), which has already set the entry's IsActive. A page whose factory throws (it reads the store) gives
    // one calm notice, the highlight goes back to the entry of the page still shown and the page stays; a second selection of the
    // same entry tries again (D-30, Phase 2 review WR-06). Without this guard the binding engine swallowed the exception and the
    // highlight stayed on an entry whose page was never shown.
    private void SelectFromMenu(NavigationEntry entry)
    {
        if (!entry.IsEnabled || ReferenceEquals(entry, _activeEntry))
        {
            return;
        }

        try
        {
            ActivateCore(entry);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            SynchronizeActiveFlags(_activeEntry);
            _notifications.ShowError("The page could not be opened", StoreFailure.Describe(ex) + " Your data is unchanged.");
        }
    }

    private void ActivateCore(NavigationEntry entry)
    {
        // The page is created first: if its factory throws, the menu and the page stay as they were.
        var page = entry.CreatePage?.Invoke();
        var replaced = ActivePage;

        SynchronizeActiveFlags(entry);
        _activeEntry = entry;
        ActivePage = page;
        DisposeIfDisposable(replaced);
    }

    // Exactly the given entry is active. Runs under _synchronizing, so these writes are not taken for a USER's selection.
    private void SynchronizeActiveFlags(NavigationEntry? active)
    {
        _synchronizing = true;
        try
        {
            foreach (var other in Entries)
            {
                other.IsActive = ReferenceEquals(other, active);
            }
        }
        finally
        {
            _synchronizing = false;
        }
    }

    private static void DisposeIfDisposable(ObservableObject? page)
    {
        if (page is IDisposable disposable)
        {
            disposable.Dispose();
        }
    }
}
