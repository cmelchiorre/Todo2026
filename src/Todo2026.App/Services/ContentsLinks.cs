using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;

namespace Todo2026.App.Services;

// Embedded links of the Contents editor (ITEM-06; architectural-decisions 1.4: a link is a Hyperlink whose caption is its inline
// content and whose target is NavigateUri). Find the link at the selection, insert a new one over the selection, replace an
// existing one in place, find the link under a point. Nothing in this class opens a link: the editor view's Ctrl+Click (and a
// plain click in read-only mode) hands TargetOf(link) to the page's OpenLinkCommand (D-03, ITEM-18).
//
// The target is always read and written as typed: NavigateUri.OriginalString, never AbsoluteUri or LocalPath, which re-encode a
// path with spaces and treat '#' as a fragment (research Anti-Patterns). The opener receives that same text.
public static partial class ContentsLinks
{
    // A line break in a selection becomes one space in a caption (Edit ITEM Contents 3a).
    [GeneratedRegex(@"\s*[\r\n]+\s*")]
    private static partial Regex LineBreaks();

    // The Hyperlink the position sits in (the caret inside its caption), or null.
    public static Hyperlink? FindLink(TextPointer position)
    {
        ArgumentNullException.ThrowIfNull(position);
        var element = position.Parent as TextElement;
        while (element is not null and not Hyperlink)
        {
            element = element.Parent as TextElement;
        }

        return element as Hyperlink;
    }

    // The Hyperlink under a point of the editor (in the editor's own coordinates), or null. snapToText is false on purpose: snapping
    // resolves a point in the empty area right of a line that ends with a link to that link (research Pattern 6, D-25), and a
    // click there must not open anything. A point outside any text gives no position at all.
    //
    // A hover or click lookup must never crash the app: while the editor is detached from its window, or its template and text view
    // are being rebuilt (page closing, layout pass in progress), GetPositionFromPoint throws InvalidOperationException ("the
    // specified Visual is not a descendant of this Visual", or "TextView is not valid"). Then there is no link under the point.
    public static Hyperlink? LinkAt(RichTextBox editor, Point point)
    {
        ArgumentNullException.ThrowIfNull(editor);
        if (!editor.IsLoaded || PresentationSource.FromVisual(editor) is null)
        {
            return null;
        }

        TextPointer? position;
        try
        {
            position = editor.GetPositionFromPoint(point, snapToText: false);
        }
        catch (InvalidOperationException)
        {
            return null;
        }

        return position is null ? null : FindLink(position);
    }

    // The link a selection stands for (Edit ITEM Contents 3b): the link the selection starts in or right before, or the first
    // link whose start the selection spans. Null means the selection is plain text (3a).
    public static Hyperlink? FindLink(TextSelection selection)
    {
        ArgumentNullException.ThrowIfNull(selection);
        if (FindLink(selection.Start) is { } inside)
        {
            return inside;
        }

        if (selection.Start.GetAdjacentElement(LogicalDirection.Forward) is Hyperlink before)
        {
            return before;
        }

        if (selection.IsEmpty)
        {
            return null;
        }

        for (var pointer = selection.Start; pointer is not null && pointer.CompareTo(selection.End) < 0;
             pointer = pointer.GetNextContextPosition(LogicalDirection.Forward))
        {
            if (pointer.GetPointerContext(LogicalDirection.Forward) == TextPointerContext.ElementStart
                && pointer.GetAdjacentElement(LogicalDirection.Forward) is Hyperlink spanned)
            {
                return spanned;
            }
        }

        return null;
    }

    // The caption of an existing link, read from its own content range.
    public static string CaptionOf(Hyperlink link)
    {
        ArgumentNullException.ThrowIfNull(link);
        return new TextRange(link.ContentStart, link.ContentEnd).Text;
    }

    // The target as it was typed.
    public static string TargetOf(Hyperlink link)
    {
        ArgumentNullException.ThrowIfNull(link);
        return link.NavigateUri?.OriginalString ?? "";
    }

    // The selected text as the caption of a new link: line breaks and the white space around them become one space.
    public static string SelectedCaption(TextSelection selection)
    {
        ArgumentNullException.ThrowIfNull(selection);
        return LineBreaks().Replace(selection.Text, " ").Trim();
    }

    // Replaces the selection by a new link and puts the caret after it. One change block, so the editor sees one unit.
    public static Hyperlink Insert(RichTextBox editor, string caption, string target)
    {
        ArgumentNullException.ThrowIfNull(editor);
        editor.BeginChange();
        try
        {
            var selection = editor.Selection;
            if (!selection.IsEmpty)
            {
                selection.Text = "";
            }

            var link = new Hyperlink(new Run(caption), selection.Start) { NavigateUri = new Uri(target, UriKind.RelativeOrAbsolute) };
            PlaceCaretAfter(editor, link);
            return link;
        }
        finally
        {
            editor.EndChange();
        }
    }

    // Edits a link in place: same position, same element, new target and one Run of the new caption.
    public static void Replace(RichTextBox editor, Hyperlink link, string caption, string target)
    {
        ArgumentNullException.ThrowIfNull(editor);
        ArgumentNullException.ThrowIfNull(link);
        editor.BeginChange();
        try
        {
            link.NavigateUri = new Uri(target, UriKind.RelativeOrAbsolute);
            link.Inlines.Clear();
            link.Inlines.Add(new Run(caption));
            PlaceCaretAfter(editor, link);
        }
        finally
        {
            editor.EndChange();
        }
    }

    // Typing right after a link must continue outside it (research Pitfall 6): the caret goes to the next insertion position after
    // the link's end tag.
    private static void PlaceCaretAfter(RichTextBox editor, Hyperlink link) =>
        editor.CaretPosition = link.ElementEnd.GetNextInsertionPosition(LogicalDirection.Forward) ?? link.ElementEnd;
}
