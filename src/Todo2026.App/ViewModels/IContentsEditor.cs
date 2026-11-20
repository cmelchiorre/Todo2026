namespace Todo2026.App.ViewModels;

// The Contents editor as the ITEM PAGE view model sees it. The seam keeps the view model testable without a RichTextBox
// (plan 04-08 adds the link members). Two implementations exist: the view and the test fake.
public interface IContentsEditor
{
    // The stored string of the document now (canonical "" when empty). Costly (XamlWriter.Save, 17-557 ms in the spike),
    // so the page asks for it on demand, never per keystroke.
    string Serialize();
}
