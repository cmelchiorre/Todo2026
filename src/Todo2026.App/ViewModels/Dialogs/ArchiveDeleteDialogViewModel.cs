using CommunityToolkit.Mvvm.Input;

namespace Todo2026.App.ViewModels.Dialogs;

// Cancel is the first member on purpose: default(ArchiveDeleteChoice) and every dismissal mean Cancel, the safe value (D-10).
public enum ArchiveDeleteChoice
{
    Cancel,
    Archive,
    Delete,
}

// The three-choice dialog of Delete or Archive ITEM. Archive keeps the ITEM on the ARCHIVE page, Delete removes it for good.
public sealed partial class ArchiveDeleteDialogViewModel(string itemTitle) : DialogViewModel<ArchiveDeleteChoice>
{
    public string ItemTitle { get; } = itemTitle;

    [RelayCommand]
    private void Archive() => Complete(ArchiveDeleteChoice.Archive);

    [RelayCommand]
    private void Delete() => Complete(ArchiveDeleteChoice.Delete);
}
