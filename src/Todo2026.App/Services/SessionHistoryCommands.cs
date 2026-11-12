using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Todo2026.Core.History;

namespace Todo2026.App.Services;

// The one Undo/Redo command pair of the session history: the circular header buttons and the window shortcuts
// bind these same command objects (D-18, D-20). Both are disabled while a dialog is open, while the history has
// nothing to do, and while the DASHBOARD marks the history unavailable (the ITEM PAGE is the active view).
public sealed partial class SessionHistoryCommands : ObservableObject
{
    private readonly ChangeHistory _history;
    private readonly DialogHost _dialogs;

    public SessionHistoryCommands(ChangeHistory history, DialogHost dialogs, NotificationCenter notifications)
    {
        _history = history;
        _dialogs = dialogs;

        UndoCommand = new RelayCommand(ExecuteUndo, () => IsAvailable && !_dialogs.IsOpen && _history.CanUndo);
        RedoCommand = new RelayCommand(ExecuteRedo, () => IsAvailable && !_dialogs.IsOpen && _history.CanRedo);

        _history.Changed += (_, _) =>
        {
            RefreshCommands();
            RefreshToolTips();
        };
        _history.Applied += (_, args) => Applied?.Invoke(this, args);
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

    private void ExecuteUndo() => _history.Undo();

    private void ExecuteRedo() => _history.Redo();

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
