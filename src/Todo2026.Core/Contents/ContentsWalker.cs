using System.Globalization;
using System.Text;
using System.Xml;

namespace Todo2026.Core.Contents;

public enum ContentsBlockKind
{
    Paragraph,
    ListItem,
}

// One stretch of text with one formatting, or a line break (IsLineBreak, Text ""). Colours are "#RRGGBB" or null (no colour);
// LinkTarget is the NavigateUri of the enclosing Hyperlink, verbatim, or null.
public sealed record ContentsRun(
    string Text, bool Bold, bool Italic, bool Underline, string? Foreground, string? Background, string? LinkTarget, bool IsLineBreak);

// A paragraph, or a paragraph of a list item. ListLevel is 0 outside lists and the list nesting depth (1 = outermost) inside one;
// Marker is the bullet ("•") or the number ("3.") of the list item, set on the first block of the item and null on its
// continuation blocks (a second paragraph of the same item).
public sealed record ContentsBlock(ContentsBlockKind Kind, int ListLevel, string? Marker, IReadOnlyList<ContentsRun> Runs);

// The blocks of a stored Contents in document order. WasRefused is true when the allowlist refused the stored string: its blocks
// then carry the text only (no formatting, no link target, no list structure).
public sealed record ContentsDocument(IReadOnlyList<ContentsBlock> Blocks, bool WasRefused);

// The one walker over the stored Contents (D-17, architectural-decisions 1.4): the XAML of the FlowDocument is read as XML, never
// parsed as a FlowDocument and never handed to the XAML parser, so it runs off the UI thread, in Core, and on a hostile document
// without instantiating anything (T-06-03). It feeds the JSON export ("text" and "html") and the DOCX export.
// ContentsXaml.ToPlainText (the BACKLOG filter text) is a separate, unchanged contract (research Pitfall 25).
//
// Formatting is a stack: every element pushes a frame that inherits from its parent and applies its own element meaning (Bold,
// Italic, Underline, Hyperlink) and then its attributes (FontWeight, FontStyle, Foreground, Background), so an inner value
// overrides an outer one, as WPF renders it. A document the allowlist refuses (ContentsXaml.TryValidate) is walked for its text
// only (research Pitfall 17): one plain paragraph per Paragraph, no formatting, no link target; a stored string that is not even
// XML is exported as itself, so no stored text is ever dropped.
public static class ContentsWalker
{
    public const string Bullet = "•";

    public static ContentsDocument Walk(string xaml)
    {
        if (string.IsNullOrWhiteSpace(xaml))
        {
            return new([], false);
        }

        var refused = !ContentsXaml.TryValidate(xaml, out _);
        var walker = new Walker(textOnly: refused);
        try
        {
            walker.Read(xaml);
        }
        catch (XmlException)
        {
            // Only a refused string can be unreadable: TryValidate reads the same XML with the same settings.
            return new([new(ContentsBlockKind.Paragraph, 0, null, [new(xaml, false, false, false, null, null, null, false)])], true);
        }

        return new(walker.Blocks, refused);
    }

    // The plain text of the document (arch 1.4: "plain text, link captions included"): blocks joined by "\n", a line break as "\n".
    // List markers are structure, not text, and are left out.
    public static string ToText(ContentsDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        var text = new StringBuilder();
        for (var i = 0; i < document.Blocks.Count; i++)
        {
            if (i > 0)
            {
                text.Append('\n');
            }

            foreach (var run in document.Blocks[i].Runs)
            {
                text.Append(run.IsLineBreak ? "\n" : run.Text);
            }
        }

        return text.ToString();
    }

    // A stored colour value (#RGB, #ARGB, #RRGGBB, #AARRGGBB or a colour name, the shapes of the allowlist) as "#RRGGBB". True with
    // null for a fully transparent colour (alpha 00, "Transparent"): no colour. False for a value it cannot read (an unknown colour
    // name, research assumption A2: XamlWriter writes #AARRGGBB even for named brushes), which the walk then ignores.
    public static bool TryNormalizeColour(string value, out string? colour)
    {
        ArgumentNullException.ThrowIfNull(value);
        colour = null;
        if (value.StartsWith('#'))
        {
            var hex = value[1..];
            if (!hex.All(char.IsAsciiHexDigit))
            {
                return false;
            }

            (string alpha, string rgb) = hex.Length switch
            {
                3 => ("F", Double(hex)),
                4 => (hex[..1], Double(hex[1..])),
                6 => ("FF", hex),
                8 => (hex[..2], hex[2..]),
                _ => ("", ""),
            };
            if (alpha.Length == 0)
            {
                return false;
            }

            colour = int.Parse(alpha, NumberStyles.HexNumber, CultureInfo.InvariantCulture) == 0 ? null : "#" + rgb.ToUpperInvariant();
            return true;
        }

        if (string.Equals(value, "Transparent", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (NamedColours.TryGetValue(value, out var named))
        {
            colour = named;
            return true;
        }

        return false;

        static string Double(string digits) => string.Concat(digits.Select(d => new string(d, 2)));
    }

    // The colour names a stored document may plausibly carry (the basic HTML colours, WPF values); anything else is dropped.
    private static readonly Dictionary<string, string> NamedColours = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Black"] = "#000000", ["White"] = "#FFFFFF", ["Red"] = "#FF0000", ["Green"] = "#008000", ["Blue"] = "#0000FF",
        ["Yellow"] = "#FFFF00", ["Cyan"] = "#00FFFF", ["Aqua"] = "#00FFFF", ["Magenta"] = "#FF00FF", ["Fuchsia"] = "#FF00FF",
        ["Gray"] = "#808080", ["Grey"] = "#808080", ["Silver"] = "#C0C0C0", ["Maroon"] = "#800000", ["Olive"] = "#808000",
        ["Lime"] = "#00FF00", ["Teal"] = "#008080", ["Navy"] = "#000080", ["Purple"] = "#800080", ["Orange"] = "#FFA500",
    };

    // FontWeight names of 600 and more (research assumption A1: SemiBold and heavier are bold in the export).
    private static readonly HashSet<string> BoldWeights = new(StringComparer.Ordinal)
    {
        "Bold", "SemiBold", "DemiBold", "ExtraBold", "UltraBold", "Black", "Heavy", "ExtraBlack", "UltraBlack",
    };

    private static readonly HashSet<string> NumberedMarkerStyles = new(StringComparer.Ordinal)
    {
        "Decimal", "LowerRoman", "UpperRoman", "LowerLatin", "UpperLatin",
    };

    // The elements whose content is inline: white space between their children is text (a space between two inlines).
    private static readonly HashSet<string> InlineContainers = new(StringComparer.Ordinal)
    {
        "Paragraph", "Run", "Span", "Bold", "Italic", "Underline", "Hyperlink",
    };

    private static readonly HashSet<string> BlockContainers = new(StringComparer.Ordinal)
    {
        "FlowDocument", "Section", "List", "ListItem",
    };

    private const string TextDecorationsSuffix = ".TextDecorations";

    private static bool IsBold(string weight) =>
        BoldWeights.Contains(weight)
        || (int.TryParse(weight, NumberStyles.None, CultureInfo.InvariantCulture, out var number) && number >= 600);

    private readonly record struct Format(bool Bold, bool Italic, bool Underline, string? Foreground, string? Background, string? LinkTarget);

    private readonly record struct Frame(string Name, Format Format);

    private sealed class ListContext(bool numbered, int next)
    {
        public bool Numbered { get; } = numbered;

        public int Next { get; set; } = next;
    }

    private sealed class ItemContext(string marker, int level)
    {
        public string Marker { get; } = marker;

        public int Level { get; } = level;

        public bool Emitted { get; set; }
    }

    private sealed class Walker(bool textOnly)
    {
        private readonly List<ContentsBlock> blocks = [];
        private readonly List<Frame> frames = [];
        private readonly List<ListContext> lists = [];
        private readonly List<ItemContext> items = [];

        private List<ContentsRun>? runs;
        private ContentsBlockKind kind;
        private int level;
        private string? marker;

        public IReadOnlyList<ContentsBlock> Blocks => blocks;

        private Format Current => frames.Count > 0 ? frames[^1].Format : default;

        public void Read(string xaml)
        {
            // The settings of ContentsXaml.ToPlainText and TryValidate: DtdProcessing.Prohibit (no entity expansion), XmlResolver
            // null (nothing is ever fetched).
            var settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, IgnoreComments = true };
            using var reader = XmlReader.Create(new StringReader(xaml), settings);
            while (reader.Read())
            {
                switch (reader.NodeType)
                {
                    case XmlNodeType.Element:
                        StartElement(reader);
                        break;
                    case XmlNodeType.EndElement:
                        EndElement(reader.LocalName);
                        break;
                    case XmlNodeType.Text or XmlNodeType.CDATA or XmlNodeType.SignificantWhitespace:
                        AddText(reader.Value, Current);
                        break;
                    case XmlNodeType.Whitespace when frames.Count > 0 && InlineContainers.Contains(frames[^1].Name):
                        AddText(reader.Value, Current);
                        break;
                }
            }

            FinishBlock();
        }

        private void StartElement(XmlReader reader)
        {
            var name = reader.LocalName;
            var format = textOnly ? default : Apply(Current, name, reader);

            if (!textOnly && name == "TextDecoration" && reader.GetAttribute("Location") == "Underline")
            {
                UnderlineOwner();
            }

            if (name == "Paragraph" || BlockContainers.Contains(name))
            {
                FinishBlock();
            }

            if (!textOnly && name == "List" && !reader.IsEmptyElement)
            {
                var numbered = reader.GetAttribute("MarkerStyle") is { } style && NumberedMarkerStyles.Contains(style);
                var start = int.TryParse(reader.GetAttribute("StartIndex"), NumberStyles.None, CultureInfo.InvariantCulture, out var index)
                    && index >= 1 ? index : 1;
                lists.Add(new(numbered, start));
            }
            else if (!textOnly && name == "ListItem")
            {
                StartItem(reader.IsEmptyElement);
            }

            if (name == "Paragraph")
            {
                StartBlock();
            }

            var runText = name == "Run" ? reader.GetAttribute("Text") : null;
            if (reader.IsEmptyElement)
            {
                if (runText is not null)
                {
                    AddText(runText, format);
                }
                else if (name == "LineBreak")
                {
                    AddLineBreak(format);
                }
                else if (name == "Paragraph")
                {
                    FinishBlock();
                }

                return;
            }

            frames.Add(new(name, format));
            if (runText is not null)
            {
                AddText(runText, format);
            }
        }

        private void EndElement(string name)
        {
            if (frames.Count > 0)
            {
                frames.RemoveAt(frames.Count - 1);
            }

            if (name == "Paragraph" || BlockContainers.Contains(name))
            {
                FinishBlock();
            }

            if (textOnly)
            {
                return;
            }

            if (name == "ListItem" && items.Count > 0)
            {
                var item = items[^1];
                if (!item.Emitted)
                {
                    // An item without a paragraph still counts and still shows its marker.
                    blocks.Add(new(ContentsBlockKind.ListItem, item.Level, item.Marker, []));
                }

                items.RemoveAt(items.Count - 1);
            }
            else if (name == "List" && lists.Count > 0)
            {
                lists.RemoveAt(lists.Count - 1);
            }
        }

        // The element's own meaning first, then its attributes: <Bold FontWeight="Normal"> is not bold.
        private static Format Apply(Format format, string name, XmlReader reader)
        {
            switch (name)
            {
                case "Bold":
                    format = format with { Bold = true };
                    break;
                case "Italic":
                    format = format with { Italic = true };
                    break;
                case "Underline":
                    format = format with { Underline = true };
                    break;
                case "Hyperlink" when reader.GetAttribute("NavigateUri") is { } target:
                    format = format with { LinkTarget = target };
                    break;
            }

            if (reader.GetAttribute("FontWeight") is { } weight)
            {
                format = format with { Bold = IsBold(weight) };
            }

            if (reader.GetAttribute("FontStyle") is { } style)
            {
                format = format with { Italic = style is "Italic" or "Oblique" };
            }

            if (reader.GetAttribute("TextDecorations") is { } decorations && decorations.Contains("Underline", StringComparison.Ordinal))
            {
                format = format with { Underline = true };
            }

            if (reader.GetAttribute("Foreground") is { } foreground && TryNormalizeColour(foreground, out var colour))
            {
                format = format with { Foreground = colour };
            }

            if (reader.GetAttribute("Background") is { } background && TryNormalizeColour(background, out var shade))
            {
                format = format with { Background = shade };
            }

            return format;
        }

        // <Run.TextDecorations><TextDecoration Location="Underline" /></Run.TextDecorations> underlines the Run that owns the
        // property element (the frame under it); the text of the Run follows the property element.
        private void UnderlineOwner()
        {
            if (frames.Count < 2 || !frames[^1].Name.EndsWith(TextDecorationsSuffix, StringComparison.Ordinal))
            {
                return;
            }

            var owner = frames[^2];
            frames[^2] = owner with { Format = owner.Format with { Underline = true } };
        }

        private void StartItem(bool isEmpty)
        {
            var list = lists.Count > 0 ? lists[^1] : null;
            var itemMarker = Bullet;
            if (list is not null)
            {
                var number = list.Next++;
                itemMarker = list.Numbered ? number.ToString(CultureInfo.InvariantCulture) + "." : Bullet;
            }

            var itemLevel = Math.Max(1, lists.Count);
            if (isEmpty)
            {
                blocks.Add(new(ContentsBlockKind.ListItem, itemLevel, itemMarker, []));
                return;
            }

            items.Add(new(itemMarker, itemLevel));
        }

        // A block is a Paragraph, or the paragraph of the innermost open list item (the first one carries the item's marker).
        private void StartBlock()
        {
            FinishBlock();
            if (!textOnly && items.Count > 0)
            {
                var item = items[^1];
                kind = ContentsBlockKind.ListItem;
                level = item.Level;
                marker = item.Emitted ? null : item.Marker;
                item.Emitted = true;
            }
            else
            {
                kind = ContentsBlockKind.Paragraph;
                level = 0;
                marker = null;
            }

            runs = [];
        }

        private void FinishBlock()
        {
            if (runs is null)
            {
                return;
            }

            blocks.Add(new(kind, level, marker, runs));
            runs = null;
        }

        // Text outside any Paragraph (an inline directly in a list item, a refused document) opens an implicit block.
        private void AddText(string text, Format format)
        {
            if (text.Length == 0)
            {
                return;
            }

            if (runs is null)
            {
                StartBlock();
            }

            runs!.Add(new(text, format.Bold, format.Italic, format.Underline, format.Foreground, format.Background, format.LinkTarget, false));
        }

        private void AddLineBreak(Format format)
        {
            if (runs is null)
            {
                StartBlock();
            }

            runs!.Add(new("", false, false, false, null, null, format.LinkTarget, true));
        }
    }
}
