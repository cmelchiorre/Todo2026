using System.IO;
using Todo2026.App.Services.Drops;
using Todo2026.App.ViewModels.Dialogs;
using Todo2026.Core.Links;

namespace Todo2026.App.ViewModels;

// A drop on the Links control of the ITEM PAGE (Add LINK to ITEM (Drag and Drop); ITEM-12, INTEG-02, D-08, D-09, D-10). One file,
// folder or web address opens the link dialog with the Target read-only and the Caption pre-filled; Confirm adds the LINK at the end
// of the draft as the same step as the manual add ("Add LINK '<caption>'"), Cancel adds nothing. The view (LinksView) only routes
// the drag events here.
public sealed partial class ItemPageViewModel
{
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

        var read = DropReader.Read(data);
        if (read is not DropResult.LocalItem item)
        {
            return;
        }

        var target = item.FullPath;
        var caption = LocalCaption(target);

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

    // The Caption of a dropped file or folder is its name as the file system spells it, extension included; a drive root has no
    // name and keeps its path (C:\).
    private static string LocalCaption(string fullPath)
    {
        var name = Path.GetFileName(fullPath.TrimEnd('\\', '/'));
        return name.Length > 0 ? name : fullPath;
    }
}
