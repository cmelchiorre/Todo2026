using System.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Todo2026.App.Services;
using Todo2026.App.Services.Export;
using Todo2026.App.Services.Links;
using Todo2026.App.ViewModels.Dialogs;
using Todo2026.Core.Domain;
using Todo2026.Core.Links;
using Todo2026.Core.Storage;

namespace Todo2026.App.ViewModels;

// Export ARCHIVE (ARCH-05..ARCH-07, D-01, D-20..D-23): the Export button of the page header. The dialog chooses the range, the
// format and whether the exported ITEMs are deleted afterwards, Save As the file, and the exporter writes it on a background task.
// The range applies to the whole ARCHIVE and ignores the filter and the sort of the page (Additional Information). Without the
// delete option an export changes no data: no history step, no write to the store, both histories left as they are. With it, the
// exported ITEMs are deleted only after the file was written completely and the USER confirmed (3b, 6b).
public sealed partial class ArchivePageViewModel
{
    // Show ARCHIVE PAGE 3a, D-05: Export is disabled while the ARCHIVE is empty, and while any dialog is open (D-01). While the
    // export runs the command is busy, so it cannot start twice.
    private bool CanExport() => TotalCount > 0 && !_dialogs.IsOpen && _fileDialogs is not null && _exporter is not null;

    [RelayCommand(CanExecute = nameof(CanExport))]
    private async Task ExportAsync()
    {
        if (_fileDialogs is null || _exporter is null)
        {
            return;
        }

        (DateOnly Oldest, DateOnly Newest)? range;
        try
        {
            range = _archive.ArchivedDateRange();
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            ShowExportFailed(StoreFailure.Describe(ex));
            return;
        }

        if (range is not { } bounds)
        {
            return;
        }

        // 3a: Cancel or Esc on the dialog changes nothing. 3b: with the delete option on, the extra confirmation follows; its
        // Cancel or a dismissal goes back to the export dialog with the inputs kept: a NEW dialog seeded with the previous request,
        // because a dialog completes only once (Pitfall 13). Nothing is written or deleted on the way.
        ExportRequest? previous = null;
        ExportRequest request;
        IReadOnlyList<ManagedLinkFile> filesToDelete = [];
        while (true)
        {
            var answer = await _dialogs.ShowAsync(
                new ExportDialogViewModel(bounds.Oldest, bounds.Newest, CountInRangeOrZero, previous));
            if (answer is null)
            {
                return;
            }

            if (!answer.DeleteAfterExport)
            {
                request = answer;
                break;
            }

            var deletion = await ConfirmDeletionAsync(answer);
            if (deletion is null)
            {
                return; // the store could not be read: the failure notice is shown, nothing was written
            }

            if (deletion.Confirmed)
            {
                request = answer;
                filesToDelete = deletion.Files;
                break;
            }

            previous = answer;
        }

        // Steps 4-5 (D-22): the standard Save As with the filter of the format, the suggested name and the overwrite prompt; 5a: a
        // cancel writes nothing and deletes nothing. It opens in the folder of the last successful export of this session, else in
        // Documents (Additional Information: remembered for the session only).
        var path = _fileDialogs.SaveAs(
            ArchiveExporter.FileFilter(request.Format),
            ArchiveExporter.Extension(request.Format),
            ArchiveExporter.SuggestedFileName(request.From, request.To, request.Format),
            _exporter.LastFolder ?? Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments));
        if (path is null)
        {
            return;
        }

        // D-22, Pitfall 13: while the file is written the export dialog is shown again, seeded with the confirmed request, in its
        // busy state ("Exporting…", every control disabled, Esc and Enter ignored). A dialog completes only once, so this is a new
        // instance; it is not awaited, and only this code closes it, when the write ends. While it is open no command runs (each
        // checks the dialog state) and the window refuses to close (MainWindow.OnClosing, Pitfall 18).
        var busy = new ExportDialogViewModel(bounds.Oldest, bounds.Newest, CountInRangeOrZero, previous: request) { IsBusy = true };
        _ = _dialogs.ShowAsync(busy);
        IReadOnlyList<Item> items = [];
        Exception? failure = null;
        try
        {
            // Read here, on the thread that owns the store; the background write gets the copies only (T-06-28).
            items = _archive.ItemsInRange(request.From, request.To);
            await _exporter.WriteAsync(path, request.Format, request.From, request.To, items);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            failure = ex;
        }
        finally
        {
            busy.Finish();
        }

        // The notice comes once the dialog has closed: the D-23 information, or the 6a failure. Nothing is retried, and after a
        // failed write nothing is deleted (6a; Additional Information: the deletion only after a successful write).
        if (failure is not null)
        {
            ShowExportFailed(ArchiveExporter.DescribeFailure(failure));
            return;
        }

        var exported = $"{items.Count} ITEM(s) exported to {path}.";
        if (!request.DeleteAfterExport)
        {
            _notifications.ShowInfo("Export complete", exported);
            return;
        }

        // 6b: the file is complete at its place (File.Move succeeded), so the exported ITEMs are deleted now, in one transaction:
        // the ones that were written, no other. The service empties the session history. The files of the "ITEMs and files"
        // choice follow only after the records are gone, through ManagedFileStore, best effort; a file left on disk never undoes the
        // deletion (3a.3a of Delete or Archive ITEM).
        if (!DeleteExportedItems(items))
        {
            return;
        }

        _notifications.ShowInfo("Export complete", exported + " They were deleted from Todo2026.");
        if (filesToDelete.Count > 0 && _files is not null)
        {
            ReportFilesLeftOnDisk(_files.DeleteFiles(filesToDelete.Select(file => file.RelativeTarget)), "The ITEMs were deleted.");
        }
    }

    // The USER's answer to the extra confirmation of 3b: whether to delete, and the managed files to delete with the ITEMs (empty
    // for the two-choice confirmation and for "Delete ITEMs only").
    private sealed record DeletionAnswer(bool Confirmed, IReadOnlyList<ManagedLinkFile> Files);

    // 3b (D-21): the extra confirmation of the deletion, stating the number of ITEMs and that it is permanent. The managed files of
    // the ITEMs in the range are read before it opens, and nothing is read or written while it is open. Without such a file it is
    // the two-choice confirmation: Cancel has the initial focus and Delete is the neutral button, so a reflex Enter never deletes.
    // With files it is the managed-files dialog of Delete ITEM with the export texts: the files are listed (file name and LINK
    // caption) and "Delete ITEMs only", which keeps them, has the initial focus. Only the files no ITEM outside the export
    // references are listed (WR-07), and a folder under Files is never listed (IN-05). Null: the range could not be read (the
    // failure notice is shown).
    private async Task<DeletionAnswer?> ConfirmDeletionAsync(ExportRequest request)
    {
        IReadOnlyList<Guid> ids;
        IReadOnlyList<ManagedLinkFile> managed;
        try
        {
            ids = [.. _archive.ItemsInRange(request.From, request.To).Select(item => item.Id)];
            managed = _files is null
                ? []
                : [.. _archive.ManagedFilesToDeleteWithExport(ids).Where(file => !_files.IsFolder(file.RelativeTarget))];
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            ShowExportFailed(StoreFailure.Describe(ex));
            return null;
        }

        var heading = $"Delete {ids.Count} ITEM(s)?";
        var message = $"After the export, the {ids.Count} exported ITEM(s) will be deleted permanently. This cannot be undone.";
        if (managed.Count == 0)
        {
            var confirmed = await _dialogs.ShowAsync(new ConfirmationDialogViewModel(heading, message, "Delete")
            {
                FocusCancelFirst = true,
                IsConfirmNeutral = true,
            });
            return new DeletionAnswer(confirmed, []);
        }

        var choice = await _dialogs.ShowAsync(new DeleteItemFilesDialogViewModel(string.Empty, managed)
        {
            Heading = heading,
            Message = message + " They have files the app manages:",
            ItemAndFilesLabel = "Delete ITEMs and files",
            ItemOnlyLabel = "Delete ITEMs only",
        });
        return choice switch
        {
            DeleteItemFilesChoice.ItemAndFiles => new DeletionAnswer(true, managed),
            DeleteItemFilesChoice.ItemOnly => new DeletionAnswer(true, []),
            _ => new DeletionAnswer(false, []), // Cancel, Esc and every dismissal: back to the export dialog
        };
    }

    // 6b: deletes the exported ITEMs (the second sanctioned deletion path, STORE-05) and refreshes the list, so their cards leave
    // the ARCHIVE. A failure deletes nothing: the file is written and the data is as it was. Returns whether the ITEMs were deleted.
    private bool DeleteExportedItems(IReadOnlyList<Item> exported)
    {
        try
        {
            _archive.DeleteExported([.. exported.Select(item => item.Id)]);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            _notifications.ShowError(
                "The exported ITEMs could not be deleted",
                StoreFailure.Describe(ex) + " The export file was written. Your data is unchanged.");
            TryRefresh(dataChanged: false);
            return false;
        }

        TryRefresh(dataChanged: true);
        return true;
    }

    // 3a.3a of Delete or Archive ITEM, for the ARCHIVE deletions: one notice names each file left on disk with its cause, in the
    // listed order, and says what was deleted. A file that no longer exists is not a leftover.
    private void ReportFilesLeftOnDisk(IReadOnlyList<FileLeftOnDisk> leftovers, string deleted)
    {
        if (leftovers.Count == 0)
        {
            return;
        }

        var title = leftovers.Count == 1 ? "A file was left on disk" : "Files were left on disk";
        var detail = string.Join(" ", leftovers.Select(leftover => leftover.FileName + ": " + leftover.Cause)) + " " + deleted;
        _notifications.ShowError(title, detail);
    }

    // The count line of the dialog re-reads the store as a date changes; a read that fails shows no count rather than a raw error
    // (the confirmation then stays disabled, and the export itself reports a failing store).
    private int CountInRangeOrZero(DateOnly from, DateOnly to)
    {
        try
        {
            return _archive.CountInRange(from, to);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            return 0;
        }
    }

    // 6a: the file could not be written; nothing in the store was touched. The cause is plain text for the USER.
    private void ShowExportFailed(string cause) =>
        _notifications.ShowError("The archive could not be exported", cause + " Your data is unchanged.");

    // D-01: the Export button follows the dialog state of the window.
    private void OnDialogsChanged(object? sender, PropertyChangedEventArgs args)
    {
        if (args.PropertyName is nameof(DialogHost.IsOpen) or null or "")
        {
            ExportCommand.NotifyCanExecuteChanged();
        }
    }
}
