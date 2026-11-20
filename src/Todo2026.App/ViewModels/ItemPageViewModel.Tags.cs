using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Todo2026.App.ViewModels;

// RED skeleton (compile only): replaced by the implementation in the GREEN commit.
public sealed partial class ItemPageViewModel
{
    [ObservableProperty]
    public partial string TagEntryText { get; set; } = "";

    public ObservableCollection<TagBadgeViewModel> TagBadges { get; } = [];

    public void CommitTagEntry() => _ = Draft;
}
