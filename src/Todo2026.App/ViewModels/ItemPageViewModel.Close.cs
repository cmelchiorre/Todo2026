using CommunityToolkit.Mvvm.Input;

namespace Todo2026.App.ViewModels;

// The Close of the ITEM PAGE lives in its own partial file: plan 03-05 puts the Save / Discard / Cancel flow of
// *Close ITEM PAGE* here. Until then it closes at once.
public sealed partial class ItemPageViewModel
{
    [RelayCommand]
    private void Close() => _navigator.CloseItem();
}
