using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Todo2026.Core.Backlog;

namespace Todo2026.App.ViewModels.Dialogs;

public sealed record CaptureItemResult(string Title, string Description);

// Capture dialog of Create New ITEM (steps 1-3). The fields are single-line.
public sealed partial class CaptureItemDialogViewModel : DialogViewModel<CaptureItemResult>
{
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(CreateCommand))]
    public partial string Title { get; set; } = "";

    [ObservableProperty]
    public partial string Description { get; set; } = "";

    // A Title with no visible character cannot be confirmed (alternate 3a); an empty Description is allowed.
    private bool CanCreate() => !string.IsNullOrWhiteSpace(Title);

    // Pasted line breaks become one space (plan decision P2-03, the shared ItemDraft.SingleLine rule of D-09); the
    // text is otherwise kept exactly as typed.
    [RelayCommand(CanExecute = nameof(CanCreate))]
    private void Create() =>
        Complete(new CaptureItemResult(ItemDraft.SingleLine(Title), ItemDraft.SingleLine(Description)));
}
