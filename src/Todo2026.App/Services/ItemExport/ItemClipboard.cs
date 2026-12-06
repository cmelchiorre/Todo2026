using System.Runtime.InteropServices;
using System.Text;
using System.Windows;

namespace Todo2026.App.Services.ItemExport;

// Where "Copy item" puts the ITEM. A seam, so the page view model is testable without the real clipboard.
public interface IItemClipboard
{
    // Completes when the clipboard holds the ITEM; throws when it cannot be written (another program holds it open).
    Task CopyAsync(ExportItem item);
}

// The system clipboard: one DataObject with `HTML Format` (what Word and LibreOffice Writer paste) and Unicode text holding the
// Markdown (what a text editor pastes). The receiving program picks the format it prefers.
public sealed class SystemItemClipboard : IItemClipboard
{
    // Right after a copy in another program (Word, LibreOffice, a clipboard manager) that program can keep the clipboard open
    // for a second or more (CLIPBRD_E_CANT_OPEN). The write is retried for about three seconds, waiting between the tries
    // without blocking the window; the continuation runs on the UI thread, where the clipboard must be used.
    private const int Retries = 20;
    private static readonly TimeSpan RetryDelay = TimeSpan.FromMilliseconds(150);

    public async Task CopyAsync(ExportItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        var data = new DataObject();
        data.SetData(DataFormats.Html, ClipboardHtml.Wrap(ItemHtmlWriter.Write(item)));
        data.SetData(DataFormats.UnicodeText, ItemMarkdownWriter.Write(item));

        for (var attempt = 1; ; attempt++)
        {
            try
            {
                Clipboard.SetDataObject(data, true);
                return;
            }
            catch (COMException) when (attempt < Retries)
            {
                await Task.Delay(RetryDelay);
            }
            catch (COMException ex)
            {
                throw new InvalidOperationException($"The clipboard is in use by another program (0x{ex.HResult:X8}).", ex);
            }
        }
    }
}

// The CF_HTML envelope: a header of byte offsets (UTF-8) around the fragment, as Word, Outlook and LibreOffice expect.
public static class ClipboardHtml
{
    private const string Prefix =
        "<html>\r\n<head>\r\n<meta http-equiv=\"Content-Type\" content=\"text/html; charset=utf-8\">\r\n</head>\r\n<body>\r\n<!--StartFragment-->";

    private const string Suffix = "<!--EndFragment-->\r\n</body>\r\n</html>";

    public static string Wrap(string fragment)
    {
        ArgumentNullException.ThrowIfNull(fragment);
        var header = Header(0, 0, 0, 0);
        var startHtml = Encoding.UTF8.GetByteCount(header);
        var startFragment = startHtml + Encoding.UTF8.GetByteCount(Prefix);
        var endFragment = startFragment + Encoding.UTF8.GetByteCount(fragment);
        var endHtml = endFragment + Encoding.UTF8.GetByteCount(Suffix);
        return Header(startHtml, endHtml, startFragment, endFragment) + Prefix + fragment + Suffix;
    }

    // Fixed-width numbers, so the header has the same length whatever the offsets are.
    private static string Header(int startHtml, int endHtml, int startFragment, int endFragment) =>
        $"Version:0.9\r\nStartHTML:{startHtml:D10}\r\nEndHTML:{endHtml:D10}\r\nStartFragment:{startFragment:D10}\r\nEndFragment:{endFragment:D10}\r\n";
}
