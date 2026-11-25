using System.Windows;
using System.Windows.Documents;
using System.Windows.Markup;
using Todo2026.App.Services;
using Todo2026.Core.Contents;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

// A type a hostile stored document can name. XamlReader constructs any CLR type it is told to, so a counter in the constructor
// proves whether a parse ran (T-4-01, T-4-30). Public with a parameterless constructor, as XamlReader requires.
public sealed class InstantiationProbe
{
    private static int _count;

    public InstantiationProbe() => Interlocked.Increment(ref _count);

    public static int Count => Volatile.Read(ref _count);
}

// ContentsCodec over the corpus of documents the editor really writes, and over hostile stored strings (ITEM-06, STORE-04).
[TestClass]
public sealed class ContentsCodecTests
{
    private const string P = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";

    private static readonly string ProbeDocument =
        $"<FlowDocument xmlns=\"{P}\" xmlns:t=\"clr-namespace:Todo2026.Tests;assembly=Todo2026.Tests\">"
        + "<Paragraph>Before<t:InstantiationProbe /></Paragraph></FlowDocument>";

    private static readonly string[] RequiredTargets =
        [ContentsCorpus.SpacedTarget, ContentsCorpus.RelativeTarget, ContentsCorpus.UncTarget];

    private static bool ContainsType<T>(object node)
    {
        if (node is T)
        {
            return true;
        }

        return node is DependencyObject element
            && LogicalTreeHelper.GetChildren(element).Cast<object>().Any(ContainsType<T>);
    }

    // ----- the corpus: every document the editor writes passes the whitelist and survives a round trip -----

    [TestMethod, TestCategory("Wpf")]
    public void EveryCorpusDocument_PassesTheWhitelist_AndRoundTripsUnchanged_WithItsLinkTargetsVerbatim()
    {
        WpfTestHost.Run(() =>
        {
            foreach (var corpusCase in ContentsCorpus.All)
            {
                var stored = ContentsCodec.Serialize(corpusCase.Build());

                Assert.IsTrue(ContentsXaml.TryValidate(stored, out var reason), $"{corpusCase.Name}: {reason}\n{stored}");

                var loaded = ContentsCodec.Load(stored);
                Assert.AreEqual(stored, ContentsCodec.Serialize(loaded), $"{corpusCase.Name}: Serialize(Load(s)) == s");
                CollectionAssert.AreEqual(
                    corpusCase.LinkTargets.ToArray(),
                    ContentsCorpus.LinkTargetsOf(loaded).ToArray(),
                    $"{corpusCase.Name}: each link target is kept in NavigateUri.OriginalString");
            }
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void EveryCorpusDocument_HasTheExpectedPlainText_FromTheStoredString()
    {
        WpfTestHost.Run(() =>
        {
            foreach (var corpusCase in ContentsCorpus.All)
            {
                var stored = ContentsCodec.Serialize(corpusCase.Build());

                Assert.AreEqual(corpusCase.PlainText, ContentsXaml.ToPlainText(stored), corpusCase.Name);
            }
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void TheCorpus_CoversTheThreeLinkTargetsWithASpace_ARelativePathAndAUncPath()
    {
        var targets = ContentsCorpus.All.SelectMany(c => c.LinkTargets).Distinct().ToArray();

        CollectionAssert.IsSubsetOf(RequiredTargets, targets);
    }

    [TestMethod, TestCategory("Wpf")]
    public void TryLoad_OfACorpusDocument_ReturnsTrueWithTheParsedDocument()
    {
        WpfTestHost.Run(() =>
        {
            var stored = ContentsCodec.Serialize(ContentsCorpus.All.Single(c => c.Name == "Bold").Build());

            Assert.IsTrue(ContentsCodec.TryLoad(stored, out var document, out var reason));
            Assert.IsNull(reason);
            Assert.AreEqual("bold text", new TextRange(document.ContentStart, document.ContentEnd).Text.Trim());
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void TryLoad_OfTheEmptyString_IsAnEmptyEditor()
    {
        WpfTestHost.Run(() =>
        {
            Assert.IsTrue(ContentsCodec.TryLoad("", out var document));
            Assert.IsTrue(ContentsCodec.IsEmpty(document));
        });
    }

    // ----- hostile stored strings: refused before any parse, shown as text -----

    [TestMethod, TestCategory("Wpf")]
    public void TryLoad_OfAButtonDocument_ReturnsFalse_CreatesNoButton_AndShowsThePlainText()
    {
        var stored = $"<FlowDocument xmlns=\"{P}\"><Paragraph>Before</Paragraph>"
            + "<BlockUIContainer><Button Content=\"Hostile\" /></BlockUIContainer></FlowDocument>";
        var inline = $"<FlowDocument xmlns=\"{P}\"><Paragraph>Before<Button Content=\"Hostile\" /></Paragraph></FlowDocument>";

        WpfTestHost.Run(() =>
        {
            foreach (var hostile in new[] { stored, inline })
            {
                Assert.IsFalse(ContentsCodec.TryLoad(hostile, out var document, out var reason));
                Assert.IsFalse(string.IsNullOrWhiteSpace(reason));
                Assert.IsTrue(reason!.EndsWith('.'), "the reason is a sentence: " + reason);
                Assert.IsFalse(ContainsType<System.Windows.Controls.Button>(document), "no Button instance was created");
                Assert.AreEqual("Before", new TextRange(document.ContentStart, document.ContentEnd).Text.Trim());
            }
        });
    }

    // The proof that the whitelist runs BEFORE the parse: the probe type is constructed by a plain XamlReader.Parse of the same
    // string, and is never constructed by TryLoad or Load.
    [TestMethod, TestCategory("Wpf")]
    public void TryLoad_NeverInstantiatesAClrTypeTheStoredXamlNames()
    {
        WpfTestHost.Run(() =>
        {
            var before = InstantiationProbe.Count;
            try
            {
                XamlReader.Parse(ProbeDocument);
            }
            catch (XamlParseException)
            {
                // The probe is not an Inline, so adding it throws, but only after the constructor ran.
            }

            Assert.IsTrue(InstantiationProbe.Count > before, "the control case: an unchecked parse does instantiate the type");

            var afterUnchecked = InstantiationProbe.Count;
            Assert.IsFalse(ContentsCodec.TryLoad(ProbeDocument, out var document, out _));
            Assert.ThrowsExactly<FormatException>(() => ContentsCodec.Load(ProbeDocument));

            Assert.AreEqual(afterUnchecked, InstantiationProbe.Count, "TryLoad and Load refused the document before the parse");
            Assert.AreEqual("Before", new TextRange(document.ContentStart, document.ContentEnd).Text.Trim());
        });
    }

    [TestMethod, TestCategory("Wpf")]
    [DataRow("a clr-namespace element", "<Paragraph><local:Thing /></Paragraph>", "xmlns:local=\"clr-namespace:System.Diagnostics;assembly=System.Diagnostics.Process\"")]
    [DataRow("ObjectDataProvider", "<Paragraph><ObjectDataProvider MethodName=\"Start\" /></Paragraph>", "")]
    [DataRow("x:Name", "<Paragraph x:Name=\"p\" />", "")]
    [DataRow("x:Class", "<Paragraph />", "x:Class=\"Evil.Code\"")]
    [DataRow("an {x:Static} value", "<Paragraph Foreground=\"{x:Static SystemColors.ControlBrush}\" />", "")]
    [DataRow("a {Binding} value", "<Paragraph><Run Text=\"{Binding Path=Secret}\" /></Paragraph>", "")]
    [DataRow("a Click attribute", "<Paragraph><Hyperlink Click=\"Go\">x</Hyperlink></Paragraph>", "")]
    [DataRow("a property element", "<Paragraph><Paragraph.Resources /></Paragraph>", "")]
    [DataRow("an InlineUIContainer", "<Paragraph><InlineUIContainer /></Paragraph>", "")]
    [DataRow("a processing instruction", "<?evil run?><Paragraph />", "")]
    [DataRow("ContextColor foreground", "<Paragraph><Run Foreground=\"ContextColor http://example.invalid/p.icc 1,0,0,0\">Before</Run></Paragraph>", "")]
    [DataRow("UNC FontFamily", "<Paragraph><Run FontFamily=\"\\\\server\\share\\f\">Before</Run></Paragraph>", "")]
    public void TryLoad_OfAHostileConstruct_ReturnsFalse_AndNeverThrows(string name, string body, string rootAttributes)
    {
        var xaml = $"<FlowDocument xmlns=\"{P}\" xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\" {rootAttributes}>{body}</FlowDocument>";

        WpfTestHost.Run(() =>
        {
            Assert.IsFalse(ContentsCodec.TryLoad(xaml, out var document, out _), name);
            Assert.IsNotNull(document, name);
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void TryLoad_OfADoctypeAndOfMalformedXml_ReturnsFalseWithAnEmptyFallback()
    {
        WpfTestHost.Run(() =>
        {
            Assert.IsFalse(ContentsCodec.TryLoad($"<!DOCTYPE FlowDocument [<!ENTITY e \"x\">]><FlowDocument xmlns=\"{P}\"><Paragraph>&e;</Paragraph></FlowDocument>", out var doctype));
            Assert.IsTrue(ContentsCodec.IsEmpty(doctype));
            Assert.IsFalse(ContentsCodec.TryLoad("<FlowDocument", out var malformed));
            Assert.IsTrue(ContentsCodec.IsEmpty(malformed));
        });
    }

    // A document that passes the whitelist but that WPF cannot parse: the fallback, not an exception. The allowlist judges the
    // SHAPE of a value (D-15), not whether WPF knows it: a single word is a well-formed colour name, but no colour is called so.
    [TestMethod, TestCategory("Wpf")]
    public void TryLoad_OfAnAllowedDocumentWithAnUnparsableValue_FallsBackToItsText()
    {
        var xaml = $"<FlowDocument xmlns=\"{P}\"><Paragraph><Run Foreground=\"Notacolour\">Heavy</Run></Paragraph></FlowDocument>";
        Assert.IsTrue(ContentsXaml.TryValidate(xaml, out _), "the allowlist checks the shape of a value, not its meaning");

        WpfTestHost.Run(() =>
        {
            Assert.IsFalse(ContentsCodec.TryLoad(xaml, out var document, out var reason));
            Assert.IsFalse(string.IsNullOrWhiteSpace(reason));
            Assert.AreEqual("Heavy", new TextRange(document.ContentStart, document.ContentEnd).Text.Trim());
        });
    }
}
