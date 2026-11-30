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
// continuation blocks.
public sealed record ContentsBlock(ContentsBlockKind Kind, int ListLevel, string? Marker, IReadOnlyList<ContentsRun> Runs);

// The blocks of a stored Contents in document order. WasRefused is true when the allowlist refused the stored string: its blocks
// then carry the text only (no formatting, no link target, no list structure).
public sealed record ContentsDocument(IReadOnlyList<ContentsBlock> Blocks, bool WasRefused);

// The one walker over the stored Contents (D-17, architectural-decisions 1.4): the XAML of the FlowDocument is read as XML, never
// parsed as a FlowDocument and never handed to the XAML parser, so it runs off the UI thread, in Core, and on a hostile document
// without instantiating anything (T-06-03). It feeds the JSON export ("text" and "html") and the DOCX export.
// ContentsXaml.ToPlainText (the BACKLOG filter text) is a separate, unchanged contract (research Pitfall 25).
public static class ContentsWalker
{
    public static ContentsDocument Walk(string xaml)
    {
        if (string.IsNullOrWhiteSpace(xaml))
        {
            return new([], false);
        }

        var walker = new Walker();
        try
        {
            walker.Read(xaml);
        }
        catch (XmlException)
        {
            return new([], false);
        }

        return new(walker.Blocks, false);
    }

    // The plain text of the document (arch 1.4: "plain text, link captions included"): blocks joined by "\n", a line break as "\n".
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

    private readonly record struct Format(bool Bold, bool Italic, bool Underline, string? Foreground, string? Background, string? LinkTarget);

    private readonly record struct Frame(string Name, Format Format);

    private sealed class Walker
    {
        private readonly List<ContentsBlock> blocks = [];
        private readonly List<Frame> frames = [];
        private List<ContentsRun>? runs;

        public IReadOnlyList<ContentsBlock> Blocks => blocks;

        private Format Current => frames.Count > 0 ? frames[^1].Format : default;

        public void Read(string xaml)
        {
            // The settings of ContentsXaml.ToPlainText and TryValidate: no DTD (no entity expansion) and nothing is ever fetched.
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
                        AddText(reader.Value);
                        break;
                    case XmlNodeType.Whitespace when frames.Count > 0 && frames[^1].Name == "Run":
                        AddText(reader.Value);
                        break;
                }
            }

            FinishBlock();
        }

        private void StartElement(XmlReader reader)
        {
            var name = reader.LocalName;
            var format = Current;
            if (name == "Bold")
            {
                format = format with { Bold = true };
            }
            else if (name == "Hyperlink" && reader.GetAttribute("NavigateUri") is { } target)
            {
                format = format with { LinkTarget = target };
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
                    AddLineBreak();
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

            if (name == "Paragraph")
            {
                FinishBlock();
            }
        }

        private void StartBlock()
        {
            FinishBlock();
            runs = [];
        }

        private void FinishBlock()
        {
            if (runs is null)
            {
                return;
            }

            blocks.Add(new(ContentsBlockKind.Paragraph, 0, null, runs));
            runs = null;
        }

        private void AddText(string text) => AddText(text, Current);

        private void AddText(string text, Format format)
        {
            if (text.Length == 0)
            {
                return;
            }

            runs ??= [];
            runs.Add(new(text, format.Bold, format.Italic, format.Underline, format.Foreground, format.Background, format.LinkTarget, false));
        }

        private void AddLineBreak()
        {
            runs ??= [];
            runs.Add(new("", false, false, false, null, null, Current.LinkTarget, true));
        }
    }
}
