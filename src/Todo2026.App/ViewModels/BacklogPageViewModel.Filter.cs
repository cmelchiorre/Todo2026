using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Todo2026.App.ViewModels;

// The BACKLOG filter (Filter BACKLOG, BKLG-11). API surface only for now: the behavior follows in the GREEN step.
public sealed partial class BacklogPageViewModel
{
    [ObservableProperty]
    public partial string FilterText { get; set; } = "";

    public bool IsFiltered => Items.Count < 0;

    public bool HasNoMatches => Items.Count < 0;

    public int TotalCount => Items.Count;

    [RelayCommand]
    private void ApplyFilter() => _ = _tags;

    [RelayCommand]
    private void ClearFilter() => _ = _tags;
}
