using System.IO;
using CommunityToolkit.Mvvm.Input;
using Todo2026.App.Services.Links;
using Todo2026.App.ViewModels.Dialogs;
using Todo2026.Core.Links;

namespace Todo2026.App.ViewModels;

// "New document" on the Links control (EditItem.AddLink:CreateAndLink, Create FILE and add LINK; ITEM-14, D-08, D-12, D-13, D-24):
// the USER names a note, the application writes an empty Word document into <DataPath>\Files\<YYYY>\<MM>\, opens it in the
// associated application and appends the LINK with the path relative to the Data Path.
//
// Creating a file is not undoable: it records no page step and empties the page history (D-08, Undo Last Change), because an Undo
// that removed the LINK would leave a file the draft no longer knows. Instead every created file joins the page's created-files set,
// which is page state, not part of the draft snapshot (D-24): Undo never deletes a file. A successful Save empties the set
// (TrySave); Discard deletes what is still in it (plan 05-18).
//
// Order (ITEM-14 concurrency edge): the caption is asked first; the association check runs before anything is created; the file is
// written and closed (the package is disposed inside CreateUnique) before the launch; the launch runs on a worker; the draft changes
// only after a successful launch, on the UI thread that awaited it. Every failure shows exactly one notice and leaves the draft, the
// page history and the created-files set as they were.
public sealed partial class ItemPageViewModel
{
    private const string NewDocumentNoticeTitle = "The document could not be created";
    private const string DefaultNoteCaption = "Note";
    private const string DocxExtension = ".docx";
    private const string DocumentPageClosed = "The ITEM PAGE was closed before the document was linked.";

    private readonly List<string> _createdFiles = [];

    // The relative targets of the files created on this page since the last successful Save, in creation order.
    public IReadOnlyList<string> CreatedFiles => _createdFiles;

    [RelayCommand(CanExecute = nameof(CanModifyLinks))]
    private async Task NewDocumentAsync()
    {
        if (_dialogs.IsOpen)
        {
            return;
        }

        FlushTextEdit();
        var result = await _dialogs.ShowAsync(LinkDialogViewModel.ForNewDocument(DefaultNoteCaption));
        if (result is null)
        {
            return; // 3b: Cancel creates nothing
        }

        // From here on the page is changed only after awaits: a leave (Close ITEM PAGE, the window close) waits for this operation
        // first, so the note it creates is linked and in the created-files set before the USER decides Save or Discard (05-18).
        await TrackPendingOperation(CreateAndLinkAsync(result.Caption));
    }

    // Steps 4 to 7 of Create FILE and add LINK, after the caption was confirmed.
    private async Task CreateAndLinkAsync(string caption)
    {
        // 4a: no application for .docx: nothing is created (an "Open with" chooser would follow otherwise, D-17).
        if (!_opener.HasApplicationFor(DocxExtension))
        {
            ShowNewDocumentFailure($"No application is associated with {DocxExtension} files.");
            return;
        }

        // 5, 5a: the file is written under a unique name; a failure leaves nothing behind and adds nothing.
        string relative;
        try
        {
            var localNow = _editService.LocalNow();
            relative = await Task.Run(() => _files.CreateUnique(ManagedFileKind.Note, caption, localNow, DocxWriter.WriteEmpty));
        }
        catch (IOException ex)
        {
            ShowNewDocumentFailure(ex.Message);
            return;
        }

        // A page that was closed meanwhile can no longer hold the LINK (D-30, Phase 5 IN-07). A leave waits for this operation
        // today, but the ARCHIVE now opens ITEM PAGEs too (plan 06-03), so a page can be disposed by a path that does not: the new
        // file is removed again before anything is opened for it.
        if (_disposed)
        {
            ReportClosedPage(relative);
            return;
        }

        // 6, 6a: the closed file is handed to the shell; a launch failure removes the new file again and adds nothing. A file that
        // cannot be removed (something holds it open) is never left behind silently: the one notice names it (T-5-33).
        var full = _files.Resolve(relative) ?? throw new InvalidOperationException("A created file is always a managed file.");
        if (await _opener.StartCreatedAsync(full) is { } cause)
        {
            var leftovers = _files.DeleteFiles([relative]);
            ShowNewDocumentFailure(cause + string.Concat(
                leftovers.Select(leftover => " The new file was left on disk: " + leftover.FileName + ": " + leftover.Cause)));
            return;
        }

        // The page was closed while the shell was opening the note: the same guard once more, now that the last await is over.
        if (_disposed)
        {
            ReportClosedPage(relative);
            return;
        }

        // 7: the LINK is appended. No page step: the page history is emptied (D-08), like a Save re-bases an open text visit.
        _createdFiles.Add(relative);
        var linked = Draft with { Links = Draft.Links.Add(new LinkDraft(caption, relative)) };
        RebaseTextEdit(linked);
        _pageHistory.Clear();
        Draft = linked;
    }

    // The page was disposed before the LINK could be added: the new file goes again through the managed file store, and the one
    // notice names any file that could not be removed, never leaving it behind silently (T-5-33).
    private void ReportClosedPage(string relative)
    {
        var leftovers = _files.DeleteFiles([relative]);
        ShowNewDocumentFailure(DocumentPageClosed + string.Concat(
            leftovers.Select(leftover => " The new file was left on disk: " + leftover.FileName + ": " + leftover.Cause)));
    }

    private void ShowNewDocumentFailure(string cause) =>
        _notifications.ShowError(NewDocumentNoticeTitle, cause + " Your data is unchanged.");
}
