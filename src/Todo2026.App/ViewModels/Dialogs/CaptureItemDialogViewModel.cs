using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Todo2026.App.ViewModels.Dialogs;

public sealed record CaptureItemResult(string Title, string Description);

// Capture dialog of Create New ITEM (steps 1-3).
public sealed partial class CaptureItemDialogViewModel : DialogViewModel<CaptureItemResult>
{
    [ObservableProperty]
    public partial string Title { get; set; } = "";

    [ObservableProperty]
    public partial string Description { get; set; } = "";

    [RelayCommand]
    private void Create() => Complete(new CaptureItemResult(Title, Description));
}
