using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Todo2026.App.ViewModels.Dialogs;
using Todo2026.Core.History;
using Todo2026.Core.Storage;

namespace Todo2026.App.Services;

// An uncommitted edit that belongs at the top of a history, e.g. the typing of the focused ITEM PAGE field (D-04).
public interface IPendingEdit
{
    // The name of the pending edit ("Edit title"), or null when there is none.
    string? PendingDescription { get; }

    // Commits the pending edit as a step of the history, so the next Undo or Redo sees it. False when it could not be committed
    // (its own notice is shown): the Undo or Redo then does not run and the pending edit is kept.
    bool Flush();
}

// The one Undo/Redo command pair of the session history: the circular header buttons and the window shortcuts
// bind these same command objects (D-18, D-20). Both are disabled while a dialog is open, while the history has
// nothing to do, and while the DASHBOARD marks the history unavailable (the ITEM PAGE is the active view).
public sealed partial class SessionHistoryCommands : ObservableObject, IDisposable
{
    private readonly ChangeHistory _history;
    private readonly DialogHost _dialogs;
    private readonly NotificationCenter _notifications;
    private readonly PropertyChangedEventHandler _onDialogsChanged;

    public SessionHistoryCommands(ChangeHistory history, DialogHost dialogs, NotificationCenter notifications)
    {
        _history = history;
        _dialogs = dialogs;
        _notifications = notifications;

        // A pending edit is the newest thing the USER did: it can be undone, and while it exists there is nothing to redo.
        UndoCommand = new AsyncRelayCommand(ExecuteUndoAsync, () => IsAvailable && !_dialogs.IsOpen && (_history.CanUndo || HasPendingEdit));
        RedoCommand = new AsyncRelayCommand(ExecuteRedoAsync, () => IsAvailable && !_dialogs.IsOpen && _history.CanRedo && !HasPendingEdit);

        _history.Changed += (_, _) =>
        {
            RefreshCommands();
            RefreshToolTips();
        };
        _history.Applied += (_, args) => ForwardApplied(args);

        // A view subscriber of Changed or Applied threw after the change committed: the data did change, the view may be
        // stale, so the notice says the list could not be refreshed and never "Your data is unchanged." (D-30, IN-07).
        _history.SubscriberFailed += (_, failure) => _notifications.ShowRefreshFailed(failure);
        _onDialogsChanged = (_, args) =>
        {
            if (args.PropertyName == nameof(DialogHost.IsOpen))
            {
                RefreshCommands();
            }
        };
        _dialogs.PropertyChanged += _onDialogsChanged;
    }

    public IRelayCommand UndoCommand { get; }

    public IRelayCommand RedoCommand { get; }

    // The optional pending edit of the history (the typing of the focused ITEM PAGE field). Null for the session history.
    public IPendingEdit? PendingEdit { get; init; }

    // False while the ITEM PAGE is the active view: the session history is not available there.
    [ObservableProperty]
    public partial bool IsAvailable { get; set; } = true;

    // The page of the active view; none while the ITEM PAGE is active. Flow 1b(a) compares a step's origin with it.
    [ObservableProperty]
    public partial SessionPage? ActivePage { get; set; }

    // Name the next step (D-16): "Undo: Create 'Pay rent'", or "Nothing to undo" when the button is disabled.
    // A pending edit is named first: it is what Undo would undo next, and while it exists there is nothing to redo.
    public string UndoToolTip => PendingEdit?.PendingDescription is { } pending
        ? "Undo: " + pending
        : _history.NextUndo is { } step ? "Undo: " + step.Description : "Nothing to undo";

    public string RedoToolTip => !HasPendingEdit && _history.NextRedo is { } step ? "Redo: " + step.Description : "Nothing to redo";

    private bool HasPendingEdit => PendingEdit?.PendingDescription is not null;

    // The dialog host outlives a page history: a page detaches its own when it is disposed.
    public void Dispose() => _dialogs.PropertyChanged -= _onDialogsChanged;

    // Raised after an Undo or Redo succeeded; pages refresh and reveal the affected card.
    public event EventHandler<HistoryAppliedEventArgs>? Applied;

    partial void OnIsAvailableChanged(bool value) => RefreshCommands();

    // The pending edit started, changed or ended: the commands and the tooltips are re-evaluated.
    public void NotifyPendingChanged()
    {
        RefreshCommands();
        RefreshToolTips();
    }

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
    private async Task ExecuteUndoAsync()
    {
        // The same conditions as CanExecute, re-checked because Execute can be called directly (a shortcut or code): nothing
        // happens on the ITEM PAGE or behind another dialog.
        if (!IsAvailable || _dialogs.IsOpen)
        {
            return;
        }

        // The uncommitted typing becomes the newest step first, so this Undo undoes it (D-04).
        if (PendingEdit is { } pendingUndo && !pendingUndo.Flush())
        {
            return;
        }

        if (_history.NextUndo is not { } step)
        {
            return;
        }

        // The confirmation is awaited before the history runs, so no store transaction ever spans an await.
        if (HistoryConfirmation.IsRequired(step, isUndo: true, ActivePage)
            && !await _dialogs.ShowAsync(new ConfirmationDialogViewModel("Undo?", ConfirmationMessage(step, isUndo: true), "Undo")))
        {
            return;
        }

        // Only the step the USER confirmed may run: if the history changed or was emptied while the dialog was open,
        // confirming changes nothing.
        if (!ReferenceEquals(_history.NextUndo, step))
        {
            return;
        }

        try
        {
            _history.Undo();
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            _notifications.ShowError("Undo failed", StoreFailure.Describe(ex) + " Your data is unchanged.");
        }
    }

    // Example: Undo "Create 'Pay rent'"? [page sentence] The ITEM 'Pay rent' will be removed. Redo can bring it back until
    // your next change. The page sentence appears when the step's origin and the active page are both known and differ
    // (flow 1b(a)); the removal sentence appears when the step removes an entity (flow 1b(b)), naming every one when the step
    // removes several TAGs ("The TAG(s) 'a', 'b' will be removed.").
    private string ConfirmationMessage(HistoryStep step, bool isUndo)
    {
        var verb = isUndo ? "Undo" : "Redo";
        var otherVerb = isUndo ? "Redo" : "Undo";
        var message = $"{verb} \"{step.Description}\"?";

        if (step.OriginPage is { } origin && ActivePage is { } active && origin != active)
        {
            message += $" This change was made on the {PageName(origin)} page.";
        }

        if ((isUndo ? step.UndoRemoves : step.RedoRemoves) is { } removed)
        {
            var kind = removed.Kind == RemovedEntityKind.Tag ? "TAG" : "ITEM";
            if (removed.Names is { Count: > 0 } names)
            {
                // Several entities of one kind (the TAGs a Reopen re-created, D-15): "The TAG(s) 'a', 'b' will be removed."
                var pronoun = names.Count > 1 ? "them" : "it";
                message += $" The {kind}(s) {string.Join(", ", names.Select(name => $"'{name}'"))} will be removed. "
                    + $"{otherVerb} can bring {pronoun} back until your next change.";
            }
            else
            {
                message += $" The {kind} '{removed.Name}' will be removed. {otherVerb} can bring it back until your next change.";
            }
        }

        return message;
    }

    private static string PageName(SessionPage page) => page switch
    {
        SessionPage.Backlog => "BACKLOG",
        SessionPage.Archive => "ARCHIVE",
        SessionPage.Settings => "SETTINGS",
        _ => throw new ArgumentOutOfRangeException(nameof(page), page, "Unknown session page."),
    };

    private async Task ExecuteRedoAsync()
    {
        // The same conditions as CanExecute, re-checked because Execute can be called directly.
        if (!IsAvailable || _dialogs.IsOpen)
        {
            return;
        }

        // A pending edit is a new edit: committing it discards the redo steps, so there is then nothing to redo.
        if (PendingEdit is { } pendingRedo && !pendingRedo.Flush())
        {
            return;
        }

        if (_history.NextRedo is not { } step)
        {
            return;
        }

        if (HistoryConfirmation.IsRequired(step, isUndo: false, ActivePage)
            && !await _dialogs.ShowAsync(new ConfirmationDialogViewModel("Redo?", ConfirmationMessage(step, isUndo: false), "Redo")))
        {
            return;
        }

        // Only the step the USER confirmed may run.
        if (!ReferenceEquals(_history.NextRedo, step))
        {
            return;
        }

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
