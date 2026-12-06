using System.Net;
using System.Text;
using System.Windows;

namespace Todo2026.App.Services.ItemExport;

// The HTML fragment of "Copy item" (ui-ux-specs 2.4): what Word, LibreOffice Writer, Outlook and the like take when the clipboard
// holds `HTML Format`. The Title is an <h2> (Heading 2 in Word), the Links a <h3> with a real list, and every address an <a href>.
// Contents paragraphs carry margin:0 because a Contents line is a line, not a spaced paragraph.
public static class ItemHtmlWriter
{
    // Both margins spelled out with a unit: LibreOffice Writer ignores the `margin:0` shorthand and leaves its 0.25 cm below.
    private const string ContentsParagraphOpen = "<p style=\"margin-top:0cm;margin-bottom:0cm\">";

    public static string Write(ExportItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        var html = new StringBuilder();

        if (!string.IsNullOrWhiteSpace(item.Title))
        {
            html.Append("<h2>").Append(Text(item.Title)).Append("</h2>\r\n");
        }

        if (!string.IsNullOrWhiteSpace(item.Description))
        {
            html.Append("<p><i>").Append(Text(item.Description)).Append("</i></p>\r\n");
        }

        if (item.Tags.Count > 0)
        {
            html.Append("<p>").Append(string.Join(" ", item.Tags.Select(tag => Text("#" + tag)))).Append("</p>\r\n");
        }

        WriteBlocks(html, item.Contents);

        if (item.Links.Count > 0)
        {
            html.Append("<h3>Links</h3>\r\n<ul>\r\n");
            foreach (var link in item.Links)
            {
                html.Append("<li>").Append(Anchor(link.Href, Text(link.Caption))).Append("</li>\r\n");
            }

            html.Append("</ul>\r\n");
        }

        return html.ToString();
    }

    private static void WriteBlocks(StringBuilder html, IReadOnlyList<ExportBlock> blocks)
    {
        foreach (var block in blocks)
        {
            switch (block)
            {
                case ExportParagraph paragraph:
                    html.Append(ContentsParagraphOpen).Append(Paragraph(paragraph)).Append("</p>\r\n");
                    break;
                case ExportList list:
                    WriteList(html, list);
                    break;
            }
        }
    }

    private static string Paragraph(ExportParagraph paragraph) => paragraph.IsEmpty ? "&nbsp;" : Inlines(paragraph.Inlines);

    private static void WriteList(StringBuilder html, ExportList list)
    {
        if (list.Numbered)
        {
            html.Append("<ol type=\"").Append(OrderedType(list.Marker)).Append('"');
            if (list.StartIndex > 1)
            {
                html.Append(" start=\"").Append(list.StartIndex).Append('"');
            }

            html.Append(">\r\n");
        }
        else
        {
            // No bullet type on purpose: Word and Writer then draw their own bullet of each level, at their own size. Naming
            // `disc` made both draw a large black dot.
            html.Append("<ul>\r\n");
        }

        foreach (var item in list.Items)
        {
            html.Append("<li>");
            var first = true;
            foreach (var block in item.Blocks)
            {
                if (block is ExportParagraph paragraph)
                {
                    // The first line of an item is the item itself; any further paragraph of it is a block.
                    html.Append(first ? Paragraph(paragraph) : ContentsParagraphOpen + Paragraph(paragraph) + "</p>");
                }
                else
                {
                    WriteBlocks(html, [block]);
                }

                first = false;
            }

            html.Append("</li>\r\n");
        }

        html.Append(list.Numbered ? "</ol>\r\n" : "</ul>\r\n");
    }

    private static string OrderedType(TextMarkerStyle marker) => marker switch
    {
        TextMarkerStyle.LowerLatin => "a",
        TextMarkerStyle.UpperLatin => "A",
        TextMarkerStyle.LowerRoman => "i",
        TextMarkerStyle.UpperRoman => "I",
        _ => "1",
    };

    private static string Inlines(IReadOnlyList<ExportInline> inlines)
    {
        var html = new StringBuilder();
        foreach (var inline in inlines)
        {
            switch (inline)
            {
                case ExportText text:
                    html.Append(Run(text));
                    break;
                case ExportLineBreak:
                    html.Append("<br>");
                    break;
                case ExportEmbeddedLink link:
                    html.Append(Anchor(link.Href, Inlines(link.Content)));
                    break;
            }
        }

        return html.ToString();
    }

    private static string Run(ExportText text)
    {
        var html = Text(text.Text);
        var style = new StringBuilder();
        if (text.Color is not null)
        {
            style.Append("color:").Append(text.Color).Append(';');
        }

        if (text.Background is not null)
        {
            style.Append("background-color:").Append(text.Background).Append(';');
        }

        if (style.Length > 0)
        {
            html = $"<span style=\"{style}\">{html}</span>";
        }

        if (text.Underline)
        {
            html = $"<u>{html}</u>";
        }

        if (text.Italic)
        {
            html = $"<i>{html}</i>";
        }

        return text.Bold ? $"<b>{html}</b>" : html;
    }

    private static string Anchor(string? href, string content) =>
        href is null ? content : $"<a href=\"{WebUtility.HtmlEncode(href)}\">{content}</a>";

    // Encoded text; a run of spaces keeps its width and a newline is a line break.
    private static string Text(string text) =>
        WebUtility.HtmlEncode(text)
            .Replace("  ", " &nbsp;")
            .Replace("\r\n", "\n")
            .Replace("\r", "\n")
            .Replace("\n", "<br>");
}
