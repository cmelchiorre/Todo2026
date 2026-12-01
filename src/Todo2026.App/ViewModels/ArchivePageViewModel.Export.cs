using System.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Todo2026.App.Services;
using Todo2026.App.Services.Export;
using Todo2026.App.ViewModels.Dialogs;
using Todo2026.Core.Domain;
using Todo2026.Core.Storage;

namespace Todo2026.App.ViewModels;

// Export ARCHIVE (ARCH-05, ARCH-06, D-01, D-20, D-22, D-23): the Export button of the page header. The dialog chooses the range
// and the format, Save As the file, and the exporter writes it on a background task. The range applies to the whole ARCHIVE and
// ignores the filter and the sort of the page (Additional Information). An export changes no data: no history step, no write to
// the store, both histories left as they are.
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
            ShowExportFailed(ex);
            return;
        }

        if (range is not { } bounds)
        {
            return;
        }

        // 3a: Cancel or Esc on the dialog changes nothing.
        var request = await _dialogs.ShowAsync(new ExportDialogViewModel(bounds.Oldest, bounds.Newest, CountInRangeOrZero));
        if (request is null)
        {
            return;
        }

        // Steps 4-5 (D-22): the standard Save As with the filter of the format, the suggested name and the overwrite prompt; 5a: a
        // cancel writes nothing. Documents is the initial folder until plan 06-12 remembers the folder of the session.
        var path = _fileDialogs.SaveAs(
            ArchiveExporter.FileFilter(request.Format),
            ArchiveExporter.Extension(request.Format),
            ArchiveExporter.SuggestedFileName(request.From, request.To, request.Format),
            Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments));
        if (path is null)
        {
            return;
        }

        try
        {
            // Read here, on the thread that owns the store; the background write gets the copies only (T-06-28).
            IReadOnlyList<Item> items = _archive.ItemsInRange(request.From, request.To);
            await _exporter.WriteAsync(path, request.Format, request.From, request.To, items);
            _notifications.ShowInfo("Export complete", $"{items.Count} ITEM(s) exported to {path}.");
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            ShowExportFailed(ex);
        }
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

    // 6a: the file could not be written; nothing in the store was touched.
    private void ShowExportFailed(Exception ex) =>
        _notifications.ShowError("The archive could not be exported", StoreFailure.Describe(ex) + " Your data is unchanged.");

    // D-01: the Export button follows the dialog state of the window.
    private void OnDialogsChanged(object? sender, PropertyChangedEventArgs args)
    {
        if (args.PropertyName is nameof(DialogHost.IsOpen) or null or "")
        {
            ExportCommand.NotifyCanExecuteChanged();
        }
    }
}
