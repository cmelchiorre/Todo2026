using CommunityToolkit.Mvvm.ComponentModel;
using Todo2026.Core.Storage;

namespace Todo2026.App.ViewModels;

public sealed partial class BacklogPageViewModel(BacklogRepository backlog) : ObservableObject
{
    // Plan 01-04 replaces this with the resolved ITEM list.
    public bool IsEmpty { get; } = backlog.GetCurrentOrdering().Count == 0;
}
