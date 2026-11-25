using Todo2026.Core.Contents;

namespace Todo2026.Tests;

// The whitelist and the plain text of the stored Contents (STORE-04, T-4-01, T-4-29), on hand-written XAML only: no WPF here.
// The documents XamlWriter really writes are in ContentsCodecTests (the corpus).
[TestClass]
public sealed class ContentsXamlTests
{
    private const string P = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";
    private const string X = "http://schemas.microsoft.com/winfx/2006/xaml";

    private static string Doc(string body, string rootAttributes = "") =>
        $"<FlowDocument xmlns=\"{P}\" xmlns:x=\"{X}\" {rootAttributes}>{body}</FlowDocument>";

    // ----- the reject list (T-4-01, T-4-30) -----

    [TestMethod, TestCategory("Unit")]
    [DataRow("a Button element", "<Paragraph><Button Content=\"x\" /></Paragraph>", "")]
    [DataRow("a Button in a BlockUIContainer", "<BlockUIContainer><Button Content=\"x\" /></BlockUIContainer>", "")]
    [DataRow("an InlineUIContainer", "<Paragraph><InlineUIContainer><Button Content=\"x\" /></InlineUIContainer></Paragraph>", "")]
    [DataRow("a clr-namespace element", "<Paragraph><local:Thing /></Paragraph>", "xmlns:local=\"clr-namespace:System.Diagnostics;assembly=System.Diagnostics.Process\"")]
    [DataRow("a clr-namespace declaration alone", "<Paragraph />", "xmlns:local=\"clr-namespace:System.Diagnostics;assembly=System.Diagnostics.Process\"")]
    [DataRow("ObjectDataProvider", "<Paragraph><ObjectDataProvider ObjectType=\"{x:Type local:Process}\" MethodName=\"Start\" /></Paragraph>", "")]
    [DataRow("x:Name on an element", "<Paragraph x:Name=\"p\" />", "")]
    [DataRow("x:Class on the root", "<Paragraph />", "x:Class=\"Evil.Code\"")]
    [DataRow("an {x:Static} value", "<Paragraph Foreground=\"{x:Static SystemColors.ControlBrush}\" />", "")]
    [DataRow("a {Binding} value", "<Paragraph><Run Text=\"{Binding Path=Secret}\" /></Paragraph>", "")]
    [DataRow("a Click attribute", "<Paragraph><Hyperlink Click=\"Go\">x</Hyperlink></Paragraph>", "")]
    [DataRow("a property element", "<Paragraph><Paragraph.Resources /></Paragraph>", "")]
    [DataRow("a property element with a value", "<FlowDocument.Resources><ResourceDictionary /></FlowDocument.Resources>", "")]
    [DataRow("a processing instruction", "<?evil run?><Paragraph />", "")]
    [DataRow("a foreign-namespace element", "<Paragraph><Run xmlns=\"urn:other\" /></Paragraph>", "")]
    // Attribute values (D-15, 04-SECURITY R-1): the parser resolves the profile URI of a ContextColor at parse time, so a stored
    // colour could send a request and hang the UI. Only the colour shapes the editor writes may reach XamlReader.
    [DataRow("ContextColor foreground", "<Paragraph><Run Foreground=\"ContextColor http://example.invalid/p.icc 1,0,0,0\">x</Run></Paragraph>", "")]
    [DataRow("ContextColor background", "<Paragraph><Run Background=\"ContextColor http://example.invalid/p.icc 1,0,0,0\">x</Run></Paragraph>", "")]
    [DataRow("ContextColor on a Hyperlink", "<Paragraph><Hyperlink NavigateUri=\"x\" Foreground=\"ContextColor http://example.invalid/p.icc 1,0,0,0\">x</Hyperlink></Paragraph>", "")]
    [DataRow("two colour words", "<Paragraph><Run Foreground=\"Red Blue\">x</Run></Paragraph>", "")]
    [DataRow("scRGB colour", "<Paragraph><Run Foreground=\"sc#1,0,0,0\">x</Run></Paragraph>", "")]
    [DataRow("bad hex digits", "<Paragraph><Run Foreground=\"#GG0000\">x</Run></Paragraph>", "")]
    [DataRow("hex of length 5", "<Paragraph><Run Foreground=\"#12345\">x</Run></Paragraph>", "")]
    [DataRow("empty colour", "<Paragraph><Run Background=\"\">x</Run></Paragraph>", "")]
    // Every other attribute (D-15): a per-element allowlist; anything the editor does not write is refused by construction.
    [DataRow("http FontFamily", "<Paragraph><Run FontFamily=\"http://example.invalid/f\">x</Run></Paragraph>", "")]
    [DataRow("UNC FontFamily", "<Paragraph><Run FontFamily=\"\\\\server\\share\\f\">x</Run></Paragraph>", "")]
    [DataRow("Hyperlink Command", "<Paragraph><Hyperlink NavigateUri=\"x\" Command=\"ApplicationCommands.Close\">x</Hyperlink></Paragraph>", "")]
    [DataRow("Hyperlink CommandParameter", "<Paragraph><Hyperlink NavigateUri=\"x\" CommandParameter=\"p\">x</Hyperlink></Paragraph>", "")]
    [DataRow("Hyperlink CommandTarget", "<Paragraph><Hyperlink NavigateUri=\"x\" CommandTarget=\"t\">x</Hyperlink></Paragraph>", "")]
    [DataRow("Hyperlink TargetName", "<Paragraph><Hyperlink NavigateUri=\"x\" TargetName=\"_blank\">x</Hyperlink></Paragraph>", "")]
    [DataRow("Hyperlink ToolTip", "<Paragraph><Hyperlink NavigateUri=\"x\" ToolTip=\"Open me\">x</Hyperlink></Paragraph>", "")]
    [DataRow("Hyperlink Cursor", "<Paragraph><Hyperlink NavigateUri=\"x\" Cursor=\"Hand\">x</Hyperlink></Paragraph>", "")]
    [DataRow("unknown Tag attribute", "<Paragraph Tag=\"x\" />", "")]
    [DataRow("Style attribute", "<Paragraph Style=\"x\" />", "")]
    [DataRow("Name attribute", "<Paragraph Name=\"p\" />", "")]
    [DataRow("NavigateUri on a Run", "<Paragraph><Run NavigateUri=\"x\">x</Run></Paragraph>", "")]
    [DataRow("NavigateUri with a leading brace", "<Paragraph><Hyperlink NavigateUri=\"{}{x}\">x</Hyperlink></Paragraph>", "")]
    [DataRow("Margin the editor never writes", "<Paragraph Margin=\"0,0,0,0\" />", "")]
    [DataRow("an unknown FontWeight", "<Paragraph><Run FontWeight=\"Gigantic\">x</Run></Paragraph>", "")]
    [DataRow("a FontWeight of 1000", "<Paragraph><Run FontWeight=\"1000\">x</Run></Paragraph>", "")]
    [DataRow("an unknown FontStyle", "<Paragraph><Run FontStyle=\"Slanted\">x</Run></Paragraph>", "")]
    [DataRow("a FontSize with a unit", "<Paragraph><Run FontSize=\"12pt\">x</Run></Paragraph>", "")]
    [DataRow("an unknown MarkerStyle", "<List MarkerStyle=\"Emoji\"><ListItem><Paragraph>x</Paragraph></ListItem></List>", "")]
    [DataRow("a StartIndex of 0", "<List StartIndex=\"0\"><ListItem><Paragraph>x</Paragraph></ListItem></List>", "")]
    [DataRow("an unknown TextAlignment", "<Paragraph TextAlignment=\"Middle\" />", "")]
    [DataRow("an unknown Location", "<Paragraph><Run><Run.TextDecorations><TextDecoration Location=\"Above\" /></Run.TextDecorations>x</Run></Paragraph>", "")]
    [DataRow("an attribute on the TextDecorations property element", "<Paragraph><Run><Run.TextDecorations Tag=\"x\"><TextDecoration Location=\"Underline\" /></Run.TextDecorations>x</Run></Paragraph>", "")]
    [DataRow("an xml:base attribute", "<Paragraph xml:base=\"http://example.invalid/\" />", "")]
    [DataRow("an xml:lang that is no language tag", "<Paragraph><Run xml:lang=\"it it\">x</Run></Paragraph>", "")]
    [DataRow("an AllowDrop that is not a boolean", "<Paragraph />", "AllowDrop=\"Maybe\"")]
    [DataRow("a PagePadding of five numbers", "<Paragraph />", "PagePadding=\"1,2,3,4,5\"")]
    public void TryValidate_RejectsHostileConstructs_WithAReason(string name, string body, string rootAttributes)
    {
        var xaml = Doc(body, rootAttributes);

        Assert.IsFalse(ContentsXaml.TryValidate(xaml, out var reason), name);
        Assert.IsFalse(string.IsNullOrWhiteSpace(reason), "a rejection carries a reason: " + name);
        Assert.ThrowsExactly<FormatException>(() => ContentsXaml.EnsureAllowed(xaml), name);
    }

    [TestMethod, TestCategory("Unit")]
    [DataRow("Run", "Foreground")]
    [DataRow("Run", "Background")]
    [DataRow("Hyperlink", "Foreground")]
    [DataRow("Paragraph", "Background")]
    public void TryValidate_NamesTheAttributeAndTheElement_OfARefusedColour(string element, string attribute)
    {
        var hostile = $"<{element} {attribute}=\"ContextColor http://example.invalid/p.icc 1,0,0,0\" />";
        var xaml = Doc(element == "Paragraph" ? hostile : $"<Paragraph>{hostile}</Paragraph>");

        Assert.IsFalse(ContentsXaml.TryValidate(xaml, out var reason));
        Assert.AreEqual($"The value of '{attribute}' on '{element}' is not a colour.", reason);
    }

    // Every colour shape the editor (and XamlWriter) writes still passes: XamlWriter writes #AARRGGBB, a hand-edited or older
    // document may hold the shorter hex forms or a colour name (a single word cannot carry a ContextColor URI).
    [TestMethod, TestCategory("Unit")]
    [DataRow("#F00")]
    [DataRow("#8F00")]
    [DataRow("#FF0000")]
    [DataRow("#FFB02020")]
    [DataRow("Red")]
    public void TryValidate_AcceptsEveryColourShapeTheEditorWrites(string colour)
    {
        var xaml = Doc($"<Paragraph><Run Foreground=\"{colour}\" Background=\"{colour}\">c</Run></Paragraph>");

        Assert.IsTrue(ContentsXaml.TryValidate(xaml, out var reason), $"{colour}: {reason}");
    }

    [TestMethod, TestCategory("Unit")]
    [DataRow("Run", "FontFamily", "Arial")]
    [DataRow("Hyperlink", "Command", "ApplicationCommands.Close")]
    [DataRow("Paragraph", "Tag", "x")]
    public void TryValidate_NamesTheAttributeAndTheElement_OfARefusedAttribute(string element, string attribute, string value)
    {
        var refused = $"<{element} {attribute}=\"{value}\" />";
        var xaml = Doc(element == "Paragraph" ? refused : $"<Paragraph>{refused}</Paragraph>");

        Assert.IsFalse(ContentsXaml.TryValidate(xaml, out var reason));
        Assert.AreEqual($"The attribute '{attribute}' is not allowed on '{element}'.", reason);
    }

    [TestMethod, TestCategory("Unit")]
    public void TryValidate_RejectsANavigateUriOver2048Characters_AndAcceptsOneOfExactly2048()
    {
        var limit = "https://example.org/" + new string('a', 2048 - "https://example.org/".Length);
        var over = limit + "a";

        Assert.IsTrue(ContentsXaml.TryValidate(Doc($"<Paragraph><Hyperlink NavigateUri=\"{limit}\">x</Hyperlink></Paragraph>"), out var reason), reason);
        Assert.IsFalse(ContentsXaml.TryValidate(Doc($"<Paragraph><Hyperlink NavigateUri=\"{over}\">x</Hyperlink></Paragraph>"), out reason));
        Assert.AreEqual("The value of 'NavigateUri' on 'Hyperlink' is not allowed.", reason);
    }

    // The open-time check of the target (plan 05-04) is authoritative; the allowlist only keeps the stored shape harmless.
    [TestMethod, TestCategory("Unit")]
    [DataRow("https://example.org/a?b=c#d")]
    [DataRow("C:\\My Docs\\a b.docx")]
    [DataRow("\\\\server\\share\\x y.txt")]
    [DataRow("Files\\2026\\11\\note-1.docx")]
    [DataRow("mailto:someone@example.org")]
    public void TryValidate_AcceptsTheNavigateUriShapesOfAnEmbeddedLink(string target)
    {
        var xaml = Doc($"<Paragraph><Hyperlink NavigateUri=\"{target}\">x</Hyperlink></Paragraph>");

        Assert.IsTrue(ContentsXaml.TryValidate(xaml, out var reason), $"{target}: {reason}");
    }

    // The shape of a document the live editor stored (observed in a real data file, attribute names only): the RichTextBox writes
    // PagePadding and AllowDrop on the FlowDocument, typing writes xml:lang (the input language) and xml:space on each Run, and
    // XamlWriter keeps the x namespace declaration. None of it may be refused (a document the editor wrote is never refused).
    [TestMethod, TestCategory("Unit")]
    public void TryValidate_AcceptsTheShapeOfADocumentTheLiveEditorStored()
    {
        var xaml = Doc(
            "<Paragraph><Run xml:lang=\"it-it\" xml:space=\"preserve\">plain </Run>"
            + "<Run xml:lang=\"it-it\" FontWeight=\"Bold\" FontStyle=\"Italic\" Foreground=\"#FFA3402B\" Background=\"#FFFFDCC8\">rich</Run>"
            + "<Run xml:lang=\"en-us\"><Run.TextDecorations><TextDecoration Location=\"Underline\" /></Run.TextDecorations>under</Run>"
            + "<Hyperlink NavigateUri=\"https://example.org\">link</Hyperlink></Paragraph>",
            "PagePadding=\"5,0,5,0\" AllowDrop=\"True\" NumberSubstitution.CultureSource=\"User\"");

        Assert.IsTrue(ContentsXaml.TryValidate(xaml, out var reason), reason);
    }

    // The RichTextBox shortcuts the editor leaves enabled: Ctrl+Shift+L / Ctrl+Shift+N (lists), Ctrl+E/J/L/R (alignment),
    // Ctrl+] / Ctrl+[ (font size), Ctrl+= / Ctrl+Shift+= (subscript, superscript).
    [TestMethod, TestCategory("Unit")]
    [DataRow("<List MarkerStyle=\"Disc\"><ListItem><Paragraph>x</Paragraph></ListItem></List>")]
    [DataRow("<List MarkerStyle=\"Decimal\" StartIndex=\"3\"><ListItem><Paragraph>x</Paragraph></ListItem></List>")]
    [DataRow("<Paragraph TextAlignment=\"Justify\">x</Paragraph>")]
    [DataRow("<Paragraph><Run FontSize=\"14.083333333333334\" Typography.Variants=\"Superscript\">x</Run></Paragraph>")]
    [DataRow("<Paragraph><Run FontWeight=\"600\">x</Run><Run FontWeight=\"SemiBold\">y</Run></Paragraph>")]
    public void TryValidate_AcceptsTheAttributesOfTheEditorsBuiltInShortcuts(string body)
    {
        Assert.IsTrue(ContentsXaml.TryValidate(Doc(body), out var reason), $"{body}: {reason}");
    }

    [TestMethod, TestCategory("Unit")]
    public void TryValidate_RejectsADoctype_AndNeverExpandsItsEntities()
    {
        var xaml = $"<!DOCTYPE FlowDocument [<!ENTITY boom \"boom\">]><FlowDocument xmlns=\"{P}\"><Paragraph>&boom;</Paragraph></FlowDocument>";

        Assert.IsFalse(ContentsXaml.TryValidate(xaml, out var reason));
        StringAssert.Contains(reason, "well-formed");
        Assert.AreEqual("", ContentsXaml.ToPlainText(xaml), "the plain text of a DTD document is empty, never expanded");
    }

    [TestMethod, TestCategory("Unit")]
    [DataRow("")]
    [DataRow("   ")]
    [DataRow("<FlowDocument")]
    [DataRow("not xml at all")]
    [DataRow("<Paragraph xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" />")]
    public void TryValidate_RejectsEmptyMalformedAndWrongRootDocuments(string xaml) =>
        Assert.IsFalse(ContentsXaml.TryValidate(xaml, out _));

    // A literal brace is written with the {} escape; it is not a markup extension.
    [TestMethod, TestCategory("Unit")]
    public void TryValidate_AcceptsAValueThatStartsWithTheBraceEscape()
    {
        var xaml = Doc("<Paragraph><Run Text=\"{}{Binding} is just text\" /></Paragraph>");

        Assert.IsTrue(ContentsXaml.TryValidate(xaml, out var reason), reason);
    }

    [TestMethod, TestCategory("Unit")]
    public void TryValidate_AcceptsTheTextElementsAndColorAttributesOfTheEditor()
    {
        var xaml = Doc(
            "<Paragraph>plain <Bold>b</Bold><Italic>i</Italic><Underline>u</Underline><Span>s</Span><LineBreak />"
            + "<Run Foreground=\"#FFFF0000\" Background=\"#FFFFFF00\">c</Run>"
            + "<Hyperlink NavigateUri=\"C:\\My Docs\\a b.docx\">link</Hyperlink></Paragraph>"
            + "<Section><List><ListItem><Paragraph>item</Paragraph></ListItem></List></Section>");

        Assert.IsTrue(ContentsXaml.TryValidate(xaml, out var reason), reason);
    }

    // The editor's own underline (Ctrl+U and the toolbar button) is a TextDecorations PROPERTY on a Run, written as a property
    // element with a TextDecoration child. That one shape is the only property element the whitelist knows (plan 04-08): without
    // it a document with an underline would open as plain text and lose all its formatting.
    [TestMethod, TestCategory("Unit")]
    [DataRow("Run", "<Run.TextDecorations><TextDecoration Location=\"Underline\" /></Run.TextDecorations>abc")]
    [DataRow("Span", "<Span.TextDecorations><TextDecoration Location=\"Underline\" /></Span.TextDecorations><Run>abc</Run>")]
    [DataRow("Hyperlink", "<Hyperlink.TextDecorations><TextDecoration Location=\"Underline\" /></Hyperlink.TextDecorations>abc")]
    public void TryValidate_AcceptsTheTextDecorationsPropertyOfAnInline(string owner, string content)
    {
        var xaml = Doc($"<Paragraph><{owner} Foreground=\"#FFFF0000\">{content}</{owner}></Paragraph>");

        Assert.IsTrue(ContentsXaml.TryValidate(xaml, out var reason), $"{owner}: {reason}");
        Assert.AreEqual(owner == "Hyperlink" ? "" : "abc", ContentsXaml.ToPlainText(xaml).Trim(), "the decoration adds no text (a link caption is never searchable)");
    }

    [TestMethod, TestCategory("Unit")]
    [DataRow("an element other than TextDecoration inside it", "<Paragraph><Run><Run.TextDecorations><Run>x</Run></Run.TextDecorations></Run></Paragraph>")]
    [DataRow("a Button inside it", "<Paragraph><Run><Run.TextDecorations><Button /></Run.TextDecorations></Run></Paragraph>")]
    [DataRow("a TextDecoration outside it", "<Paragraph><TextDecoration Location=\"Underline\" /></Paragraph>")]
    [DataRow("a TextDecoration directly in a Run", "<Paragraph><Run><TextDecoration Location=\"Underline\" /></Run></Paragraph>")]
    [DataRow("a nested property element", "<Paragraph><Run><Run.TextDecorations><TextDecoration><TextDecoration.Pen><Pen /></TextDecoration.Pen></TextDecoration></Run.TextDecorations></Run></Paragraph>")]
    [DataRow("TextDecorations of an element that is not its parent", "<Paragraph><Run><Span.TextDecorations><TextDecoration Location=\"Underline\" /></Span.TextDecorations></Run></Paragraph>")]
    [DataRow("TextDecorations of a type outside the allowlist", "<Paragraph><Run><Button.TextDecorations><TextDecoration Location=\"Underline\" /></Button.TextDecorations></Run></Paragraph>")]
    [DataRow("another property of a Run as an element", "<Paragraph><Run><Run.Foreground><SolidColorBrush Color=\"Red\" /></Run.Foreground></Run></Paragraph>")]
    [DataRow("a markup extension in its attribute", "<Paragraph><Run><Run.TextDecorations><TextDecoration Location=\"{Binding X}\" /></Run.TextDecorations></Run></Paragraph>")]
    public void TryValidate_StillRejectsEverythingAroundTheTextDecorationsProperty(string name, string body)
    {
        var xaml = Doc(body);

        Assert.IsFalse(ContentsXaml.TryValidate(xaml, out var reason), name);
        Assert.IsFalse(string.IsNullOrWhiteSpace(reason), "a rejection carries a reason: " + name);
    }

    // ----- ToPlainText (STORE-04, D-OPEN-1, T-4-29) -----

    [TestMethod, TestCategory("Unit")]
    [DataRow("")]
    [DataRow("<FlowDocument")]
    [DataRow("not xml")]
    public void ToPlainText_GivesAnEmptyStringForEmptyOrMalformedInput_InsteadOfThrowing(string xaml) =>
        Assert.AreEqual("", ContentsXaml.ToPlainText(xaml));

    [TestMethod, TestCategory("Unit")]
    public void ToPlainText_SkipsTheHyperlinkCaptionAndTarget()
    {
        var xaml = Doc("<Paragraph>See <Hyperlink NavigateUri=\"https://example.org/secret\"><Run>the secret caption</Run></Hyperlink> now</Paragraph>");

        var text = ContentsXaml.ToPlainText(xaml);

        Assert.AreEqual("See now", text);
        Assert.IsFalse(text.Contains("secret", StringComparison.Ordinal));
        Assert.IsFalse(text.Contains("example", StringComparison.Ordinal));
    }

    [TestMethod, TestCategory("Unit")]
    public void ToPlainText_SkipsANestedHyperlinkSubtree_AndAnEmptyHyperlinkSkipsNothingAfterIt()
    {
        var nested = Doc("<Paragraph>a <Hyperlink NavigateUri=\"x\"><Bold>bold <Italic>caption</Italic></Bold></Hyperlink> b</Paragraph>");
        var empty = Doc("<Paragraph>a <Hyperlink NavigateUri=\"x\" /> b</Paragraph><Paragraph>c</Paragraph>");

        Assert.AreEqual("a b", ContentsXaml.ToPlainText(nested));
        Assert.AreEqual("a b c", ContentsXaml.ToPlainText(empty), "an empty Hyperlink has no end element; the text after it is kept");
    }

    [TestMethod, TestCategory("Unit")]
    public void ToPlainText_DecodesEntities()
    {
        var xaml = Doc("<Paragraph>1 &lt; 2 &amp;&amp; 3 &gt; 2 &#169; &quot;q&quot;</Paragraph>");

        Assert.AreEqual("1 < 2 && 3 > 2 © \"q\"", ContentsXaml.ToPlainText(xaml));
    }

    [TestMethod, TestCategory("Unit")]
    public void ToPlainText_SeparatesParagraphsLineBreaksAndListItemsWithASpace()
    {
        var xaml = Doc(
            "<Paragraph>one<LineBreak />two</Paragraph><Paragraph>three</Paragraph>"
            + "<List><ListItem><Paragraph>four</Paragraph></ListItem><ListItem><Paragraph>five</Paragraph></ListItem></List>");

        Assert.AreEqual("one two three four five", ContentsXaml.ToPlainText(xaml));
    }

    [TestMethod, TestCategory("Unit")]
    public void ToPlainText_JoinsFormattedRunsWithoutInventingSpaces_AndTrimsTheEnds()
    {
        var xaml = Doc("<Paragraph>  Hel<Bold>lo</Bold> <Run Foreground=\"#FFFF0000\">world</Run>  </Paragraph>");

        Assert.AreEqual("Hello world", ContentsXaml.ToPlainText(xaml));
    }

    [TestMethod, TestCategory("Unit")]
    public void ToPlainText_ReadsTheTextOfAnyDocumentWithoutRunningTheWhitelist()
    {
        // The filter must not depend on the whitelist: a refused document still has searchable text (04-12 fallback).
        var xaml = Doc("<Paragraph>Before</Paragraph><BlockUIContainer><Button Content=\"x\" /></BlockUIContainer>");

        Assert.AreEqual("Before", ContentsXaml.ToPlainText(xaml));
    }
}
