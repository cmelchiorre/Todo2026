namespace Todo2026.App.ViewModels;

// What the link dialog needs to know about the selection of the editor: the caption and target to prefill, whether the selection
// is an embedded link already (3b) or a new one (3a), and the view's own handle of that link. The view model never inspects it.
public sealed record LinkContext(string Caption, string Target, bool IsExisting, object? Handle);

// The Contents editor as the ITEM PAGE view model sees it. The seam keeps the view model testable without a RichTextBox.
// Two implementations exist: the view and the test fake.
public interface IContentsEditor
{
    // The stored string of the document now (canonical "" when empty). Costly (XamlWriter.Save, 17-557 ms in the spike),
    // so the page asks for it on demand, never per keystroke.
    string Serialize();

    // The embedded link at the selection (existing), or the selected text as the caption of a new one.
    LinkContext GetLinkContext();

    // Puts the confirmed link in the document: replaces the existing link in place, or the selection by a new link. The edit is
    // not an edit of the USER's typing: it never marks the Contents dirty (the page records the link as its own step).
    void ApplyLink(LinkContext context, string caption, string target);
}
