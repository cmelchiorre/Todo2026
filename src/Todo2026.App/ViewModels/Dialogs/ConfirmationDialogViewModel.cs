using CommunityToolkit.Mvvm.Input;

namespace Todo2026.App.ViewModels.Dialogs;

// The one reusable two-button confirmation on the D-08 host. Cancel and every dismissal complete with default, i.e. false,
// the safe value; only Confirm completes with true.
public sealed partial class ConfirmationDialogViewModel(string heading, string message, string confirmLabel) : DialogViewModel<bool>
{
    public string Heading { get; } = heading;

    public string Message { get; } = message;

    public string ConfirmLabel { get; } = confirmLabel;

    [RelayCommand]
    private void Confirm() => Complete(true);
}
