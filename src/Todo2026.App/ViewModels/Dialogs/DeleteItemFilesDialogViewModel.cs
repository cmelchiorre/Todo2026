using CommunityToolkit.Mvvm.Input;
using Todo2026.Core.Links;

namespace Todo2026.App.ViewModels.Dialogs;

// Cancel is the first member on purpose: default(DeleteItemFilesChoice) and every dismissal (Esc, the application closing) mean
// Cancel, the safe value that changes nothing (Delete or Archive ITEM 3a.5).
public enum DeleteItemFilesChoice
{
    Cancel,
    ItemOnly,
    ItemAndFiles,
}

// The managed-files dialog of Delete ITEM (Delete or Archive ITEM 3a.2; BKLG-08, D-13): shown after the Delete choice when the ITEM
// has LINKs to files the app manages. It lists each file once, with the caption of its first LINK. Choosing never touches the
// store or the disk: the BACKLOG page deletes the record first and only then, for "Delete ITEM and files", the files. Export
// ARCHIVE 3b (D-21) shows the same dialog, with its own texts, before the exported ITEMs are deleted (the same order applies).
public sealed partial class DeleteItemFilesDialogViewModel(string itemTitle, IReadOnlyList<ManagedLinkFile> files)
    : DialogViewModel<DeleteItemFilesChoice>
{
    public string ItemTitle { get; } = itemTitle;

    public IReadOnlyList<ManagedLinkFile> Files { get; } = files;

    // The texts of Delete ITEM (3a.2) by default. Export ARCHIVE 3b (D-21) sets its own, so the dialog's look, button order and keys
    // exist once for both flows.
    public string Heading { get; init; } = "Delete ITEM and its files?";

    public string Message { get; init; } = $"'{itemTitle}' has files the app manages:";

    public string ItemAndFilesLabel { get; init; } = "Delete ITEM and files";

    public string ItemOnlyLabel { get; init; } = "Delete ITEM only";

    // True where this dialog is the only confirmation of the deletion (Delete ARCHIVED ITEM): Cancel has the initial focus.
    public bool FocusCancelFirst { get; init; }

    [RelayCommand]
    private void ItemOnly() => Complete(DeleteItemFilesChoice.ItemOnly);

    [RelayCommand]
    private void ItemAndFiles() => Complete(DeleteItemFilesChoice.ItemAndFiles);
}
