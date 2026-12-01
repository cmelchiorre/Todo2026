using CommunityToolkit.Mvvm.Input;

namespace Todo2026.App.ViewModels.Dialogs;

// RED skeleton (plan 06-10 Task 1).
public sealed class BusyDialogViewModel(string heading, string message) : DialogViewModel<bool>
{
    public string Heading { get; } = heading;

    public string Message { get; } = message;

    public void Finish() => Complete(true);
}
