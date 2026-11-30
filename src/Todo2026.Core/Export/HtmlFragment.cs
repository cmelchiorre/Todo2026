using System.Text;
using Todo2026.Core.Contents;

namespace Todo2026.Core.Export;

// The "html" of the JSON export (D-18, architectural-decisions 1.4): a minimal, well-nested HTML fragment of the walked Contents.
// Blocks: <p> per paragraph, <br> per line break. Inline: <b>, <i>, <u>, <span style="color:…;background-color:…"> (only the set
// properties) and <a href="…">caption</a>, link targets verbatim. Every text and attribute value is escaped (& < > ").
public static class HtmlFragment
{
    public static string From(ContentsDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        var html = new StringBuilder();
        foreach (var block in document.Blocks)
        {
            html.Append("<p>");
            AppendRuns(html, block.Runs);
            html.Append("</p>");
        }

        return html.ToString();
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
