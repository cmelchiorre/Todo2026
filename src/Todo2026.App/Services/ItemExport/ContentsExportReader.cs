using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;

namespace Todo2026.App.Services.ItemExport;

// The stored Contents (FlowDocument XAML) reduced to the export model: paragraphs, nested lists, runs with bold / italic /
// underline / text color / background color, line breaks and embedded links. Only formatting written on an element itself is read
// (ReadLocalValue), never an inherited default, and it is carried down to the runs by hand, so a Bold span formats every run in it.
public static class ContentsExportReader
{
    private readonly record struct Look(bool Bold, bool Italic, bool Underline, string? Color, string? Background);

    // hrefOf turns the stored target of an embedded link into an address, or null when it has none.
    public static IReadOnlyList<ExportBlock> Read(string xaml, Func<string, string?> hrefOf)
    {
        ArgumentNullException.ThrowIfNull(xaml);
        ArgumentNullException.ThrowIfNull(hrefOf);
        if (xaml.Length == 0)
        {
            return [];
        }

        // A document that cannot be shown is exported like the editor shows it: as its plain text.
        ContentsCodec.TryLoad(xaml, out var document);
        return ReadBlocks(document.Blocks, hrefOf);
    }

    private static List<ExportBlock> ReadBlocks(BlockCollection blocks, Func<string, string?> hrefOf)
    {
        var result = new List<ExportBlock>();
        foreach (var block in blocks)
        {
            switch (block)
            {
                case Paragraph paragraph:
                    result.Add(new ExportParagraph(ReadInlines(paragraph.Inlines, Apply(default, paragraph), hrefOf)));
                    break;
                case List list:
                    AddList(result, new ExportList(
                        ContentsLists.KindOf(list) == ContentsListKind.Numbered,
                        list.StartIndex,
                        list.MarkerStyle,
                        list.ListItems.Select(item => new ExportListItem(ReadBlocks(item.Blocks, hrefOf))).ToList()));
                    break;
                case Section section:
                    result.AddRange(ReadBlocks(section.Blocks, hrefOf));
                    break;
                default:
                    var text = new TextRange(block.ContentStart, block.ContentEnd).Text.Trim();
                    if (text.Length > 0)
                    {
                        result.Add(new ExportParagraph([new ExportText(text)]));
                    }

                    break;
            }
        }

        return result;
    }

    // The editor stores a list line made on its own as a List of one item, so a run of bulleted lines is often a run of Lists. One
    // list is what the USER sees, so a List that directly follows another of the same kind and marker joins it. A numbered List
    // joins only when its StartIndex continues the count (a split numbered part keeps counting from where it was).
    private static void AddList(List<ExportBlock> blocks, ExportList next)
    {
        if (blocks.Count > 0 && blocks[^1] is ExportList previous
            && previous.Numbered == next.Numbered
            && previous.Marker == next.Marker
            && (!next.Numbered || next.StartIndex == previous.StartIndex + previous.Items.Count))
        {
            blocks[^1] = previous with { Items = previous.Items.Concat(next.Items).ToList() };
        }
        else
        {
            blocks.Add(next);
        }
    }

    private static List<ExportInline> ReadInlines(InlineCollection inlines, Look look, Func<string, string?> hrefOf)
    {
        var result = new List<ExportInline>();
        foreach (var inline in inlines)
        {
            switch (inline)
            {
                case Run run:
                    AddText(result, run.Text, Apply(look, run));
                    break;
                case LineBreak:
                    result.Add(new ExportLineBreak());
                    break;
                case Hyperlink link:
                    result.Add(new ExportEmbeddedLink(
                        Coalesce(ReadInlines(link.Inlines, Apply(look, link), hrefOf)),
                        hrefOf(ContentsLinks.TargetOf(link))));
                    break;
                case Span span:
                    result.AddRange(ReadInlines(span.Inlines, Apply(look, span), hrefOf));
                    break;
            }
        }

        return Coalesce(result);
    }

    // A newline inside a run is a line break; text and breaks keep the look of the run.
    private static void AddText(List<ExportInline> into, string text, Look look)
    {
        var parts = text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
        for (var i = 0; i < parts.Length; i++)
        {
            if (i > 0)
            {
                into.Add(new ExportLineBreak());
            }

            if (parts[i].Length > 0)
            {
                into.Add(new ExportText(parts[i], look.Bold, look.Italic, look.Underline, look.Color, look.Background));
            }
        }
    }

    // Neighbouring texts of the same look become one, so a writer never produces "**a****b**".
    private static List<ExportInline> Coalesce(List<ExportInline> inlines)
    {
        var result = new List<ExportInline>();
        foreach (var inline in inlines)
        {
            if (inline is ExportText current && result.Count > 0 && result[^1] is ExportText previous
                && (previous with { Text = "" }) == (current with { Text = "" }))
            {
                result[^1] = previous with { Text = previous.Text + current.Text };
            }
            else
            {
                result.Add(inline);
            }
        }

        return result;
    }

    private static Look Apply(Look look, TextElement element)
    {
        if (element is Bold || element.ReadLocalValue(TextElement.FontWeightProperty) is FontWeight weight && weight >= FontWeights.SemiBold)
        {
            look = look with { Bold = true };
        }

        if (element is Italic
            || element.ReadLocalValue(TextElement.FontStyleProperty) is FontStyle style && (style == FontStyles.Italic || style == FontStyles.Oblique))
        {
            look = look with { Italic = true };
        }

        if (element is Underline
            || element.ReadLocalValue(Inline.TextDecorationsProperty) is TextDecorationCollection decorations
            && decorations.Any(decoration => decoration.Location == TextDecorationLocation.Underline))
        {
            look = look with { Underline = true };
        }

        if (ColorOf(element.ReadLocalValue(TextElement.ForegroundProperty)) is { } color)
        {
            look = look with { Color = color };
        }

        if (ColorOf(element.ReadLocalValue(TextElement.BackgroundProperty)) is { } background)
        {
            look = look with { Background = background };
        }

        return look;
    }

    private static string? ColorOf(object value) =>
        value is SolidColorBrush { Color.A: > 0 } brush ? $"#{brush.Color.R:X2}{brush.Color.G:X2}{brush.Color.B:X2}" : null;
}
