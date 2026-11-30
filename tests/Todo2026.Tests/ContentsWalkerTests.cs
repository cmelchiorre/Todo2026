using System.Xml.Linq;
using Todo2026.App.Services;
using Todo2026.Core.Contents;
using Todo2026.Core.Export;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

// The one walker over the stored Contents (D-17): blocks, runs, formatting inherited down the element tree, lists, and the
// text-only walk of a document the allowlist refuses (Pitfall 17). Hand-written XAML for the precise rows, the corpus for what
// XamlWriter really writes. The html fragment of the same walk (D-18) is checked here too.
[TestClass]
public sealed class ContentsWalkerTests
{
    private const string P = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";

    private static readonly string[] TwoBullets = ["•", "•"];

    private static string Doc(string body) => $"<FlowDocument xmlns=\"{P}\">{body}</FlowDocument>";

    private static ContentsRun SingleRun(string body)
    {
        var document = ContentsWalker.Walk(Doc(body));
        Assert.IsFalse(document.WasRefused, "the test document passes the allowlist");
        return document.Blocks.SelectMany(b => b.Runs).Single();
    }

    private static string StoredCorpus(string name) =>
        WpfTestHost.Run(() => ContentsCodec.Serialize(ContentsCorpus.All.Single(c => c.Name == name).Build()));

    // ----- colours -----

    [TestMethod, TestCategory("Unit")]
    public void AParagraphForeground_ReachesItsRun_AsRrggbbWithoutAlpha()
    {
        var run = SingleRun("<Paragraph Foreground=\"#FFC00000\"><Run>red</Run></Paragraph>");

        Assert.AreEqual("#C00000", run.Foreground);
    }

    [TestMethod, TestCategory("Unit")]
    [DataRow("#FFC00000", "#C00000")]
    [DataRow("#c00000", "#C00000")]
    [DataRow("#F00", "#FF0000")]
    [DataRow("#8F00", "#FF0000")]
    [DataRow("#00FF0000", null)]
    [DataRow("#0F00", null)]
    [DataRow("Red", "#FF0000")]
    [DataRow("yellow", "#FFFF00")]
    [DataRow("Transparent", null)]
    [DataRow("Chartreusish", null)]
    public void AColourValue_IsNormalizedToRrggbb_AlphaZeroAndUnknownNamesGiveNoColour(string value, string? expected)
    {
        var run = SingleRun($"<Paragraph><Run Foreground=\"{value}\" Background=\"{value}\">x</Run></Paragraph>");

        Assert.AreEqual(expected, run.Foreground, value);
        Assert.AreEqual(expected, run.Background, value);
    }

    [TestMethod, TestCategory("Unit")]
    public void ASpanBackground_IsInheritedByItsRuns()
    {
        var document = ContentsWalker.Walk(Doc(
            "<Paragraph><Span Background=\"#FFFFFF00\"><Run>a</Run><Bold>b</Bold></Span><Run>c</Run></Paragraph>"));

        var runs = document.Blocks.Single().Runs;
        Assert.AreEqual("#FFFF00", runs[0].Background);
        Assert.AreEqual("#FFFF00", runs[1].Background);
        Assert.IsTrue(runs[1].Bold);
        Assert.IsNull(runs[2].Background, "the colour ends with the Span");
    }

    [TestMethod, TestCategory("Unit")]
    public void AnInnerColour_OverridesTheOuterOne_AndAnInnerAlphaZeroRemovesIt()
    {
        var document = ContentsWalker.Walk(Doc(
            "<Paragraph Foreground=\"#FF0000FF\" Background=\"#FFFFFF00\">"
            + "<Run Foreground=\"#FF00FF00\">green</Run><Run Background=\"#00FFFFFF\">clear</Run></Paragraph>"));

        var runs = document.Blocks.Single().Runs;
        Assert.AreEqual("#00FF00", runs[0].Foreground);
        Assert.AreEqual("#FFFF00", runs[0].Background);
        Assert.AreEqual("#0000FF", runs[1].Foreground);
        Assert.IsNull(runs[1].Background);
    }

    [TestMethod, TestCategory("Unit")]
    public void AFlowDocumentForeground_ReachesEveryRun()
    {
        var document = ContentsWalker.Walk(
            $"<FlowDocument xmlns=\"{P}\" Foreground=\"#FF336699\"><Paragraph>a</Paragraph><Paragraph>b</Paragraph></FlowDocument>");

        Assert.IsTrue(document.Blocks.SelectMany(b => b.Runs).All(r => r.Foreground == "#336699"));
    }

    // ----- bold, italic, underline -----

    [TestMethod, TestCategory("Unit")]
    [DataRow("Bold", true)]
    [DataRow("SemiBold", true)]
    [DataRow("DemiBold", true)]
    [DataRow("ExtraBold", true)]
    [DataRow("Black", true)]
    [DataRow("600", true)]
    [DataRow("900", true)]
    [DataRow("Normal", false)]
    [DataRow("Medium", false)]
    [DataRow("500", false)]
    public void AFontWeight_OfSemiBoldOrMore_IsBold(string weight, bool bold)
    {
        Assert.AreEqual(bold, SingleRun($"<Paragraph><Run FontWeight=\"{weight}\">x</Run></Paragraph>").Bold, weight);
    }

    [TestMethod, TestCategory("Unit")]
    public void AnInnerNormalFontWeight_OverridesAnOuterBold()
    {
        var run = SingleRun("<Paragraph FontWeight=\"Bold\"><Run FontWeight=\"Normal\">x</Run></Paragraph>");

        Assert.IsFalse(run.Bold);
    }

    [TestMethod, TestCategory("Unit")]
    [DataRow("Italic", true)]
    [DataRow("Oblique", true)]
    [DataRow("Normal", false)]
    public void AFontStyle_OfItalicOrOblique_IsItalic(string style, bool italic)
    {
        Assert.AreEqual(italic, SingleRun($"<Paragraph><Run FontStyle=\"{style}\">x</Run></Paragraph>").Italic, style);
    }

    [TestMethod, TestCategory("Unit")]
    public void TheBoldItalicAndUnderlineElements_FormatTheirRuns()
    {
        var run = SingleRun("<Paragraph><Bold><Italic><Underline>x</Underline></Italic></Bold></Paragraph>");

        Assert.IsTrue(run.Bold && run.Italic && run.Underline);
    }

    [TestMethod, TestCategory("Unit")]
    public void ARunTextDecorationsUnderline_IsUnderline_AndAStrikethroughIsNot()
    {
        var underlined = SingleRun(
            "<Paragraph><Run><Run.TextDecorations><TextDecoration Location=\"Underline\" /></Run.TextDecorations>u</Run></Paragraph>");
        var struck = SingleRun(
            "<Paragraph><Run><Run.TextDecorations><TextDecoration Location=\"Strikethrough\" /></Run.TextDecorations>s</Run></Paragraph>");

        Assert.IsTrue(underlined.Underline);
        Assert.AreEqual("u", underlined.Text);
        Assert.IsFalse(struck.Underline);
    }

    // ----- runs, links, line breaks -----

    [TestMethod, TestCategory("Unit")]
    public void ARunTextAttribute_AndALineBreak_AreRuns()
    {
        var runs = ContentsWalker.Walk(Doc("<Paragraph><Run Text=\"one\" /><LineBreak /><Run Text=\"two\" /></Paragraph>")).Blocks.Single().Runs;

        Assert.AreEqual(3, runs.Count);
        Assert.AreEqual("one", runs[0].Text);
        Assert.IsTrue(runs[1].IsLineBreak);
        Assert.AreEqual("two", runs[2].Text);
    }

    [TestMethod, TestCategory("Unit")]
    public void AHyperlinkTarget_ReachesEveryRunOfItsCaption_Verbatim()
    {
        var runs = ContentsWalker.Walk(Doc(
            "<Paragraph>See <Hyperlink NavigateUri=\"C:\\My Docs\\a b.docx\">the <Bold>file</Bold></Hyperlink> now</Paragraph>"))
            .Blocks.Single().Runs;

        CollectionAssert.AreEqual(
            new[] { null, @"C:\My Docs\a b.docx", @"C:\My Docs\a b.docx", null },
            runs.Select(r => r.LinkTarget).ToArray());
        Assert.IsTrue(runs[2].Bold);
    }

    // ----- lists -----

    private const string NestedLists =
        "<List MarkerStyle=\"Decimal\" StartIndex=\"3\">"
        + "<ListItem><Paragraph>Three</Paragraph>"
        + "<List MarkerStyle=\"Disc\"><ListItem><Paragraph>Inner</Paragraph></ListItem></List></ListItem>"
        + "<ListItem><Paragraph>Four</Paragraph></ListItem>"
        + "</List>";

    [TestMethod, TestCategory("Unit")]
    public void NestedLists_GiveListItemsWithLevelsAndMarkers()
    {
        var blocks = ContentsWalker.Walk(Doc(NestedLists)).Blocks;

        Assert.HasCount(3, blocks);
        Assert.AreEqual((ContentsBlockKind.ListItem, 1, "3.", "Three"), Describe(blocks[0]));
        Assert.AreEqual((ContentsBlockKind.ListItem, 2, "•", "Inner"), Describe(blocks[1]));
        Assert.AreEqual((ContentsBlockKind.ListItem, 1, "4.", "Four"), Describe(blocks[2]));
    }

    [TestMethod, TestCategory("Unit")]
    public void NestedLists_GiveNestedHtmlLists()
    {
        var html = HtmlFragment.From(ContentsWalker.Walk(Doc(NestedLists)));

        Assert.AreEqual("<ol><li>Three<ul><li>Inner</li></ul></li><li>Four</li></ol>", html);
    }

    [TestMethod, TestCategory("Unit")]
    [DataRow("Decimal", "1.")]
    [DataRow("UpperLatin", "1.")]
    [DataRow("LowerRoman", "1.")]
    [DataRow("Disc", "•")]
    [DataRow("Square", "•")]
    [DataRow("None", "•")]
    public void AListMarkerStyle_GivesANumberOrABullet(string markerStyle, string marker)
    {
        var block = ContentsWalker.Walk(Doc($"<List MarkerStyle=\"{markerStyle}\"><ListItem><Paragraph>x</Paragraph></ListItem></List>"))
            .Blocks.Single();

        Assert.AreEqual(marker, block.Marker, markerStyle);
    }

    [TestMethod, TestCategory("Unit")]
    public void AListWithoutMarkerStyle_IsBulleted_AndASecondParagraphOfAnItemContinuesIt()
    {
        var blocks = ContentsWalker.Walk(Doc("<List><ListItem><Paragraph>a</Paragraph><Paragraph>b</Paragraph></ListItem></List><Paragraph>c</Paragraph>"))
            .Blocks;

        Assert.AreEqual((ContentsBlockKind.ListItem, 1, "•", "a"), Describe(blocks[0]));
        Assert.AreEqual((ContentsBlockKind.ListItem, 1, (string?)null, "b"), Describe(blocks[1]));
        Assert.AreEqual((ContentsBlockKind.Paragraph, 0, (string?)null, "c"), Describe(blocks[2]));
        Assert.AreEqual("<ul><li>a<br>b</li></ul><p>c</p>", HtmlFragment.From(ContentsWalker.Walk(Doc(
            "<List><ListItem><Paragraph>a</Paragraph><Paragraph>b</Paragraph></ListItem></List><Paragraph>c</Paragraph>"))));
    }

    private static (ContentsBlockKind, int, string?, string) Describe(ContentsBlock block) =>
        (block.Kind, block.ListLevel, block.Marker, string.Concat(block.Runs.Select(r => r.Text)));

    // ----- refused and unreadable documents (Pitfall 17, T-06-03) -----

    [TestMethod, TestCategory("Unit")]
    public void ARefusedDocument_IsWalkedForItsTextOnly_OneParagraphPerParagraph()
    {
        var xaml = Doc(
            "<Paragraph><Bold>bold</Bold> <Hyperlink NavigateUri=\"https://x.invalid\" Click=\"Go\">cap</Hyperlink></Paragraph>"
            + "<List><ListItem><Paragraph Foreground=\"#FFFF0000\">item</Paragraph></ListItem></List>");
        Assert.IsFalse(ContentsXaml.TryValidate(xaml, out _), "the Click attribute makes the allowlist refuse the document");

        var document = ContentsWalker.Walk(xaml);

        Assert.IsTrue(document.WasRefused);
        Assert.IsTrue(document.Blocks.All(b => b.Kind == ContentsBlockKind.Paragraph && b.ListLevel == 0 && b.Marker is null));
        Assert.IsTrue(document.Blocks.SelectMany(b => b.Runs).All(r =>
            !r.Bold && !r.Italic && !r.Underline && r.Foreground is null && r.Background is null && r.LinkTarget is null));
        Assert.AreEqual("bold cap\nitem", ContentsWalker.ToText(document), "no visible text is dropped");
        Assert.AreEqual("<p>bold cap</p><p>item</p>", HtmlFragment.From(document));
    }

    [TestMethod, TestCategory("Unit")]
    public void ADocumentThatIsNotXml_IsExportedAsItsStoredString()
    {
        const string broken = "<FlowDocument><Paragraph>unclosed & raw";

        var document = ContentsWalker.Walk(broken);

        Assert.IsTrue(document.WasRefused);
        Assert.AreEqual(broken, ContentsWalker.ToText(document), "nothing stored is lost");
        Assert.AreEqual("<p>&lt;FlowDocument&gt;&lt;Paragraph&gt;unclosed &amp; raw</p>", HtmlFragment.From(document));
    }

    [TestMethod, TestCategory("Unit")]
    [DataRow("")]
    [DataRow("   ")]
    public void EmptyContents_HaveNoBlocks_AndEmptyTextAndHtml(string xaml)
    {
        var document = ContentsWalker.Walk(xaml);

        Assert.IsEmpty(document.Blocks);
        Assert.IsFalse(document.WasRefused);
        Assert.AreEqual("", ContentsWalker.ToText(document));
        Assert.AreEqual("", HtmlFragment.From(document));
    }

    // ----- html -----

    [TestMethod, TestCategory("Unit")]
    public void Html_EscapesTextAndAttributeValues_AndKeepsNonAsciiLiteral()
    {
        var html = HtmlFragment.From(ContentsWalker.Walk(Doc(
            "<Paragraph>Caffè a &lt; b &amp; \"c\" &gt; d <Hyperlink NavigateUri=\"x?a=1&amp;b=&quot;2&quot;\">l</Hyperlink></Paragraph>")));

        Assert.AreEqual("<p>Caffè a &lt; b &amp; &quot;c&quot; &gt; d <a href=\"x?a=1&amp;b=&quot;2&quot;\">l</a></p>", html);
    }

    [TestMethod, TestCategory("Unit")]
    public void Html_WrapsEachFormatWellNested_WithTheColoursOfTheRunInOneSpan()
    {
        var html = HtmlFragment.From(ContentsWalker.Walk(Doc(
            "<Paragraph><Bold>a<Italic>b</Italic></Bold><Run Foreground=\"#FFC00000\" Background=\"#FFFFFF00\">c</Run>"
            + "<Underline><Run Background=\"#FF00FF00\">d</Run></Underline></Paragraph>")));

        Assert.AreEqual(
            "<p><b>a</b><b><i>b</i></b><span style=\"color:#C00000;background-color:#FFFF00\">c</span>"
            + "<u><span style=\"background-color:#00FF00\">d</span></u></p>",
            html);
    }

    // ----- the corpus: what XamlWriter really writes -----

    [TestMethod, TestCategory("Unit")]
    public void EveryCorpusDocument_IsWalkedWithoutRefusal_AndGivesWellNestedHtml()
    {
        foreach (var corpusCase in ContentsCorpus.All)
        {
            var document = ContentsWalker.Walk(WpfTestHost.Run(() => ContentsCodec.Serialize(corpusCase.Build())));

            Assert.IsFalse(document.WasRefused, corpusCase.Name);
            Assert.IsFalse(string.IsNullOrWhiteSpace(ContentsWalker.ToText(document)), corpusCase.Name);
            var html = HtmlFragment.From(document).Replace("<br>", "<br/>", StringComparison.Ordinal);
            _ = XDocument.Parse("<root>" + html + "</root>");
        }
    }

    [TestMethod, TestCategory("Unit")]
    public void TheCorpusFormats_ReachTheirRuns()
    {
        static ContentsRun Run(string name, string text) =>
            ContentsWalker.Walk(StoredCorpus(name)).Blocks.SelectMany(b => b.Runs).First(r => r.Text.Contains(text, StringComparison.Ordinal));

        Assert.IsTrue(Run("Bold", "bold").Bold);
        Assert.IsTrue(Run("Italic", "italic").Italic);
        Assert.IsTrue(Run("Underline", "underlined").Underline);
        Assert.AreEqual("#FF0000", Run("Foreground", "red").Foreground);
        Assert.AreEqual("#FFFF00", Run("Background", "marked").Background);
        Assert.AreEqual(ContentsCorpus.SpacedTarget, Run("Link with spaces", "caption").LinkTarget);
        var shortcut = Run("Editor shortcuts", "Shortcut");
        Assert.IsTrue(shortcut.Bold && shortcut.Italic, "Ctrl+B and Ctrl+I");
    }

    [TestMethod, TestCategory("Unit")]
    public void TheCorpusLists_GiveBulletsAndNumbers()
    {
        var bullet = ContentsWalker.Walk(StoredCorpus("Bullets")).Blocks.Single();
        var number = ContentsWalker.Walk(StoredCorpus("Numbering")).Blocks.Single();
        var list = ContentsWalker.Walk(StoredCorpus("List")).Blocks;

        Assert.AreEqual((ContentsBlockKind.ListItem, 1, "•", "Bullet item"), Describe(bullet));
        Assert.AreEqual((ContentsBlockKind.ListItem, 1, "1.", "Numbered item"), Describe(number));
        CollectionAssert.AreEqual(TwoBullets, list.Select(b => b.Marker).ToArray());
    }

    [TestMethod, TestCategory("Unit")]
    public void TheMixedCorpusDocument_GivesItsTextWithTheLinkCaption()
    {
        var document = ContentsWalker.Walk(StoredCorpus("Mixed"));

        Assert.AreEqual("Title\nBody with the link text end", ContentsWalker.ToText(document));
    }
}
