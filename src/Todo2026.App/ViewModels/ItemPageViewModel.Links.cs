using System.Collections.ObjectModel;
using System.IO;
using CommunityToolkit.Mvvm.Input;
using Todo2026.App.ViewModels.Dialogs;
using Todo2026.Core.Backlog;
using Todo2026.Core.Links;

namespace Todo2026.App.ViewModels;

// The Links control of the ITEM PAGE (Add LINK to ITEM (Manual), Edit LINK, Remove LINK from ITEM; ITEM-11, ITEM-15, ITEM-16, D-05,
// D-08, D-14). The rows are the LINKs of the DRAFT: adding, editing or removing one is one page-history step ("Add LINK
// '<caption>'", "Edit LINK '<caption>'", "Remove LINK '<caption>'"), Save writes them. The dialog is the link dialog of the Contents (heading "Link" or "Edit link", button "Set link"), which validates the
// caption and the target (D-02); a confirmed result is trusted here.
public sealed partial class ItemPageViewModel
{
    // The rows of the draft's LINKs in order (the position identifies a row: duplicates are allowed).
    public ObservableCollection<LinkRowViewModel> LinkRows { get; } = [];

    // "Add link" under the list (EditItem.AddLink:Manual): the empty link dialog opens; a confirmed LINK goes to the end of the
    // draft as one page step (ITEM-11 3, D-08). The answer is awaited BEFORE anything changes, so no edit spans an await; Cancel
    // (null) changes nothing and records nothing (3c).
    [RelayCommand(CanExecute = nameof(CanModifyLinks))]
    private async Task AddLinkAsync()
    {
        if (_dialogs.IsOpen)
        {
            return;
        }

        FlushTextEdit();
        var result = await _dialogs.ShowAsync(new LinkDialogViewModel(new LinkContext("", "", false, null)));
        if (result is null)
        {
            return;
        }

        Edit(
            $"Add LINK '{ShortCaption(result.Caption)}'",
            draft => draft with { Links = draft.Links.Add(new LinkDraft(result.Caption, result.Target)) });
    }

    // The pencil of a row, or a Ctrl+Click on its body (EditItem.EditLink, Edit LINK): the dialog "Edit link" opens prefilled with
    // that LINK; a confirmed change replaces it at the same position as one page step named with the new caption (ITEM-15, D-08).
    // Confirming the same values is no change at all: Edit makes an equal draft no step and no mark (3c). The generated name
    // EditLinkRowCommand keeps it apart from the Contents' EditLinkCommand (Ctrl+K).
    [RelayCommand(CanExecute = nameof(CanEditLinkRow))]
    private async Task EditLinkRowAsync(LinkRowViewModel? row)
    {
        if (row is null || _dialogs.IsOpen)
        {
            return;
        }

        FlushTextEdit();
        var result = await _dialogs.ShowAsync(new LinkDialogViewModel(new LinkContext(row.Caption, row.Target, true, null)));
        // The row must still be the LINK at its position (a row is identified by position; nothing should change the draft behind
        // the dialog, but a stale row never replaces another LINK).
        if (result is null || !IsRowCurrent(row))
        {
            return;
        }

        var oldTarget = row.Target;
        Edit(
            $"Edit LINK '{ShortCaption(result.Caption)}'",
            draft => draft with { Links = draft.Links.Replace(row.Index, new LinkDraft(result.Caption, result.Target)) });

        // A new target that no longer names the managed file of the old one keeps that file, exactly like "Remove link only" (code
        // review CR-02, the architect's decision): a file this page created (New document, an email copy) may already hold the
        // USER's work, so no later Save or leave removes it as unlinked (Discard still does, with the whole draft).
        if (ManagedPath.Normalize(oldTarget) is { } oldKey
            && !(ManagedPath.Normalize(result.Target) is { } newKey && ManagedPath.KeyComparer.Equals(oldKey, newKey)))
        {
            _keptCreatedFiles.Add(oldKey);
        }
    }

    // The "x" of a row (EditItem.RemoveLink, Remove LINK from ITEM; ITEM-16, D-05): the confirmation "Remove link?" opens; "Remove
    // link" takes exactly that LINK out of the draft as one page step named with its caption (D-08). The LINK is chosen by the
    // row's position, never by value, because identical LINKs are allowed (ITEM-11). Cancel or Esc changes nothing and records
    // nothing (4a). A LINK to a managed file asks with three choices instead (2a, D-24): "Delete file and remove link" removes the
    // LINK and stages its file in the draft as the SAME one step, so a page Undo brings both back; "Remove link only" stages
    // nothing. A removal never touches the disk: the staged file is deleted at Save, after the commit (plan 05-09).
    [RelayCommand(CanExecute = nameof(CanEditLinkRow))]
    private async Task RemoveLinkAsync(LinkRowViewModel? row)
    {
        if (row is null || !CanModifyLinks() || !IsRowCurrent(row))
        {
            return;
        }

        // The Contents typed so far enter the draft first, so an embedded link just typed counts as a reference (WR-07).
        SyncContents();
        FlushTextEdit();
        var stageFile = false;
        var keepFile = false;
        // A managed file that is still referenced elsewhere is in use (T-5-23; code review WR-07): by another LINK or an embedded
        // link of the draft, or by a LINK or an embedded link of any other stored ITEM. The ordinary two-choice confirmation is shown
        // and nothing can be staged, so a Save never deletes a file that something still links to. A folder under Files\ is no
        // managed file either (code review IN-05): it gets the same confirmation, so no Save reports a folder as deleted.
        if (TargetClassifier.Classify(row.Target).Kind == TargetKind.ManagedFile
            && !_files.IsFolder(row.Target)
            && !IsManagedFileReferencedElsewhere(Draft, row.Index, row.Target))
        {
            var choice = await _dialogs.ShowAsync(new RemoveLinkDialogViewModel(row.Caption, ManagedFileName(row.Target)));
            if (choice == RemoveLinkChoice.Cancel)
            {
                return;
            }

            stageFile = choice == RemoveLinkChoice.DeleteFile;
            keepFile = choice == RemoveLinkChoice.RemoveOnly;
        }
        else if (!await ConfirmOrdinaryRemovalAsync(row))
        {
            return;
        }

        // The row must still be the LINK at its position when the answer comes (T-5-43): a stale row never removes another LINK.
        if (!IsRowCurrent(row))
        {
            return;
        }

        var target = row.Target;
        Edit(
            $"Remove LINK '{ShortCaption(row.Caption)}'",
            draft => draft with
            {
                Links = draft.Links.RemoveAt(row.Index),
                StagedDeletions = stageFile && !IsReferencedByDraft(draft, row.Index, row.Target)
                    ? draft.StagedDeletions.Add(row.Target)
                    : draft.StagedDeletions,
            });

        // "Remove link only" of a file this page created is the USER's choice to keep it: a later Save or leave does not remove it
        // as unlinked (Discard still does, with the whole draft).
        if (keepFile && ManagedPath.Normalize(target) is { } kept)
        {
            _keptCreatedFiles.Add(kept);
        }
    }

    // The file name of a managed target (a.eml for Files\2026\11\a.eml), as the three-choice dialog names it.
    private static string ManagedFileName(string target) => Path.GetFileName(ManagedPath.Normalize(target) ?? target.Trim());

    // True when the managed file of `target` is still referenced by something other than the LINK at `index` of the draft (code
    // review WR-07): the draft itself (IsReferencedByDraft), or a LINK or an embedded link of any other stored ITEM. The store is read
    // only here, when a managed file is about to be offered for deletion.
    private bool IsManagedFileReferencedElsewhere(ItemDraft draft, int index, string target) =>
        IsReferencedByDraft(draft, index, target)
        || (ManagedPath.Normalize(target) is { } key && ManagedFilesReferencedByOtherItems([key]).Count > 0);

    // True when a LINK of the draft other than the one at `index`, or an embedded link of the draft's Contents, names the same
    // managed file (the same ManagedPath.Normalize key, compared ignoring case): the file is still in use.
    private static bool IsReferencedByDraft(ItemDraft draft, int index, string target) =>
        ManagedPath.Normalize(target) is { } key
        && ManagedFileReferences.ReferencedIn(
            draft.Links.Items.Where((_, position) => position != index).Select(link => link.Target), draft.Contents, [key]).Count > 0;

    // The managed files among `keys` that any other stored ITEM references (WR-07). Fail-safe: when the store cannot be read, every
    // key counts as referenced, so no file is offered for deletion or deleted on uncertainty.
    private IReadOnlySet<string> ManagedFilesReferencedByOtherItems(IReadOnlyCollection<string> keys)
    {
        if (keys.Count == 0)
        {
            return new HashSet<string>(ManagedPath.KeyComparer);
        }

        try
        {
            return _editService.ManagedFilesReferencedByOtherItems(Id, keys);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            return new HashSet<string>(keys.Select(key => ManagedPath.Normalize(key) ?? key), ManagedPath.KeyComparer);
        }
    }

    // The two-choice confirmation of an ordinary LINK (Remove LINK from ITEM 2), and of a managed LINK whose file is still in use:
    // Cancel and "Remove link"; true only for "Remove link".
    private async Task<bool> ConfirmOrdinaryRemovalAsync(LinkRowViewModel row) =>
        await _dialogs.ShowAsync(new ConfirmationDialogViewModel(
            "Remove link?",
            $"The link '{row.Caption}' will be removed from this ITEM.",
            "Remove link"));

    // A click on the caption of a LINK (EditItem.OpenLink, Open LINK; ITEM-18, D-04): the opener checks the target and hands it to
    // the operating system, or shows a notice. Opening is never a page step and reads or writes no draft field: only the target
    // text goes to the opener, whatever the outcome. It is available on a page opened for viewing too (D-05); never behind an
    // open dialog. While one open is still running the command is busy, so a double click starts one launch.
    [RelayCommand(CanExecute = nameof(CanOpenLink))]
    private async Task OpenLinkAsync(string? target) => await _opener.OpenAsync(target ?? "");

    // Dragging a row by its grip (EditItem.MoveLink, Order LINKS; ITEM-17, D-07): the LINK at `from` ends at `target` of the
    // resulting list as one page step named with its caption (D-08). A drop where it was is no change, no step and no mark (1a:
    // Edit ignores an equal draft). Nothing happens on a page opened for viewing, behind an open dialog, or for a position that is
    // not in the draft (a stale index never moves another LINK). The view calls this once, when the row is dropped.
    public void MoveLink(int from, int target)
    {
        if (!CanModifyLinks() || from < 0 || from >= Draft.Links.Count)
        {
            return;
        }

        Edit(
            $"Move LINK '{ShortCaption(Draft.Links.Items[from].Caption)}'",
            draft => draft with { Links = draft.Links.Move(from, target) });
    }

    private bool CanOpenLink() => !_dialogs.IsOpen;

    // Never behind an open dialog, and never on a page opened for viewing (D-05). The row parameter of the pencil does not matter.
    private bool CanModifyLinks() => !IsReadOnly && !_dialogs.IsOpen;

    private bool CanEditLinkRow(LinkRowViewModel? row) => row is not null && CanModifyLinks();

    // True while the row still shows the LINK at its position in the draft (a row is identified by position; duplicates allowed).
    private bool IsRowCurrent(LinkRowViewModel row) =>
        row.Index >= 0 && row.Index < Draft.Links.Count && Draft.Links.Items[row.Index] == new LinkDraft(row.Caption, row.Target);

    private void NotifyLinkCommandsChanged()
    {
        AddLinkCommand.NotifyCanExecuteChanged();
        EditLinkRowCommand.NotifyCanExecuteChanged();
        RemoveLinkCommand.NotifyCanExecuteChanged();
        OpenLinkCommand.NotifyCanExecuteChanged();
    }

    // The step names shorten a caption like a TAG name (40 characters, else 39 plus an ellipsis; ui-ux-specs 2.1).
    private static string ShortCaption(string caption) => ShortTagName(caption);

    // Rebuilds the rows from the draft only when they differ, so typing in the Title does not touch them.
    private void RefreshLinkRows()
    {
        var wanted = Draft.Links.Items
            .Select((link, index) => new LinkRowViewModel(index, link.Caption, link.Target))
            .ToList();
        if (wanted.SequenceEqual(LinkRows))
        {
            return;
        }

        LinkRows.Clear();
        foreach (var row in wanted)
        {
            LinkRows.Add(row);
        }
    }
}
