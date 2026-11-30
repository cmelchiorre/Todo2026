using System.Text;
using Todo2026.Core.Contents;

namespace Todo2026.Core.Export;

// The "html" of the JSON export (D-18, architectural-decisions 1.4): a minimal, well-nested HTML fragment of the walked Contents.
// Blocks: <p> per paragraph, <br> per line break, <ol> (numbered marker) or <ul> (bullet) per list level with one <li> per list
// item, a nested list inside the <li> of its parent item, a continuation paragraph of an item after a <br> in the same <li>.
// Inline: <b>, <i>, <u>, <span style="color:…;background-color:…"> (only the set properties) and <a href="…">caption</a>, link
// targets verbatim. Every text and attribute value is escaped (& < > "); colours reach the style already normalized to #RRGGBB.
public static class HtmlFragment
{
    public static string From(ContentsDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        var html = new StringBuilder();
        var lists = new List<OpenList>();
        foreach (var block in document.Blocks)
        {
            if (block.Kind == ContentsBlockKind.ListItem)
            {
                AppendListItem(html, lists, block);
            }
            else
            {
                CloseLists(html, lists, 0);
                html.Append("<p>");
                AppendRuns(html, block.Runs);
                html.Append("</p>");
            }
        }

        CloseLists(html, lists, 0);
        return html.ToString();
    }

    // One open list level: <ol> or <ul>, and whether its last <li> is still open (a nested list or a continuation may follow).
    private sealed class OpenList(bool numbered)
    {
        public bool Numbered { get; } = numbered;

        public bool ItemOpen { get; set; }
    }

    private static void AppendListItem(StringBuilder html, List<OpenList> lists, ContentsBlock block)
    {
        var level = Math.Max(1, block.ListLevel);
        CloseLists(html, lists, level);

        // A continuation paragraph of the open item: same <li>, after a line break.
        if (block.Marker is null && lists.Count == level)
        {
            var current = lists[^1];
            html.Append(current.ItemOpen ? "<br>" : "<li>");
            current.ItemOpen = true;
            AppendRuns(html, block.Runs);
            return;
        }

        var numbered = block.Marker?.EndsWith('.') == true;
        if (lists.Count == level)
        {
            var current = lists[^1];
            if (current.ItemOpen)
            {
                html.Append("</li>");
                current.ItemOpen = false;
            }

            if (current.Numbered != numbered)
            {
                html.Append(current.Numbered ? "</ol>" : "</ul>");
                lists.RemoveAt(lists.Count - 1);
            }
        }

        while (lists.Count < level)
        {
            // A nested list sits inside the <li> of its parent item.
            if (lists.Count > 0 && !lists[^1].ItemOpen)
            {
                html.Append("<li>");
                lists[^1].ItemOpen = true;
            }

            html.Append(numbered ? "<ol>" : "<ul>");
            lists.Add(new(numbered));
        }

        html.Append("<li>");
        lists[^1].ItemOpen = true;
        AppendRuns(html, block.Runs);
    }

    private static void CloseLists(StringBuilder html, List<OpenList> lists, int level)
    {
        while (lists.Count > level)
        {
            var list = lists[^1];
            if (list.ItemOpen)
            {
                html.Append("</li>");
            }

            html.Append(list.Numbered ? "</ol>" : "</ul>");
            lists.RemoveAt(lists.Count - 1);
        }
    }

    // Consecutive runs of the same link share one <a>; inside it every run is wrapped on its own, so a format boundary always
    // closes the inner elements first and the output stays well-nested.
    private static void AppendRuns(StringBuilder html, IReadOnlyList<ContentsRun> runs)
    {
        string? openLink = null;
        foreach (var run in runs)
        {
            if (run.LinkTarget != openLink)
            {
                if (openLink is not null)
                {
                    html.Append("</a>");
                }

                if (run.LinkTarget is not null)
                {
                    html.Append("<a href=\"").Append(Escape(run.LinkTarget)).Append("\">");
                }

                openLink = run.LinkTarget;
            }

            if (run.IsLineBreak)
            {
                html.Append("<br>");
            }
            else if (run.Text.Length > 0)
            {
                AppendRun(html, run);
            }
        }

        if (openLink is not null)
        {
            html.Append("</a>");
        }
    }

    private static void AppendRun(StringBuilder html, ContentsRun run)
    {
        var style = Style(run);
        if (run.Bold)
        {
            html.Append("<b>");
        }

        if (run.Italic)
        {
            html.Append("<i>");
        }

        if (run.Underline)
        {
            html.Append("<u>");
        }

        if (style is not null)
        {
            html.Append("<span style=\"").Append(Escape(style)).Append("\">");
        }

        html.Append(Escape(run.Text));

        if (style is not null)
        {
            html.Append("</span>");
        }

        if (run.Underline)
        {
            html.Append("</u>");
        }

        if (run.Italic)
        {
            html.Append("</i>");
        }

        if (run.Bold)
        {
            html.Append("</b>");
        }
    }

    private static string? Style(ContentsRun run) => (run.Foreground, run.Background) switch
    {
        (null, null) => null,
        ({ } color, null) => "color:" + color,
        (null, { } background) => "background-color:" + background,
        ({ } color, { } background) => "color:" + color + ";background-color:" + background,
    };

    // & < > " only: non-ASCII text stays literal (System.Net.WebUtility.HtmlEncode would turn "è" into "&#232;").
    private static string Escape(string value)
    {
        if (value.AsSpan().IndexOfAny("&<>\"") < 0)
        {
            return value;
        }

        var escaped = new StringBuilder(value.Length + 16);
        foreach (var c in value)
        {
            escaped.Append(c switch
            {
                '&' => "&amp;",
                '<' => "&lt;",
                '>' => "&gt;",
                '"' => "&quot;",
                _ => null,
            } ?? c.ToString());
        }

        return escaped.ToString();
    }
}
