using System.IO;
using Todo2026.App.Services.Drops;
using Todo2026.App.Services.Email;
using Todo2026.App.ViewModels.Dialogs;
using Todo2026.Core.Links;
using Todo2026.Core.Storage;

namespace Todo2026.App.ViewModels;

// A drop on the Links control of the ITEM PAGE (Add LINK to ITEM (Drag and Drop); ITEM-12, ITEM-13, INTEG-02, D-08, D-09, D-10,
// D-21, D-22). One file, folder or web address opens the link dialog with the Target read-only and the Caption pre-filled; Confirm
// adds the LINK at the end of the draft as the same step as the manual add ("Add LINK '<caption>'"), Cancel adds nothing. The view
// (LinksView) only routes the drag events here.
//
// A dragged email (D-22): its bytes are read into memory at the drop and its subject is read at once (a message that cannot become
// an .eml is refused there, flow 5a, before any dialog). The dialog shows the read-only Target EmailTargetDisplay. Only
// Confirm converts the message to .eml and writes it, on a worker, as email-<yyyyMMdd-HHmmss>-<slug>.eml into
// <DataPath>\Files\<YYYY>\<MM>\ (name computed then, atomic .tmp-then-move by ManagedFileStore.CreateUnique). Back on the UI thread
// the file joins the page's created files (Discard deletes it, D-24, plan 05-18) and the LINK is appended, in one step, after the
// file exists (step 5). Cancel writes nothing (4b, T-5-36). Any failure shows one notice and leaves no file and no LINK.
public sealed partial class ItemPageViewModel
{
    // The D-09 notice of a refused drop (title, then cause and the reassurance, ui-ux-specs 1.11 failure notices).
    private const string RejectedTitle = "That item cannot be added as a LINK";
    private const string RejectedDetail = "Drop one file, folder, web address or email at a time. Your data is unchanged.";

    // Flow 5a of a dragged email (D-11(3), D-21, D-22): the title, then the plain cause and the reassurance.
    private const string EmailFailureTitle = "The email could not be added";
    private const string EmailCannotConvert = "The message format cannot be converted.";
    private const string EmailTooLarge = "The email is larger than 100 MB.";
    private const string EmailPageClosed = "The ITEM PAGE was closed before the copy was saved.";

    // The read-only Target of the link dialog for an email: the file does not exist yet and its name is computed at Confirm (D-22).
    private const string EmailTargetDisplay = "Email (saved as an .eml copy)";

    // The .eml copies being converted and written after a confirmed dialog (no dialog is open then). Leaving the page waits for
    // them (PendingEmailCopies), so a copy is never written after the page decided what to keep.
    private readonly List<Task> _emailCopies = [];

    private bool _disposed;

    // Completes when every confirmed email copy of this page has been written and linked, or has failed with its notice. Never faults.
    public Task PendingEmailCopies => _emailCopies.Count == 0 ? Task.CompletedTask : Task.WhenAll([.. _emailCopies]);

    // What a drag over the Links control would do (D-10, D-18): nothing on a page opened for viewing or behind an open dialog.
    public DropCheck CheckDrop(System.Windows.IDataObject data)
    {
        ArgumentNullException.ThrowIfNull(data);
        return CanModifyLinks() ? DropReader.Inspect(data) : DropCheck.Nothing;
    }

    // The drop. Everything the dialog needs is read from the data object synchronously, BEFORE the first await: the OLE data object
    // is valid only while Drop runs and is never kept (INTEG-02). The draft changes only after the dialog is confirmed, on the UI
    // thread that awaited it. A drop on a page opened for viewing or while a dialog is open changes nothing (ITEM-12 concurrency).
    public async Task DropAsync(System.Windows.IDataObject data)
    {
        ArgumentNullException.ThrowIfNull(data);
        if (!CanModifyLinks())
        {
            return;
        }

        string caption;
        string target;
        switch (DropReader.Read(data))
        {
            case DropResult.LocalItem item:
                target = item.FullPath;
                caption = LocalCaption(target);
                break;

            // The address is stored as the source provided it; the Caption is the title the source supplied, else the address.
            case DropResult.Url url:
                target = url.Address;
                caption = url.Title ?? url.Address;
                break;

            case DropResult.Email email:
                await DropEmailAsync(email);
                return;

            // 5a: a mail that the drag source could not hand over, or one above the size cap (T-5-35).
            case DropResult.Rejected { Reason: DropRejection.EmailUnreadable }:
                ShowEmailFailure(EmailCannotConvert);
                return;

            case DropResult.Rejected { Reason: DropRejection.TooLarge }:
                ShowEmailFailure(EmailTooLarge);
                return;

            // D-09: several items, or an item that is not a file, folder, URL or email, are refused with a notice, never silently.
            default:
                _notifications.ShowError(RejectedTitle, RejectedDetail);
                return;
        }

        FlushTextEdit();
        var result = await _dialogs.ShowAsync(LinkDialogViewModel.ForDrop(caption, target));
        if (result is null)
        {
            return;
        }

        Edit(
            $"Add LINK '{ShortCaption(result.Caption)}'",
            draft => draft with { Links = draft.Links.Add(new LinkDraft(result.Caption, target)) });
    }

    // D-22: the subject is read now (cheap) for the Caption; a message that could never become an .eml is refused here, so no
    // dialog opens for it. The bytes stay in memory, held by this call, until the dialog is confirmed or cancelled.
    private async Task DropEmailAsync(DropResult.Email email)
    {
        string subject;
        try
        {
            subject = _emailConverter.ReadSubject(email.Bytes, email.Format);
        }
        catch (EmailNotConvertibleException ex)
        {
            ShowEmailFailure(ex.Message);
            return;
        }

        FlushTextEdit();

        // 4a: an empty subject opens the dialog with an empty Caption, which cannot be confirmed until the USER types one.
        var result = await _dialogs.ShowAsync(LinkDialogViewModel.ForDrop(OneLine(subject), EmailTargetDisplay));
        if (result is null)
        {
            return; // 4b: nothing was written, nothing is added
        }

        // Tracked like a New document in flight (05-18): a leave waits for the copy, so it is linked and in the created files first.
        var copy = TrackPendingOperation(CopyEmailAsync(email, result.Caption));
        _emailCopies.Add(copy);
        try
        {
            await copy;
        }
        finally
        {
            _emailCopies.Remove(copy);
        }
    }

    // Step 5: the .eml is built and written on a worker (a large message or a slow Data Path must not freeze the page); the page
    // changes only afterwards, on the UI thread. The file name uses the caption the USER confirmed and the moment of Confirm.
    private async Task CopyEmailAsync(DropResult.Email email, string caption)
    {
        var localNow = _editService.LocalNow();
        string relative;
        try
        {
            relative = await Task.Run(() =>
            {
                var eml = _emailConverter.ToEml(email.Bytes, email.Format);
                return _files.CreateUnique(ManagedFileKind.Email, caption, localNow, stream => stream.Write(eml));
            });
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            // 5a at Confirm: the conversion failed (nothing was written) or the write failed (CreateUnique removed its .tmp).
            ShowEmailFailure(ex is EmailNotConvertibleException or IOException ? ex.Message : StoreFailure.Describe(ex));
            return;
        }

        // A page that was closed meanwhile can no longer hold the LINK: the new file is removed again, and a file that cannot be
        // removed is named in the notice, never left behind silently (T-5-33).
        if (_disposed)
        {
            var leftovers = _files.DeleteFiles([relative]);
            ShowEmailFailure(EmailPageClosed + string.Concat(
                leftovers.Select(leftover => " The new file was left on disk: " + leftover.FileName + ": " + leftover.Cause)));
            return;
        }

        // One UI-thread step: the file joins the created files (so Discard removes it) and the LINK is appended after it exists.
        _createdFiles.Add(relative);
        Edit(
            $"Add LINK '{ShortCaption(caption)}'",
            draft => draft with { Links = draft.Links.Add(new LinkDraft(caption, relative)) });
    }

    // D-30, Phase 5 IN-08: a drop whose work failed after its first await (the dialog host, the edit) tells the USER with one notice.
    // A drop only ever changes the draft, never the store, so the data is unchanged. Public so the view (and a test) calls it.
    public void ReportDropFailure(Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);
        _notifications.ShowError("The link could not be added", StoreFailure.Describe(exception) + " Your data is unchanged.");
    }

    private void ShowEmailFailure(string cause) => _notifications.ShowError(EmailFailureTitle, cause + " Your data is unchanged.");

    // A subject is one line in the Caption field: line breaks and tabs (a folded header, a careless sender) become spaces.
    private static string OneLine(string subject) =>
        string.Join(' ', (subject ?? "").Split(['\r', '\n', '\t'], StringSplitOptions.RemoveEmptyEntries)).Trim();

    // The Caption of a dropped file or folder is its name as the file system spells it, extension included; a drive root has no
    // name and keeps its path (C:\).
    private static string LocalCaption(string fullPath)
    {
        var name = Path.GetFileName(fullPath.TrimEnd('\\', '/'));
        return name.Length > 0 ? name : fullPath;
    }
}
