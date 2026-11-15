namespace Todo2026.Core.History;

// Bounded undo/redo stacks (Undo Last Change: at least 20 steps, oldest dropped). Core has no WPF or MVVM dependency.
public sealed class ChangeHistory
{
    public const int DefaultCapacity = 50;
    public const int MinimumCapacity = 20;

    private readonly LinkedList<HistoryStep> _undo = new();
    private readonly LinkedList<HistoryStep> _redo = new();

    public ChangeHistory(int capacity = DefaultCapacity)
    {
        if (capacity < MinimumCapacity)
        {
            throw new ArgumentOutOfRangeException(nameof(capacity), capacity, "The history keeps at least 20 steps.");
        }

        Capacity = capacity;
    }

    public int Capacity { get; }

    public int UndoCount => _undo.Count;

    public int RedoCount => _redo.Count;

    public bool CanUndo => _undo.Count > 0;

    public bool CanRedo => _redo.Count > 0;

    // The step Undo or Redo would run next, or null when there is none (tooltips name it).
    public HistoryStep? NextUndo => _undo.Last?.Value;

    public HistoryStep? NextRedo => _redo.Last?.Value;

    public event EventHandler? Changed;

    // Raised after Changed, only when an Undo or Redo delegate returned: views refresh and reveal the affected ITEM.
    public event EventHandler<HistoryAppliedEventArgs>? Applied;

    public void Push(HistoryStep step)
    {
        _undo.AddLast(step);
        while (_undo.Count > Capacity)
        {
            _undo.RemoveFirst();
        }

        _redo.Clear();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    // The step leaves the stack only after its delegate returns, so a throwing delegate leaves both stacks unchanged.
    // Changed and Applied are raised after the step moved, so an exception thrown by a subscriber escapes Undo and Redo
    // although the restore committed; callers must not report it as a failed restore (SessionHistoryCommands forwards
    // Applied per subscriber for that reason).
    public bool Undo()
    {
        if (_undo.Last is null)
        {
            return false;
        }

        var step = _undo.Last.Value;
        step.Undo();
        _undo.RemoveLast();
        _redo.AddLast(step);
        Changed?.Invoke(this, EventArgs.Empty);
        Applied?.Invoke(this, new HistoryAppliedEventArgs(step, isUndo: true));
        return true;
    }

    public bool Redo()
    {
        if (_redo.Last is null)
        {
            return false;
        }

        var step = _redo.Last.Value;
        step.Redo();
        _redo.RemoveLast();
        _undo.AddLast(step);
        Changed?.Invoke(this, EventArgs.Empty);
        Applied?.Invoke(this, new HistoryAppliedEventArgs(step, isUndo: false));
        return true;
    }

    public void Clear()
    {
        _undo.Clear();
        _redo.Clear();
        Changed?.Invoke(this, EventArgs.Empty);
    }
}

public sealed class HistoryAppliedEventArgs(HistoryStep step, bool isUndo) : EventArgs
{
    public HistoryStep Step { get; } = step;

    public bool IsUndo { get; } = isUndo;
}
