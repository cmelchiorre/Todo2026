using CommunityToolkit.Mvvm.ComponentModel;
using Todo2026.Core.Domain;
using Todo2026.Core.Storage;

namespace Todo2026.App.ViewModels;

public sealed partial class BacklogPageViewModel(BacklogRepository backlog) : ObservableObject
{
    // The resolved BACKLOG at construction time. Empty means no OPEN or SCHEDULED ITEM is listed (BKLG-02).
    public IReadOnlyList<Item> Items { get; } = backlog.GetOrderedBacklog();

    public bool IsEmpty => Items.Count == 0;

    public bool HasItems => Items.Count > 0;
}
