using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Todo2026.Core.History;
using Todo2026.Core.Storage;

namespace Todo2026.App.Services;

// The one Undo/Redo command pair of the session history: the circular header buttons and the window shortcuts
// bind these same command objects (D-18, D-20). Both are disabled while a dialog is open, while the history has
// nothing to do, and while the DASHBOARD marks the history unavailable (the ITEM PAGE is the active view).
public sealed partial class SessionHistoryCommands : ObservableObject
{
    private readonly ChangeHistory _history;
    private readonly DialogHost _dialogs;
    private readonly NotificationCenter _notifications;

    public SessionHistoryCommands(ChangeHistory history, DialogHost dialogs, NotificationCenter notifications)
    {
        _history = history;
        _dialogs = dialogs;
        _notifications = notifications;

        UndoCommand = new RelayCommand(ExecuteUndo, () => IsAvailable && !_dialogs.IsOpen && _history.CanUndo);
        RedoCommand = new RelayCommand(ExecuteRedo, () => IsAvailable && !_dialogs.IsOpen && _history.CanRedo);

        _history.Changed += (_, _) =>
        {
            RefreshCommands();
            RefreshToolTips();
        };
        _history.Applied += (_, args) => ForwardApplied(args);
        _dialogs.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(DialogHost.IsOpen))
            {
                RefreshCommands();
            }
        };
    }

    public IRelayCommand UndoCommand { get; }

    public IRelayCommand RedoCommand { get; }

    // False while the ITEM PAGE is the active view: the session history is not available there.
    [ObservableProperty]
    public partial bool IsAvailable { get; set; } = true;

    // Name the next step (D-16): "Undo: Create 'Pay rent'", or "Nothing to undo" when the button is disabled.
    public string UndoToolTip => _history.NextUndo is { } step ? "Undo: " + step.Description : "Nothing to undo";

    public string RedoToolTip => _history.NextRedo is { } step ? "Redo: " + step.Description : "Nothing to redo";

    // Raised after an Undo or Redo succeeded; pages refresh and reveal the affected card.
    public event EventHandler<HistoryAppliedEventArgs>? Applied;

    partial void OnIsAvailableChanged(bool value) => RefreshCommands();

    // The restore has committed and both stacks have moved, so a failing view must never reach the "Undo failed / Redo
    // failed ... Your data is unchanged." catch in ExecuteUndo and ExecuteRedo (review WR-02). Each subscriber runs in
    // its own try: a failure is reported as a refresh failure and the next subscriber still runs.
    private void ForwardApplied(HistoryAppliedEventArgs args)
    {
        if (Applied is null)
        {
            return;
        }

        foreach (var handler in Applied.GetInvocationList())
        {
            try
            {
                ((EventHandler<HistoryAppliedEventArgs>)handler)(this, args);
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                _notifications.ShowRefreshFailed(ex);
            }
        }
    }

    // A failed restore rolled back in one transaction and ChangeHistory has not moved the step, so data and history are
    // as before: one calm notice says so, and the USER can retry the same step. Success shows nothing (D-17, APP-08).
    private void ExecuteUndo()
    {
        try
        {
            _history.Undo();
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            _notifications.ShowError("Undo failed", StoreFailure.Describe(ex) + " Your data is unchanged.");
        }
    }

    private void ExecuteRedo()
    {
        try
        {
            _history.Redo();
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            _notifications.ShowError("Redo failed", StoreFailure.Describe(ex) + " Your data is unchanged.");
        }
    }

    private void RefreshCommands()
    {
        UndoCommand.NotifyCanExecuteChanged();
        RedoCommand.NotifyCanExecuteChanged();
    }

    private void RefreshToolTips()
    {
        OnPropertyChanged(nameof(UndoToolTip));
        OnPropertyChanged(nameof(RedoToolTip));
    }
}
