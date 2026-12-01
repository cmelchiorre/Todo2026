using CommunityToolkit.Mvvm.Input;

namespace Todo2026.App.ViewModels.Dialogs;

// A non-cancellable busy state on the D-08 host (Pitfall 13): a heading and a message, no buttons. The USER cannot dismiss it
// (Cancel, Esc and every generic dismissal do nothing); the code that opened it completes it with Finish. While it is open every
// command is disabled (each checks !Dialogs.IsOpen) and MainWindow.OnClosing cancels a close (Pitfall 18).
public sealed class BusyDialogViewModel(string heading, string message) : DialogViewModel<bool>
{
    // Never executable, so no generic "cancel the open dialog" path (the window close of an ITEM PAGE) can end the busy state.
    private static readonly IRelayCommand NoCancel = new RelayCommand(() => { }, () => false);

    public string Heading { get; } = heading;

    public string Message { get; } = message;

    public override IRelayCommand CancelCommand => NoCancel;

    public void Finish() => Complete(true);
}
