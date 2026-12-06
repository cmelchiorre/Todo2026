using Todo2026.App.Services.ItemExport;

namespace Todo2026.App.ViewModels;

// Copy item (EditItem.CopyItem, Ctrl+Shift+C; ui-ux-specs 2.4): the ITEM as the page shows it, unsaved edits included, goes to the
// clipboard as HTML and as Markdown. Nothing of the draft, the history or the baseline changes, so it works on a viewed page too.
public sealed partial class ItemPageViewModel
{
    private const string CopyFailedTitle = "The item could not be copied";
    private static readonly TimeSpan CopiedNoticeLifetime = TimeSpan.FromSeconds(2.5);

    private readonly IItemClipboard _clipboard;

    // The key does not wait: the clipboard write may retry for a few seconds while another program lets go of it. Every failure
    // ends in a notice inside CopyItemAsync, so nothing is left unobserved.
    public void CopyItem() => _ = CopyItemAsync();

    private async Task CopyItemAsync()
    {
        if (_dialogs.IsOpen)
        {
            return;
        }

        try
        {
            // Typing in the Contents editor is not in the draft until the debounce: read the editor itself, without syncing
            // (a sync would change the draft and the history, which a copy must not).
            var contents = ContentsDirty && _contentsEditor is { } editor ? editor.Serialize() : Draft.Contents;
            var item = new ExportItem(
                Draft.Title,
                Draft.Description,
                Draft.Tags.Names,
                ContentsExportReader.Read(contents, ExportHrefOf),
                Draft.Links.Items.Select(link => new ExportLink(link.Caption, ExportHrefOf(link.Target))).ToList());
            await _clipboard.CopyAsync(item);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            _notifications.ShowError(CopyFailedTitle, DescribeCopyFailure(ex) + " Your data is unchanged.");
            return;
        }

        _notifications.ShowTransientInfo("Item copied", "The title, description, TAGs, Contents and Links are on the clipboard.", CopiedNoticeLifetime);
    }

    private string? ExportHrefOf(string target) => ExportHref.Of(target, _files.Resolve);

    private static string DescribeCopyFailure(Exception ex)
    {
        var cause = ex.Message.Trim();
        if (cause.Length == 0)
        {
            return "The clipboard could not be written.";
        }

        return cause[^1] is '.' or '!' or '?' ? cause : cause + ".";
    }
}
