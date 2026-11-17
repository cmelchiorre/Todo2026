using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Threading;

namespace Todo2026.App.Views;

// Makes the button that anchors a Popup open and close it (D-07, research Pitfall 7). A Popup with StaysOpen=false closes on the
// mouse press outside it, and a press on its own anchor is such a press: the same click then reaches the anchor and would open the
// popup again. The toggle remembers that the popup was closed by a press on the anchor and ignores the click that completes it.
public sealed class PopupAnchorToggle
{
    private readonly Popup _popup;
    private bool _ignoreNextClick;

    public PopupAnchorToggle(Popup popup, ButtonBase anchor)
    {
        _popup = popup;
        anchor.Click += (_, _) => OnAnchorClick();
        popup.Closed += (_, _) => NotePopupClosed(anchor.IsMouseOver && Mouse.LeftButton == MouseButtonState.Pressed);

        // The press that closed the popup may be released somewhere else: then no click follows, and the next real click must work.
        anchor.MouseLeave += (_, _) => _ignoreNextClick = false;
        anchor.PreviewMouseLeftButtonUp += (_, _) =>
            anchor.Dispatcher.BeginInvoke(DispatcherPriority.Input, () => _ignoreNextClick = false);
    }

    // The popup just closed; true when the pointer is pressing the anchor, so the click that follows is the closing click.
    public void NotePopupClosed(bool pointerIsPressingTheAnchor) => _ignoreNextClick = pointerIsPressingTheAnchor;

    // A click on the anchor: it opens a closed popup and closes an open one, except the click that has just closed it.
    public void OnAnchorClick()
    {
        if (_ignoreNextClick)
        {
            _ignoreNextClick = false;
            return;
        }

        _popup.IsOpen = !_popup.IsOpen;
    }
}
