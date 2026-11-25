using System.Text;
using System.Text.RegularExpressions;
using System.Xml;

namespace Todo2026.Core.Contents;

// The whitelist of the stored Contents (STORE-04, T-4-01, T-4-02). The Contents of an ITEM are the XAML of a FlowDocument
// in a string of the database, and that file can be replaced by the USER or by another program. XamlReader instantiates
// any CLR type a document names (a spike created a Button from stored XAML), so every stored string must pass this check
// BEFORE it is parsed. The check is an XML walk: no WPF, no STA thread, no instantiation.
//
// Allowed: a FlowDocument root in the WPF presentation namespace holding only the text elements below, with plain
// attributes. Refused: any other element, property elements (a dot in the name), markup extensions, XAML-language
// attributes and elements, event attributes, namespaces that name CLR types, processing instructions and DTDs.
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

    // Attributes that wire a handler. XamlReader cannot bind one without code-behind, but none belongs in stored text.
    private static readonly HashSet<string> EventAttributes = new(StringComparer.Ordinal)
    {
        "Click", "RequestNavigate", "Loaded", "Unloaded", "Initialized", "MouseDown", "MouseUp", "MouseEnter",
        "MouseLeave", "KeyDown", "KeyUp", "GotFocus", "LostFocus",
    };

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

        if (EventAttributes.Contains(name))
        {
            reason = $"The event attribute '{name}' is not allowed.";
            return false;
        }

        // A markup extension ("{Binding ...}", "{x:Static ...}") runs code when parsed; "{}" is the escape for a literal brace.
        if (value.StartsWith('{') && !value.StartsWith("{}", StringComparison.Ordinal))
        {
            reason = $"The attribute '{name}' holds a markup extension.";
            return false;
        }

        // A colour value is a trust boundary (04-SECURITY R-1, D-15): the XAML parser resolves the profile URI of a
        // "ContextColor <uri> ..." value at parse time, which sent an outbound request and blocked the UI thread for 45 s in the
        // auditor's probe. Only the shapes the editor writes may reach XamlReader.
        if (name is "Foreground" or "Background" && !IsColour(value))
        {
            reason = $"The value of '{name}' on '{element}' is not a colour.";
            return false;
        }

        reason = null;
        return true;
    }

    // #RGB, #ARGB, #RRGGBB, #AARRGGBB (XamlWriter writes #AARRGGBB, even for a named brush), or one colour name. A single word
    // of letters has no space, colon or slash, so it cannot carry a ContextColor URI or an scRGB value (research Pitfall 11).
    private static bool IsColour(string value) => HexColour().IsMatch(value) || ColourName().IsMatch(value);

    [GeneratedRegex("^#(?:[0-9A-Fa-f]{3}|[0-9A-Fa-f]{4}|[0-9A-Fa-f]{6}|[0-9A-Fa-f]{8})$", RegexOptions.CultureInvariant)]
    private static partial Regex HexColour();

    [GeneratedRegex("^[A-Za-z]{1,40}$", RegexOptions.CultureInvariant)]
    private static partial Regex ColourName();
}
