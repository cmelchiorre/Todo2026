using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;

namespace Todo2026.App.Services;

public enum ContentsListKind
{
    None,
    Bulleted,
    Numbered,
}

// The list commands of the Contents editor (ui-ux-specs 2.4, "Lists in Contents"). The native commands act on a whole List
// (switching one line changes every line of its list) and give every level the same marker, so the editor does its own: the
// affected top-level blocks are flattened into lines (paragraph, kind, level), the lines are changed, and the same paragraphs
// are rebuilt into Lists whose marker follows the level. Nothing but standard list elements and MarkerStyle / StartIndex is
// written, so the stored format and its whitelist stay as they are.
public static class ContentsLists
{
    // The deepest level a line can be nested to (the first level is 1).
    public const int MaxLevel = 8;

    // WPF names the solid square Box and the hollow one Square.
    private static readonly TextMarkerStyle[] BulletStyles =
        [TextMarkerStyle.Disc, TextMarkerStyle.Square, TextMarkerStyle.Box, TextMarkerStyle.Circle];

    private static readonly TextMarkerStyle[] NumberStyles =
        [TextMarkerStyle.Decimal, TextMarkerStyle.LowerLatin, TextMarkerStyle.LowerRoman];

    // The marker of a level (1 is the outermost); the sequence repeats after its last entry.
    public static TextMarkerStyle MarkerFor(ContentsListKind kind, int level)
    {
        var styles = kind == ContentsListKind.Numbered ? NumberStyles : BulletStyles;
        return styles[(Math.Max(level, 1) - 1) % styles.Length];
    }

    public static ContentsListKind KindOf(List list) => list.MarkerStyle switch
    {
        TextMarkerStyle.Decimal or TextMarkerStyle.LowerLatin or TextMarkerStyle.UpperLatin
            or TextMarkerStyle.LowerRoman or TextMarkerStyle.UpperRoman => ContentsListKind.Numbered,
        _ => ContentsListKind.Bulleted,
    };

    // The kind of a line: None for a line outside every list.
    public static ContentsListKind KindOf(Paragraph paragraph) =>
        paragraph.Parent is ListItem { Parent: List list } ? KindOf(list) : ContentsListKind.None;

    // The paragraphs the selection touches, in document order. A selection that ends at the very start of a paragraph does not
    // include that paragraph (a full-line selection must not reach into the next line).
    public static IReadOnlyList<Paragraph> LinesOf(TextRange selection)
    {
        var found = new List<Paragraph>();
        var document = selection.Start.Parent is DependencyObject node ? FlowDocumentOf(node) : null;
        if (document is null)
        {
            return found;
        }

        foreach (var paragraph in Paragraphs(document.Blocks))
        {
            // The ends of a selection sit on insertion positions (inside the first Run), not on the paragraph's own tags.
            var first = paragraph.ContentStart.GetInsertionPosition(LogicalDirection.Forward);
            var last = paragraph.ContentEnd.GetInsertionPosition(LogicalDirection.Backward);
            if (last.CompareTo(selection.Start) < 0)
            {
                continue;
            }

            if (first.CompareTo(selection.End) > 0)
            {
                break;
            }

            var endsAtStart = !selection.IsEmpty && first.CompareTo(selection.End) == 0 && found.Count > 0;
            if (!endsAtStart)
            {
                found.Add(paragraph);
            }
        }

        return found;
    }

    private static FlowDocument? FlowDocumentOf(DependencyObject node)
    {
        for (var current = node; current is not null; current = LogicalTreeHelperParent(current))
        {
            if (current is FlowDocument document)
            {
                return document;
            }
        }

        return null;
    }

    private static DependencyObject? LogicalTreeHelperParent(DependencyObject node) =>
        System.Windows.LogicalTreeHelper.GetParent(node);

    private static IEnumerable<Paragraph> Paragraphs(BlockCollection blocks)
    {
        foreach (var block in blocks)
        {
            switch (block)
            {
                case Paragraph paragraph:
                    yield return paragraph;
                    break;
                case List list:
                    foreach (var item in list.ListItems)
                    {
                        foreach (var inner in Paragraphs(item.Blocks))
                        {
                            yield return inner;
                        }
                    }

                    break;
                case Section section:
                    foreach (var inner in Paragraphs(section.Blocks))
                    {
                        yield return inner;
                    }

                    break;
            }
        }
    }

    // ----- The commands -----

    // BulletedList / NumberedList: on lines that are all of the kind, take the list status away; otherwise make them that kind
    // (keeping the level of a line that already is in a list). True when the document changed.
    public static bool Toggle(RichTextBox editor, ContentsListKind kind)
    {
        var lines = LinesOf(editor.Selection);
        if (lines.Count == 0)
        {
            return false;
        }

        var remove = lines.All(line => KindOf(line) == kind);
        return Change(editor, lines, lineEntries =>
        {
            foreach (var entry in lineEntries)
            {
                if (remove)
                {
                    entry.Kind = ContentsListKind.None;
                    entry.Level = 0;
                    entry.Ordinal = null;
                }
                else if (entry.Kind != kind)
                {
                    entry.Level = entry.Kind == ContentsListKind.None ? 1 : entry.Level;
                    entry.Kind = kind;
                    entry.Ordinal = null;
                }
            }
        });
    }

    // Tab on list lines: one level deeper, under the line above at the line's own level. A line that cannot nest stays.
    public static bool Indent(RichTextBox editor)
    {
        var lines = LinesOf(editor.Selection);
        return Change(editor, lines, lineEntries =>
        {
            foreach (var entry in lineEntries.Where(e => e.Kind != ContentsListKind.None))
            {
                var above = entry.Previous;
                if (entry.Level < MaxLevel && above is { Kind: not ContentsListKind.None } && above.Level >= entry.Level)
                {
                    entry.Level++;
                    entry.Ordinal = null;
                }
            }
        });
    }

    // Shift+Tab on list lines: one level up; a first-level line leaves its list.
    public static bool Outdent(RichTextBox editor)
    {
        var lines = LinesOf(editor.Selection);
        return Change(editor, lines, lineEntries =>
        {
            foreach (var entry in lineEntries.Where(e => e.Kind != ContentsListKind.None))
            {
                entry.Ordinal = null;
                if (entry.Level > 1)
                {
                    entry.Level--;
                }
                else
                {
                    entry.Kind = ContentsListKind.None;
                    entry.Level = 0;
                }
            }
        });
    }

    // True when Tab (indent) or Shift+Tab (outdent) would do something: some selected line is a list line.
    public static bool HasListLine(TextRange selection) => LinesOf(selection).Any(line => KindOf(line) != ContentsListKind.None);

    // ----- The line model -----

    private sealed class Entry
    {
        public Block? Opaque { get; init; }

        public Paragraph? Paragraph { get; init; }

        public List<Block> Tail { get; } = [];

        public ContentsListKind Kind { get; set; }

        public int Level { get; set; }

        // The number the line had in its list; null when it has lost it (a changed line starts counting afresh).
        public int? Ordinal { get; set; }

        public Entry? Previous { get; set; }
    }

    private static bool Change(RichTextBox editor, IReadOnlyList<Paragraph> lines, Action<IEnumerable<Entry>> edit)
    {
        if (lines.Count == 0 || editor.Document is not { } document)
        {
            return false;
        }

        var firstTop = TopLevelBlock(lines[0], document);
        var lastTop = TopLevelBlock(lines[^1], document);
        if (firstTop is null || lastTop is null)
        {
            return false;
        }

        // The blocks from the first to the last touched one.
        var blocks = new List<Block>();
        for (var block = firstTop; block is not null; block = block.NextBlock)
        {
            blocks.Add(block);
            if (ReferenceEquals(block, lastTop))
            {
                break;
            }
        }

        var entries = new List<Entry>();
        foreach (var block in blocks)
        {
            Flatten(block, entries);
        }

        for (var i = 1; i < entries.Count; i++)
        {
            entries[i].Previous = entries[i - 1];
        }

        var selected = lines.ToHashSet();
        var before = entries.Select(e => (e.Kind, e.Level)).ToList();
        edit(entries.Where(e => e.Paragraph is not null && selected.Contains(e.Paragraph)));
        if (before.SequenceEqual(entries.Select(e => (e.Kind, e.Level))))
        {
            return false;
        }

        var selection = editor.Selection;
        var start = Anchor(selection.Start);
        var end = Anchor(selection.End);
        var after = lastTop.NextBlock;

        editor.BeginChange();
        try
        {
            Rebuild(document, blocks, entries, after);
        }
        finally
        {
            editor.EndChange();
        }

        if (Restore(start) is { } newStart && Restore(end) is { } newEnd)
        {
            editor.Selection.Select(newStart, newEnd);
        }

        return true;
    }

    private static Block? TopLevelBlock(Paragraph paragraph, FlowDocument document)
    {
        DependencyObject node = paragraph;
        while (node is not null)
        {
            var parent = System.Windows.LogicalTreeHelper.GetParent(node);
            if (ReferenceEquals(parent, document))
            {
                return node as Block;
            }

            node = parent!;
        }

        return null;
    }

    private static void Flatten(Block block, List<Entry> entries)
    {
        switch (block)
        {
            case Paragraph paragraph:
                entries.Add(new Entry { Paragraph = paragraph, Kind = ContentsListKind.None });
                break;
            case List list:
                FlattenList(list, 1, entries);
                break;
            default:
                entries.Add(new Entry { Opaque = block, Kind = ContentsListKind.None });
                break;
        }
    }

    private static void FlattenList(List list, int level, List<Entry> entries)
    {
        var kind = KindOf(list);
        var ordinal = list.StartIndex;
        foreach (var item in list.ListItems)
        {
            var entry = new Entry
            {
                Paragraph = item.Blocks.FirstBlock as Paragraph ?? new Paragraph(),
                Kind = kind,
                Level = level,
                Ordinal = ordinal++,
            };
            entries.Add(entry);
            var nested = new List<List>();
            foreach (var block in item.Blocks)
            {
                if (ReferenceEquals(block, entry.Paragraph))
                {
                    continue;
                }

                if (block is List inner)
                {
                    nested.Add(inner);
                }
                else
                {
                    entry.Tail.Add(block);
                }
            }

            foreach (var inner in nested)
            {
                FlattenList(inner, level + 1, entries);
            }
        }
    }

    private static void Rebuild(FlowDocument document, List<Block> blocks, List<Entry> entries, Block? after)
    {
        // Free every paragraph and tail block from its old parent, then drop the old top-level blocks.
        foreach (var entry in entries)
        {
            if (entry.Paragraph is { } paragraph)
            {
                Detach(paragraph);
            }

            foreach (var tail in entry.Tail)
            {
                Detach(tail);
            }

            if (entry.Opaque is { } opaque)
            {
                Detach(opaque);
            }
        }

        foreach (var block in blocks)
        {
            if (ReferenceEquals(block.Parent, document))
            {
                document.Blocks.Remove(block);
            }
        }

        void Place(Block block)
        {
            if (after is null)
            {
                document.Blocks.Add(block);
            }
            else
            {
                document.Blocks.InsertBefore(after, block);
            }
        }

        var stack = new List<(List List, ContentsListKind Kind, ListItem? Last)>();
        foreach (var entry in entries)
        {
            if (entry.Opaque is { } opaque)
            {
                stack.Clear();
                Place(opaque);
                continue;
            }

            var paragraph = entry.Paragraph!;
            if (entry.Kind == ContentsListKind.None)
            {
                stack.Clear();
                Place(paragraph);
                foreach (var tail in entry.Tail)
                {
                    Place(tail);
                }

                continue;
            }

            var level = Math.Clamp(Math.Min(entry.Level, stack.Count + 1), 1, MaxLevel);
            if (stack.Count > level)
            {
                stack.RemoveRange(level, stack.Count - level);
            }

            if (stack.Count == level && stack[^1].Kind != entry.Kind)
            {
                stack.RemoveAt(stack.Count - 1);
            }

            if (stack.Count < level)
            {
                var list = new List { MarkerStyle = MarkerFor(entry.Kind, level) };
                if (entry.Kind == ContentsListKind.Numbered && entry.Ordinal is > 1)
                {
                    list.StartIndex = entry.Ordinal.Value;
                }

                if (level == 1)
                {
                    Place(list);
                }
                else
                {
                    stack[^1].Last!.Blocks.Add(list);
                }

                stack.Add((list, entry.Kind, null));
            }

            var item = new ListItem();
            item.Blocks.Add(paragraph);
            foreach (var tail in entry.Tail)
            {
                item.Blocks.Add(tail);
            }

            stack[level - 1].List.ListItems.Add(item);
            stack[level - 1] = (stack[level - 1].List, stack[level - 1].Kind, item);
        }
    }

    private static void Detach(Block block)
    {
        switch (block.Parent)
        {
            case ListItem item:
                item.Blocks.Remove(block);
                break;
            case FlowDocument document:
                document.Blocks.Remove(block);
                break;
            case Section section:
                section.Blocks.Remove(block);
                break;
        }
    }

    // A selection end is remembered as its paragraph and its offset from the paragraph's start.
    private static (Paragraph Paragraph, int Offset)? Anchor(TextPointer pointer) =>
        pointer.Paragraph is { } paragraph ? (paragraph, paragraph.ContentStart.GetOffsetToPosition(pointer)) : null;

    private static TextPointer? Restore((Paragraph Paragraph, int Offset)? anchor) =>
        anchor is { } a ? a.Paragraph.ContentStart.GetPositionAtOffset(a.Offset) : null;
}
