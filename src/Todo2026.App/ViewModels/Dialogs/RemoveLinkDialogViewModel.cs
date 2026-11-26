using CommunityToolkit.Mvvm.Input;

namespace Todo2026.App.ViewModels.Dialogs;

// Cancel is the first member on purpose: default(RemoveLinkChoice) and every dismissal (Esc, the application closing) mean
// Cancel, the safe value that changes nothing.
public enum RemoveLinkChoice
{
    Cancel,
    RemoveOnly,
    DeleteFile,
}

// The three-choice removal of a LINK whose Target is a managed file (Remove LINK from ITEM 2a; ITEM-16, D-24): "Remove link only"
// keeps the file, "Delete file and remove link" stages it for deletion at Save. The dialog names the caption and the file so the
// USER sees which file would go. Choosing never touches the disk: the page stages the file in its draft.
public sealed partial class RemoveLinkDialogViewModel(string caption, string fileName) : DialogViewModel<RemoveLinkChoice>
{
    public string Caption { get; } = caption;

    // The name of the managed file (a.eml), without its folder.
    public string FileName { get; } = fileName;

    public string Heading { get; } = "Remove link?";

    public string Message => $"'{Caption}' points to a file the app manages: {FileName}.";

    [RelayCommand]
    private void RemoveOnly() => Complete(RemoveLinkChoice.RemoveOnly);

    [RelayCommand]
    private void DeleteFile() => Complete(RemoveLinkChoice.DeleteFile);
}
