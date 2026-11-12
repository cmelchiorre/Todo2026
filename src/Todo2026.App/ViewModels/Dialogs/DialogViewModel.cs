using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Todo2026.App.ViewModels.Dialogs;

// Base of every in-window dialog (D-08). DialogHost shows one at a time and DialogOverlay maps each type to a view.
public abstract class DialogViewModel : ObservableObject
{
    public abstract IRelayCommand CancelCommand { get; }
}

// A dialog completes exactly once with a result; null means cancelled. Later completions are ignored.
public abstract class DialogViewModel<TResult> : DialogViewModel
{
    private Action<TResult?>? _onComplete;

    protected DialogViewModel()
    {
        CancelCommand = new RelayCommand(() => Complete(default));
    }

    public override IRelayCommand CancelCommand { get; }

    public bool IsCompleted { get; private set; }

    internal void Attach(Action<TResult?> onComplete) => _onComplete = onComplete;

    // The first call wins and returns true; every later call does nothing and returns false.
    protected bool Complete(TResult? result)
    {
        if (IsCompleted)
        {
            return false;
        }

        IsCompleted = true;
        _onComplete?.Invoke(result);
        return true;
    }
}
