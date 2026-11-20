using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;

namespace Todo2026.Tests.Support;

// One rich document of the corpus: how to build it with FlowDocument APIs (call from the WPF thread), the plain text the BACKLOG
// filter must see (Hyperlinks skipped, paragraphs separated by a space), and the targets of its Hyperlinks exactly as typed.
public sealed record ContentsCase(string Name, Func<FlowDocument> Build, string PlainText, IReadOnlyList<string> LinkTargets)
{
    public override string ToString() => Name;
}

// The shared rich-document corpus of the Contents tests (04-12; consumed by the filter tests of 04-06 and the link tests of 04-08).
// Documents are built with the editor's own APIs, never as hand-written XAML, so what is tested is what XamlWriter writes.
public static class ContentsCorpus
{
    public const string SpacedTarget = @"C:\My Docs\a b.docx";
    public const string RelativeTarget = @"Files\2026\11\note-1.docx";
    public const string UncTarget = @"\\server\share\x y.txt";

    public static IReadOnlyList<ContentsCase> All { get; } =
    [
        Case("Plain", () => Doc(Para(new Run("Plain paragraph"))), "Plain paragraph"),
        Case("Bold", () => Doc(Para(new Bold(new Run("bold text")))), "bold text"),
        Case("Italic", () => Doc(Para(new Italic(new Run("italic text")))), "italic text"),
        Case("Underline", () => Doc(Para(new Underline(new Run("underlined text")))), "underlined text"),
        Case("Foreground", () => Doc(Para(new Run("red text") { Foreground = Brushes.Red })), "red text"),
        Case("Background", () => Doc(Para(new Run("marked text") { Background = Brushes.Yellow })), "marked text"),
        Case("TwoParagraphs", () => Doc(Para(new Run("First")), Para(new Run("Second"))), "First Second"),
        Case("List", BuildList, "One Two"),
        Case("Special characters", () => Doc(Para(new Run("a < b & c > d"))), "a < b & c > d"),
        Case("Link with spaces", () => Doc(LinkParagraph(SpacedTarget)), "See now", SpacedTarget),
        Case("Link relative", () => Doc(LinkParagraph(RelativeTarget)), "See now", RelativeTarget),
        Case("Link UNC", () => Doc(LinkParagraph(UncTarget)), "See now", UncTarget),
        Case("Mixed", BuildMixed, "Title Body with end", SpacedTarget),
    ];

    // The Hyperlink targets of a document, in document order, exactly as the USER typed them (OriginalString).
    public static IReadOnlyList<string> LinkTargetsOf(FlowDocument document)
    {
        var targets = new List<string>();
        Collect(document, targets);
        return targets;

        static void Collect(object node, List<string> into)
        {
            if (node is Hyperlink link)
            {
                into.Add(link.NavigateUri?.OriginalString ?? "");
            }

            if (node is DependencyObject element)
            {
                foreach (var child in LogicalTreeHelper.GetChildren(element))
                {
                    Collect(child, into);
                }
            }
        }
    }

    private static ContentsCase Case(string name, Func<FlowDocument> build, string plainText, params string[] targets) =>
        new(name, build, plainText, targets);

    private static FlowDocument Doc(params Block[] blocks)
    {
        var document = new FlowDocument();
        foreach (var block in blocks)
        {
            document.Blocks.Add(block);
        }

        return document;
    }

    private static Paragraph Para(params Inline[] inlines)
    {
        var paragraph = new Paragraph();
        foreach (var inline in inlines)
        {
            paragraph.Inlines.Add(inline);
        }

        return paragraph;
    }

    private static Paragraph LinkParagraph(string target) =>
        Para(new Run("See "), Link("the file caption", target), new Run(" now"));

    private static Hyperlink Link(string caption, string target) =>
        new(new Run(caption)) { NavigateUri = new Uri(target, UriKind.RelativeOrAbsolute) };

    private static FlowDocument BuildList()
    {
        var list = new List();
        list.ListItems.Add(new ListItem(Para(new Run("One"))));
        list.ListItems.Add(new ListItem(Para(new Run("Two"))));
        return Doc(list);
    }

    private static FlowDocument BuildMixed() => Doc(
        Para(new Bold(new Run("Title"))),
        Para(new Run("Body with "), Link("the link text", SpacedTarget), new Run(" end")));
}
