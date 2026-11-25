using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.Input;
using Todo2026.App.ViewModels.Dialogs;
using Todo2026.Core.Links;

namespace Todo2026.App.ViewModels;

// The Links control of the ITEM PAGE (Add LINK to ITEM (Manual), Edit LINK; ITEM-11, ITEM-15, D-05, D-08, D-14). The rows are the
// LINKs of the DRAFT: adding or editing one is one page-history step ("Add LINK '<caption>'", "Edit LINK '<caption>'"), Save writes
// them. The dialog is the link dialog of the Contents (heading "Link" or "Edit link", button "Set link"), which validates the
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

    // Never behind an open dialog, and never on a page opened for viewing (D-05).
    private bool CanModifyLinks() => !IsReadOnly && !_dialogs.IsOpen;

    private void NotifyLinkCommandsChanged()
    {
        AddLinkCommand.NotifyCanExecuteChanged();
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
