using System.Windows.Documents;
using System.Windows.Markup;
using Todo2026.Core.Contents;

namespace Todo2026.App.Services;

// FlowDocument <-> the string stored in Item.Contents (STORE-04): the XAML written by XamlWriter, and "" for an empty editor.
// Never TextRange.Save / TextRange.Load for storage: they bake the control's font, size and a black foreground into the string.
public static class ContentsCodec
{
    // The stored string of the document. An empty editor is "" (the Contents of a new ITEM), so typing a character and deleting
    // it again leaves the draft equal to the persisted ITEM (research Pattern 4). Anything else is the XamlWriter output verbatim.
    public static string Serialize(FlowDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        return IsEmpty(document) ? "" : XamlWriter.Save(document);
    }

    // The document of the stored string. "" is an empty editor. Everything else passes the Core whitelist BEFORE the parse,
    // because XamlReader instantiates any type the XAML names (T-4-01). The stored string is never normalized on load.
    public static FlowDocument Load(string xaml)
    {
        ArgumentNullException.ThrowIfNull(xaml);
        if (xaml.Length == 0)
        {
            return new FlowDocument(new Paragraph());
        }

        ContentsXaml.EnsureAllowed(xaml);
        return XamlReader.Parse(xaml) as FlowDocument
            ?? throw new FormatException("The stored Contents are not a FlowDocument.");
    }

    // No block but one Paragraph, and that Paragraph holds no inline other than Runs without text.
    public static bool IsEmpty(FlowDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        if (document.Blocks.Count == 0)
        {
            return true;
        }

        return document.Blocks.Count == 1
            && document.Blocks.FirstBlock is Paragraph paragraph
            && paragraph.Inlines.All(inline => inline is Run { Text.Length: 0 });
    }
}
