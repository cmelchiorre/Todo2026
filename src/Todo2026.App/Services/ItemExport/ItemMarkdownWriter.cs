using System.Text;
using System.Text.RegularExpressions;

namespace Todo2026.App.Services.ItemExport;

// The Markdown of "Copy item" (ui-ux-specs 2.4), written as the plain text of the clipboard: what an editor, a terminal or a chat
// receives. Bold, italic, nested lists and links are kept; color and underline have no Markdown form and are dropped.
public static partial class ItemMarkdownWriter
{
    [GeneratedRegex(@"^(#|-|\+|\d+[.)](\s|$))")]
    private static partial Regex LineStartMarker();

    [GeneratedRegex(@"\s*[\r\n]+\s*")]
    private static partial Regex LineBreaks();

    public static string Write(ExportItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        var parts = new List<string>();

        if (!string.IsNullOrWhiteSpace(item.Title))
        {
            parts.Add("## " + Escape(LineBreaks().Replace(item.Title, " ").Trim()));
        }

        if (!string.IsNullOrWhiteSpace(item.Description))
        {
            var lines = item.Description.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
            parts.Add(string.Join("  \n", lines.Select(line => Wrap(Escape(line), "*"))));
        }

        if (item.Tags.Count > 0)
        {
            parts.Add(string.Join(" ", item.Tags.Select(tag => "#" + Escape(tag))));
        }

        var contents = new List<string>();
        WriteBlocks(contents, item.Contents, "");
        parts.AddRange(contents);

        if (item.Links.Count > 0)
        {
            var links = new StringBuilder("### Links\n\n");
            links.AppendJoin('\n', item.Links.Select(link => "- " + Link(link.Href, Escape(link.Caption))));
            parts.Add(links.ToString());
        }

        return string.Join("\n\n", parts) + "\n";
    }

    // Each paragraph and each list is one part; empty paragraphs only separate and are not written.
    private static void WriteBlocks(List<string> parts, IReadOnlyList<ExportBlock> blocks, string indent)
    {
        foreach (var block in blocks)
        {
            switch (block)
            {
                case ExportParagraph { IsEmpty: false } paragraph:
                    parts.Add(indent + LineStart(Inlines(paragraph.Inlines)).Replace("\n", "\n" + indent));
                    break;
                case ExportList list:
                    var lines = new List<string>();
                    WriteList(lines, list, indent);
                    parts.Add(string.Join('\n', lines));
                    break;
            }
        }
    }

    private static void WriteList(List<string> lines, ExportList list, string indent)
    {
        var number = list.StartIndex;
        foreach (var item in list.Items)
        {
            var marker = list.Numbered ? $"{number++}. " : "- ";
            var childIndent = indent + new string(' ', marker.Length);
            var markerWritten = false;

            foreach (var block in item.Blocks)
            {
                switch (block)
                {
                    case ExportParagraph paragraph when !markerWritten:
                        lines.Add(indent + (paragraph.IsEmpty ? marker.TrimEnd() : marker + LineStart(Inlines(paragraph.Inlines)).Replace("\n", "\n" + childIndent)));
                        markerWritten = true;
                        break;
                    case ExportParagraph { IsEmpty: false } paragraph:
                        lines.Add("");
                        lines.Add(childIndent + Inlines(paragraph.Inlines).Replace("\n", "\n" + childIndent));
                        break;
                    case ExportList nested:
                        if (!markerWritten)
                        {
                            lines.Add(indent + marker.TrimEnd());
                            markerWritten = true;
                        }

                        WriteList(lines, nested, childIndent);
                        break;
                }
            }

            if (!markerWritten)
            {
                lines.Add(indent + marker.TrimEnd());
            }
        }
    }

    private static string Inlines(IReadOnlyList<ExportInline> inlines)
    {
        var markdown = new StringBuilder();
        foreach (var inline in inlines)
        {
            switch (inline)
            {
                case ExportText text:
                    markdown.Append(Run(text));
                    break;
                case ExportLineBreak:
                    markdown.Append("  \n");
                    break;
                case ExportEmbeddedLink link:
                    markdown.Append(Link(link.Href, Inlines(link.Content)));
                    break;
            }
        }

        return markdown.ToString();
    }

    private static string Run(ExportText text) =>
        Wrap(Escape(text.Text), text.Bold && text.Italic ? "***" : text.Bold ? "**" : text.Italic ? "*" : "");

    // The markers go around the words, never around the white space at either end ("** a**" is not bold).
    private static string Wrap(string text, string marker)
    {
        if (marker.Length == 0)
        {
            return text;
        }

        var core = text.Trim();
        if (core.Length == 0)
        {
            return text;
        }

        var start = text.IndexOf(core, StringComparison.Ordinal);
        return text[..start] + marker + core + marker + text[(start + core.Length)..];
    }

    private static string Link(string? href, string content) =>
        href is null || content.Trim().Length == 0 ? content : $"[{content}]({Address(href)})";

    // An address with a space or a parenthesis would end the link early.
    private static string Address(string href) =>
        href.Replace(" ", "%20").Replace("(", "%28").Replace(")", "%29").Replace("<", "%3C").Replace(">", "%3E");

    // A paragraph that begins like a heading, a bullet or a number must not turn into one.
    private static string LineStart(string line) => LineStartMarker().IsMatch(line) ? "\\" + line : line;

    // The characters Markdown reads as formatting. An underscore inside a word (snake_case) is no emphasis and stays as typed.
    private static string Escape(string text)
    {
        var escaped = new StringBuilder(text.Length + 8);
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            var isUnderscoreInWord = c == '_' && i > 0 && i < text.Length - 1
                && char.IsLetterOrDigit(text[i - 1]) && char.IsLetterOrDigit(text[i + 1]);
            if (c is '\\' or '`' or '*' or '[' or ']' or '<' or '>' || (c == '_' && !isUnderscoreInWord))
            {
                escaped.Append('\\');
            }

            escaped.Append(c);
        }

        return escaped.ToString();
    }
}
