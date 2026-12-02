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

    // Raised once per exception thrown by a Changed or Applied subscriber. The change had already committed when the
    // subscriber ran, so the failure concerns the view only (it may be stale); it never fails the change itself (D-30, IN-07).
    public event EventHandler<Exception>? SubscriberFailed;

    public void Push(HistoryStep step)
    {
        _undo.AddLast(step);
        while (_undo.Count > Capacity)
        {
            _undo.RemoveFirst();
        }

        _redo.Clear();
        RaiseChanged();
    }

    // The step leaves the stack only after its delegate returns, so a throwing delegate leaves both stacks unchanged.
    // Changed and Applied are raised after the step moved, each subscriber in its own try: a committed change is never
    // reported as failed by a subscriber. A throwing subscriber neither stops the others nor escapes Push, Undo, Redo or
    // Clear; the failure is reported through SubscriberFailed (SessionHistoryCommands turns it into a refresh notice).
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
        RaiseChanged();
        RaiseApplied(new HistoryAppliedEventArgs(step, isUndo: true));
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
        RaiseChanged();
        RaiseApplied(new HistoryAppliedEventArgs(step, isUndo: false));
        return true;
    }

    public void Clear()
    {
        _undo.Clear();
        _redo.Clear();
        RaiseChanged();
    }

    private void RaiseChanged()
    {
        if (Changed is null)
        {
            return;
        }

        foreach (var handler in Changed.GetInvocationList())
        {
            try
            {
                ((EventHandler)handler)(this, EventArgs.Empty);
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                ReportSubscriberFailure(ex);
            }
        }
    }

    private void RaiseApplied(HistoryAppliedEventArgs args)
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
                ReportSubscriberFailure(ex);
            }
        }
    }

    // A SubscriberFailed handler that throws is dropped: the reporter must not fail the change either.
    private void ReportSubscriberFailure(Exception failure)
    {
        if (SubscriberFailed is null)
        {
            return;
        }

        foreach (var handler in SubscriberFailed.GetInvocationList())
        {
            try
            {
                ((EventHandler<Exception>)handler)(this, failure);
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                // Dropped on purpose: the reporter must not fail the committed change.
            }
        }
    }
}

public sealed class HistoryAppliedEventArgs(HistoryStep step, bool isUndo) : EventArgs
{
    public HistoryStep Step { get; } = step;

    public bool IsUndo { get; } = isUndo;
}
