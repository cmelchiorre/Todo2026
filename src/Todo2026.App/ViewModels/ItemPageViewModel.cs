using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Todo2026.App.Services;
using Todo2026.Core.Domain;

namespace Todo2026.App.ViewModels;

// Minimal ITEM PAGE host (D-11): read-only Title and Description and a Close. Editing is Phase 3.
// No Undo or Redo here: the session history is not available while the ITEM PAGE is active.
public sealed partial class ItemPageViewModel(Item item, PageNavigator navigator) : ObservableObject
{
    public Guid Id { get; } = item.Id;

    public string Title { get; } = item.Title;

    public string Description { get; } = item.Description;

    public bool HasDescription => !string.IsNullOrEmpty(Description);

    [RelayCommand]
    private void Close() => navigator.CloseItem();
}
