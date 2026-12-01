using CommunityToolkit.Mvvm.Input;

namespace Todo2026.App.ViewModels.Dialogs;

// The one reusable two-button confirmation on the D-08 host. Cancel and every dismissal complete with default, i.e. false,
// the safe value; only Confirm completes with true.
public sealed partial class ConfirmationDialogViewModel(string heading, string message, string confirmLabel) : DialogViewModel<bool>
{
    public string Heading { get; } = heading;

    public string Message { get; } = message;

    public string ConfirmLabel { get; } = confirmLabel;

    // ui-ux-specs 2.1 Confirmation gives the initial focus to the primary button. A confirmation whose safe answer is Cancel
    // (Open LINK 3d, "Open this file?"; D-17) sets this, so a reflex Enter on an unread dialog cancels. False keeps every other use.
    public bool FocusCancelFirst { get; init; }

    // The confirm button in the neutral style (ui-ux-specs 1.7 neutral button, never the accent): an irreversible choice such as
    // the deletion of exported ITEMs (Export ARCHIVE 3b, D-21). False keeps the primary style of every other use.
    public bool IsConfirmNeutral { get; init; }

    [RelayCommand]
    private void Confirm() => Complete(true);
}
