using CommunityToolkit.Mvvm.ComponentModel;
using Todo2026.App.ViewModels.Dialogs;

namespace Todo2026.App.Services;

// The single in-window modal host (D-08). One dialog at a time; DialogOverlay renders Current.
public sealed partial class DialogHost : ObservableObject
{
    [ObservableProperty]
    public partial DialogViewModel? Current { get; private set; }

    public bool IsOpen => Current is not null;

    // Completes with the dialog's result, or null when the USER cancelled.
    public Task<TResult?> ShowAsync<TResult>(DialogViewModel<TResult> dialog)
    {
        if (IsOpen)
        {
            throw new InvalidOperationException("A dialog is already open.");
        }

        // Continuations run inline on purpose: tests (and the UI thread) continue right after the dialog completes.
        var completion = new TaskCompletionSource<TResult?>();
        dialog.Attach(result =>
        {
            Current = null;
            completion.TrySetResult(result);
        });
        Current = dialog;
        return completion.Task;
    }

    partial void OnCurrentChanged(DialogViewModel? value) => OnPropertyChanged(nameof(IsOpen));
}
