using Todo2026.App.Services;
using Todo2026.App.ViewModels.Dialogs;
using Todo2026.Core.Links;
using Todo2026.Core.Storage;

namespace Todo2026.App.ViewModels;

public sealed partial class ArchivePageViewModel
{
    // Raised after a deleted card left the list, with the index the card had: the view selects the card now at that index, else
    // the previous one, else the filter field.
    public event EventHandler<int>? DeleteFocusRequested;

    // Delete ARCHIVED ITEM: always one confirmation, with the initial focus on Cancel because nothing was chosen before it. The
    // record goes first; its managed files follow only for "Delete ITEM and files", best effort. Nothing is read or written
    // while the dialog is open.
    public async Task DeleteAsync(Guid id)
    {
        if (_dialogs.IsOpen || Items.FirstOrDefault(candidate => candidate.Id == id) is not { } card)
        {
            return;
        }

        IReadOnlyList<ManagedLinkFile> managed;
        try
        {
            // The rule of the other deletions: only files no other ITEM references, and never a folder.
            managed = _files is null
                ? []
                : [.. _archive.ManagedFilesToDeleteWithExport([id]).Where(file => !_files.IsFolder(file.RelativeTarget))];
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            ShowDeleteFailed(ex);
            return;
        }

        const string heading = "Delete ITEM?";
        var message = $"'{Shorten(card.Title)}' will be deleted permanently. This cannot be undone.";
        var deleteFiles = false;
        if (managed.Count == 0)
        {
            var confirmed = await _dialogs.ShowAsync(new ConfirmationDialogViewModel(heading, message, "Delete")
            {
                FocusCancelFirst = true,
                IsConfirmNeutral = true,
            });
            if (!confirmed)
            {
                return;
            }
        }
        else
        {
            var choice = await _dialogs.ShowAsync(new DeleteItemFilesDialogViewModel(card.Title, managed)
            {
                Heading = heading,
                Message = message + " It has files the app manages:",
                FocusCancelFirst = true,
            });
            if (choice is not (DeleteItemFilesChoice.ItemOnly or DeleteItemFilesChoice.ItemAndFiles))
            {
                return;
            }

            deleteFiles = choice == DeleteItemFilesChoice.ItemAndFiles;
        }

        try
        {
            _archive.DeletePermanently(id);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            ShowDeleteFailed(ex);
            TryRefresh(dataChanged: false);
            return;
        }

        var index = Items.IndexOf(card);
        if (index >= 0)
        {
            Items.RemoveAt(index);
        }

        ForgetMatch(id);
        TotalCount = Math.Max(0, TotalCount - 1);
        DeleteFocusRequested?.Invoke(this, Math.Max(0, index));

        if (deleteFiles && _files is not null)
        {
            ReportFilesLeftOnDisk(_files.DeleteFiles(managed.Select(file => file.RelativeTarget)), "The ITEM was deleted.");
        }
    }

    private void ShowDeleteFailed(Exception ex) =>
        _notifications.ShowError("The ITEM could not be deleted", StoreFailure.Describe(ex) + " Your data is unchanged.");
}
