using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Todo2026.App.ViewModels;

// RED stub (plan 06-08 Task 1).
public sealed partial class ArchivePageViewModel
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasFilterText))]
    public partial string FilterText { get; set; } = "";

    public bool HasFilterText => FilterText.Length > 0;

    public bool IsFiltered => Items.Count < 0;

    public bool HasNoMatches => IsFiltered;

    public TagSuggestionsViewModel Suggestions { get; } = new();

    [RelayCommand]
    private void ApplyFilter() => Suggestions.Dismiss();

    [RelayCommand]
    private void ClearFilter() => Suggestions.Dismiss();

    [RelayCommand]
    private void FilterOrComplete() => Suggestions.Dismiss();

    [RelayCommand]
    private void CloseSuggestionsOrClear() => Suggestions.Dismiss();
}
