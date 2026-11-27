using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using Todo2026.Core.Links;

namespace Todo2026.Core.Contents;

// The whitelist of the stored Contents (STORE-04, T-4-01, T-4-02). The Contents of an ITEM are the XAML of a FlowDocument
// in a string of the database, and that file can be replaced by the USER or by another program. XamlReader instantiates
// any CLR type a document names (a spike created a Button from stored XAML), so every stored string must pass this check
// BEFORE it is parsed. The check is an XML walk: no WPF, no STA thread, no instantiation.
//
// Two allowlists, both closed (D-15):
// - The element allowlist: a FlowDocument root in the WPF presentation namespace holding only the text elements of
//   AllowedElements, plus the one property element the editor writes (<Run.TextDecorations> with TextDecoration children).
// - The per-element attribute value allowlist (AllowedAttributes): for each element, the attributes the editor itself writes
//   and, for each attribute, the shape its attribute value must have (colours as #RGB, #ARGB, #RRGGBB, #AARRGGBB or one
//   colour name; closed lists for weights, styles, alignments, list markers and decoration locations; plain numbers for sizes
//   and paddings; a Hyperlink carries only NavigateUri). Every other attribute is refused, whatever its value.
// Why values matter (04-SECURITY R-1): the XAML parser runs type converters on attribute values, and a stored
// Foreground="ContextColor http://..." made it send an outbound request and hang the UI thread at parse time; FontFamily URIs,
// UNC paths and Hyperlink Command/TargetName are the same class. Also refused: markup extensions, XAML-language attributes and
// elements, namespaces that name CLR types, processing instructions and DTDs. The list is driven by what the editor writes
// (ContentsCorpus, research Pitfall 11): a document the editor wrote is never refused.
public static partial class ContentsXaml
{
    private const string PresentationNamespace = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";
    private const string XamlLanguageNamespace = "http://schemas.microsoft.com/winfx/2006/xaml";
    private const string XmlnsNamespace = "http://www.w3.org/2000/xmlns/";
    private const string XmlNamespace = "http://www.w3.org/XML/1998/namespace";

    // A document nested deeper than this is refused: XamlReader recurses, and no editor command nests this far.
    private const int MaxDepth = 64;

    private static readonly HashSet<string> AllowedElements = new(StringComparer.Ordinal)
    {
        "FlowDocument", "Section", "Paragraph", "Run", "Span", "Bold", "Italic", "Underline",
        "Hyperlink", "LineBreak", "List", "ListItem",
    };

    // XamlWriter writes the underline of Ctrl+U and of the toolbar as <Run.TextDecorations><TextDecoration Location="Underline" />
    // </Run.TextDecorations> (a TextDecorations property on an inline). Those inlines may carry it; nothing else is a property element.
    private const string TextDecorationsSuffix = ".TextDecorations";
    private const string TextDecorationElement = "TextDecoration";

    private static readonly HashSet<string> TextDecorationOwners = new(StringComparer.Ordinal)
    {
        "Run", "Span", "Bold", "Italic", "Underline", "Hyperlink",
    };

    // "Run.TextDecorations" whose parent element is that very Run, and nothing else.
    private static bool IsTextDecorationsOf(string name, string? parent) =>
        name.EndsWith(TextDecorationsSuffix, StringComparison.Ordinal)
        && name[..^TextDecorationsSuffix.Length] is var owner
        && TextDecorationOwners.Contains(owner)
        && parent == owner;

    // A NavigateUri longer than this is refused; the open-time check of the target (plan 05-04) is authoritative for its meaning.
    // The link dialog refuses a longer target with the same limit (WR-06), so the USER cannot insert a link Save would refuse.
    private const int MaxNavigateUriLength = LinkRules.MaxTargetLength;

    // The per-element attribute value allowlist (D-15): element name -> attribute name -> the check of its value. It is built from
    // what XamlWriter writes for the editor's toolbar, its standard shortcuts (Ctrl+B/I/U) and the RichTextBox shortcuts the
    // editor leaves enabled (lists, alignment, font size, sub/superscript), and from the FlowDocument a RichTextBox hosts
    // (AllowDrop, PagePadding). Attributes in the xml: namespace (xml:space, xml:lang) are checked in CheckXmlAttribute.
    // Event attributes (Click, RequestNavigate, ...), Command, CommandParameter, CommandTarget, TargetName, ToolTip, Cursor,
    // FontFamily, Style, Name, Tag, Margin, TextIndent are refused by construction: no entry names them.
    private static readonly Dictionary<string, Dictionary<string, Func<string, bool>>> AllowedAttributes = BuildAllowedAttributes();

    private static Dictionary<string, Dictionary<string, Func<string, bool>>> BuildAllowedAttributes()
    {
        // Character formatting: the toolbar colours, Ctrl+B / Ctrl+I, Ctrl+] / Ctrl+[ (FontSize), Ctrl+= / Ctrl+Shift+= (Variants).
        Dictionary<string, Func<string, bool>> Formatting() => new(StringComparer.Ordinal)
        {
            ["Foreground"] = IsColour,
            ["Background"] = IsColour,
            ["FontWeight"] = IsFontWeight,
            ["FontStyle"] = value => IsOneOf(value, "Normal", "Italic", "Oblique"),
            ["FontSize"] = IsFontSize,
            ["Typography.Variants"] = value => IsOneOf(value, "Normal", "Superscript", "Subscript", "Ordinal", "Inferior", "Ruby"),
        };

        // A block: character formatting plus the paragraph alignment of Ctrl+L / Ctrl+E / Ctrl+R / Ctrl+J.
        Dictionary<string, Func<string, bool>> Block()
        {
            var block = Formatting();
            block["TextAlignment"] = value => IsOneOf(value, "Left", "Right", "Center", "Justify");
            return block;
        }

        var table = new Dictionary<string, Dictionary<string, Func<string, bool>>>(StringComparer.Ordinal);

        var root = Formatting();
        root["AllowDrop"] = value => IsOneOf(value, "True", "False");
        root["PagePadding"] = IsThickness;
        root["NumberSubstitution.CultureSource"] = value => IsOneOf(value, "Text", "User", "Override");
        table["FlowDocument"] = root;

        foreach (var inline in new[] { "Span", "Bold", "Italic", "Underline", "LineBreak" })
        {
            table[inline] = Formatting();
        }

        // Run Text="..." is the attribute form of a Run's text: plain text, never converted (the brace rule still applies).
        var run = Formatting();
        run["Text"] = static _ => true;
        table["Run"] = run;

        // A Hyperlink carries its target and character formatting, and nothing that changes what a click does.
        var hyperlink = Formatting();
        hyperlink["NavigateUri"] = static value => value.Length <= MaxNavigateUriLength && !value.StartsWith('{');
        table["Hyperlink"] = hyperlink;

        table["Paragraph"] = Block();
        table["Section"] = Block();
        table["ListItem"] = Block();

        // Ctrl+Shift+L / Ctrl+Shift+N write MarkerStyle; StartIndex is the List's own numbering start.
        var list = Block();
        list["MarkerStyle"] = value => IsOneOf(
            value, "None", "Disc", "Circle", "Square", "Box", "LowerRoman", "UpperRoman", "LowerLatin", "UpperLatin", "Decimal");
        list["StartIndex"] = static value =>
            WholeNumber().IsMatch(value)
            && int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var index)
            && index >= 1;
        table["List"] = list;

        table[TextDecorationElement] = new(StringComparer.Ordinal)
        {
            ["Location"] = value => IsOneOf(value, "Underline", "Strikethrough", "OverLine", "Baseline"),
        };

        return table;
    }

    // The searchable plain text of the stored Contents (STORE-04, D-OPEN-1). Stored XAML is XML, so the text comes from an
    // XmlReader walk and never from a FlowDocument: 0.02 ms per document against 3.2 ms for a parse (research spike), and no
    // STA thread is needed, so the BACKLOG filter can call it for every ITEM on every keystroke. A Hyperlink subtree is skipped
    // whole (its caption and its target are not searchable, architectural-decisions 1.4). Paragraphs, line breaks and list items
    // are separated by a space and runs of white space collapse to one. It never throws: a document that is not well-formed
    // (or carries a DTD) gives "", so one damaged ITEM cannot break the filter (T-4-29).
    public static string ToPlainText(string xaml)
    {
        if (string.IsNullOrEmpty(xaml))
        {
            return "";
        }

        var settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, IgnoreComments = true };
        var text = new StringBuilder();
        try
        {
            using var reader = XmlReader.Create(new StringReader(xaml), settings);
            var skipDepth = -1;
            while (reader.Read())
            {
                switch (reader.NodeType)
                {
                    case XmlNodeType.Element when skipDepth < 0:
                        if (reader.LocalName == "Hyperlink")
                        {
                            // An empty Hyperlink has no end element and nothing to skip.
                            skipDepth = reader.IsEmptyElement ? -1 : reader.Depth;
                        }
                        else if (reader.LocalName is "Paragraph" or "LineBreak" or "ListItem")
                        {
                            text.Append(' ');
                        }

                        break;
                    case XmlNodeType.EndElement when reader.Depth == skipDepth:
                        skipDepth = -1;
                        break;
                    case XmlNodeType.Text or XmlNodeType.SignificantWhitespace or XmlNodeType.Whitespace when skipDepth < 0:
                        text.Append(reader.Value);
                        break;
                }
            }
        }
        catch (XmlException)
        {
            return "";
        }

        return CollapseWhiteSpace(text);
    }

    // The targets of the embedded links of the stored Contents (code review WR-07): every NavigateUri attribute value as written
    // (XML entities decoded), in document order; empty for empty Contents. An XmlReader walk like ToPlainText, so no parse and no
    // STA thread. It is not a whitelist check: a NavigateUri on any element counts, so a document the editor would refuse still
    // reports what it names. Null when the Contents cannot be read (not well-formed, a DTD): the caller must then assume the worst.
    public static IReadOnlyList<string>? LinkTargets(string xaml)
    {
        if (string.IsNullOrWhiteSpace(xaml))
        {
            return [];
        }

        var settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, IgnoreComments = true };
        var targets = new List<string>();
        try
        {
            using var reader = XmlReader.Create(new StringReader(xaml), settings);
            while (reader.Read())
            {
                if (reader.NodeType == XmlNodeType.Element && reader.GetAttribute("NavigateUri") is { } target)
                {
                    targets.Add(target);
                }
            }
        }
        catch (XmlException)
        {
            return null;
        }

        return targets;
    }

    private static string CollapseWhiteSpace(StringBuilder text)
    {
        var result = new StringBuilder(text.Length);
        var pendingSpace = false;
        for (var i = 0; i < text.Length; i++)
        {
            if (char.IsWhiteSpace(text[i]))
            {
                pendingSpace = result.Length > 0;
                continue;
            }

            if (pendingSpace)
            {
                result.Append(' ');
                pendingSpace = false;
            }

            result.Append(text[i]);
        }

        return result.ToString();
    }

    // Throws FormatException with the reason when the stored XAML is not allowed.
    public static void EnsureAllowed(string xaml)
    {
        if (!TryValidate(xaml, out var reason))
        {
            throw new FormatException(reason);
        }
    }

    public static bool TryValidate(string xaml, out string? reason)
    {
        if (string.IsNullOrWhiteSpace(xaml))
        {
            reason = "The Contents are empty.";
            return false;
        }

        // T-4-02: DTDs are prohibited (no entity expansion) and nothing is ever fetched.
        var settings = new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null,
            IgnoreComments = true,
        };

        try
        {
            using var reader = XmlReader.Create(new StringReader(xaml), settings);
            var sawRoot = false;

            // The names of the open elements: the one property element the editor writes is judged by its parent.
            var open = new Stack<string>();
            while (reader.Read())
            {
                switch (reader.NodeType)
                {
                    case XmlNodeType.Element:
                        if (!CheckElement(reader, sawRoot, open.Count > 0 ? open.Peek() : null, out reason))
                        {
                            return false;
                        }

                        sawRoot = true;
                        if (!reader.IsEmptyElement)
                        {
                            open.Push(reader.LocalName);
                        }

                        break;
                    case XmlNodeType.EndElement when open.Count > 0:
                        open.Pop();
                        break;
                    case XmlNodeType.ProcessingInstruction:
                        reason = "A processing instruction is not allowed.";
                        return false;
                }
            }

            reason = sawRoot ? null : "The Contents hold no element.";
            return sawRoot;
        }
        catch (XmlException ex)
        {
            reason = "The Contents are not well-formed XML: " + ex.Message;
            return false;
        }
    }

    private static bool CheckElement(XmlReader reader, bool sawRoot, string? parent, out string? reason)
    {
        var name = reader.LocalName;
        if (!sawRoot && name != "FlowDocument")
        {
            reason = $"The root element must be a FlowDocument, not '{name}'.";
            return false;
        }

        if (reader.NamespaceURI != PresentationNamespace)
        {
            reason = $"The element '{name}' is not in the WPF presentation namespace.";
            return false;
        }

        if (name.Contains('.', StringComparison.Ordinal))
        {
            // The editor's underline is the one property element that is stored: <Run.TextDecorations> holding TextDecoration
            // children, directly inside the inline it belongs to.
            if (!IsTextDecorationsOf(name, parent))
            {
                reason = $"The property element '{name}' is not allowed.";
                return false;
            }
        }
        else if (parent is not null && parent.EndsWith(TextDecorationsSuffix, StringComparison.Ordinal))
        {
            // Nothing but TextDecoration may sit inside the property element.
            if (name != TextDecorationElement)
            {
                reason = $"The element '{name}' is not allowed inside '{parent}'.";
                return false;
            }
        }
        else if (name == TextDecorationElement)
        {
            reason = $"The element '{name}' is only allowed inside a TextDecorations property.";
            return false;
        }
        else if (!AllowedElements.Contains(name))
        {
            reason = $"The element '{name}' is not allowed.";
            return false;
        }

        if (reader.Depth > MaxDepth)
        {
            reason = "The Contents are nested too deeply.";
            return false;
        }

        return CheckAttributes(reader, name, out reason);
    }

    private static bool CheckAttributes(XmlReader reader, string element, out string? reason)
    {
        if (!reader.MoveToFirstAttribute())
        {
            reason = null;
            return true;
        }

        do
        {
            if (!CheckAttribute(reader, element, out reason))
            {
                reader.MoveToElement();
                return false;
            }
        }
        while (reader.MoveToNextAttribute());

        reader.MoveToElement();
        reason = null;
        return true;
    }

    private static bool CheckAttribute(XmlReader reader, string element, out string? reason)
    {
        var name = reader.LocalName;
        var value = reader.Value;

        if (reader.NamespaceURI == XmlnsNamespace)
        {
            // Only the two namespaces of XAML itself may be declared; a clr-namespace declaration is how a type gets named.
            if (value is not (PresentationNamespace or XamlLanguageNamespace))
            {
                reason = $"The namespace declaration '{value}' is not allowed.";
                return false;
            }

            reason = null;
            return true;
        }

        if (reader.NamespaceURI is not ("" or XmlNamespace))
        {
            reason = $"The attribute '{reader.Name}' is not allowed (XAML-language or foreign namespace).";
            return false;
        }

        // A markup extension ("{Binding ...}", "{x:Static ...}") runs code when parsed; "{}" is the escape for a literal brace.
        if (value.StartsWith('{') && !value.StartsWith("{}", StringComparison.Ordinal))
        {
            reason = $"The attribute '{name}' holds a markup extension.";
            return false;
        }

        if (reader.NamespaceURI == XmlNamespace)
        {
            return CheckXmlAttribute(name, value, element, out reason);
        }

        // The per-element attribute value allowlist (D-15). An element without an entry (the TextDecorations property element)
        // takes no attribute at all.
        if (!AllowedAttributes.TryGetValue(element, out var attributes) || !attributes.TryGetValue(name, out var isAllowedValue))
        {
            reason = $"The attribute '{name}' is not allowed on '{element}'.";
            return false;
        }

        if (!isAllowedValue(value))
        {
            // A colour value is a trust boundary (04-SECURITY R-1): the XAML parser resolves the profile URI of a
            // "ContextColor <uri> ..." value at parse time, which sent an outbound request and blocked the UI thread for 45 s in
            // the auditor's probe. Every other value is held to its shape for the same reason: it reaches a type converter.
            reason = name is "Foreground" or "Background"
                ? $"The value of '{name}' on '{element}' is not a colour."
                : $"The value of '{name}' on '{element}' is not allowed.";
            return false;
        }

        reason = null;
        return true;
    }

    // xml:space (XamlWriter writes "preserve" on a Run with leading or trailing spaces) and xml:lang (typing writes the input
    // language on each Run, e.g. "it-it"). Any other xml: attribute (xml:base names a URI) is refused.
    private static bool CheckXmlAttribute(string name, string value, string element, out string? reason)
    {
        var allowed = name switch
        {
            "space" => value is "preserve" or "default",
            "lang" => LanguageTag().IsMatch(value),
            _ => false,
        };

        reason = allowed ? null : $"The value of 'xml:{name}' on '{element}' is not allowed.";
        return allowed;
    }

    private static bool IsOneOf(string value, params string[] names) => names.Contains(value, StringComparer.Ordinal);

    // #RGB, #ARGB, #RRGGBB, #AARRGGBB (XamlWriter writes #AARRGGBB, even for a named brush), or one colour name. A single word
    // of letters has no space, colon or slash, so it cannot carry a ContextColor URI or an scRGB value (research Pitfall 11).
    private static bool IsColour(string value) => HexColour().IsMatch(value) || ColourName().IsMatch(value);

    // A FontWeights name or an OpenType weight from 1 to 999.
    private static bool IsFontWeight(string value) =>
        IsOneOf(
            value,
            "Thin", "ExtraLight", "UltraLight", "Light", "Normal", "Regular", "Medium", "DemiBold", "SemiBold", "Bold", "ExtraBold",
            "UltraBold", "Black", "Heavy", "ExtraBlack", "UltraBlack")
        || (value.Length <= 3 && WholeNumber().IsMatch(value) && int.Parse(value, CultureInfo.InvariantCulture) is >= 1 and <= 999);

    // A plain positive number of device-independent pixels, as XamlWriter writes it ("12.75", "14.083333333333334"); no unit.
    private static bool IsFontSize(string value) =>
        PlainNumber().IsMatch(value)
        && double.TryParse(value, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var size)
        && size is > 0 and <= 35791;

    // One, two or four plain numbers separated by commas (XamlWriter writes "5,0,5,0"), each possibly negative, or "Auto".
    private static bool IsThickness(string value)
    {
        var parts = value.Split(',');
        return parts.Length is 1 or 2 or 4
            && parts.All(part => part == "Auto" || PlainNumber().IsMatch(part.StartsWith('-') ? part[1..] : part));
    }

    // \z, not $: "$" also matches before a final newline, which an attribute can carry as &#10;.
    [GeneratedRegex(@"^#(?:[0-9A-Fa-f]{3}|[0-9A-Fa-f]{4}|[0-9A-Fa-f]{6}|[0-9A-Fa-f]{8})\z", RegexOptions.CultureInvariant)]
    private static partial Regex HexColour();

    [GeneratedRegex(@"^[A-Za-z]{1,40}\z", RegexOptions.CultureInvariant)]
    private static partial Regex ColourName();

    [GeneratedRegex(@"^[0-9]{1,10}\z", RegexOptions.CultureInvariant)]
    private static partial Regex WholeNumber();

    [GeneratedRegex(@"^[0-9]{1,6}(?:\.[0-9]{1,17})?\z", RegexOptions.CultureInvariant)]
    private static partial Regex PlainNumber();

    // A BCP 47 language tag as XmlLanguage takes it ("it-it", "en-US", "zh-Hant-TW"), or "" (no language).
    [GeneratedRegex(@"^(?:[A-Za-z]{1,8}(?:-[A-Za-z0-9]{1,8})*)?\z", RegexOptions.CultureInvariant)]
    private static partial Regex LanguageTag();
}
