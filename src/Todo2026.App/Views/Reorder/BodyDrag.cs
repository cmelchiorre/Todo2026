using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace Todo2026.App.Views.Reorder;

// Starts a reorder drag from the body of a list item (ui-ux-specs 1.10), not only from its grip. A press on the body is only
// remembered; once the pointer moves beyond the system drag distance, this takes the mouse capture on the item's grip and raises
// the grip's own DragStarted, DragDelta and DragCompleted, so the reorder controller treats both ways of dragging alike. A press
// on a button never starts a drag, and neither does an item whose grip is hidden (filtered results) or disabled (read-only page).
public sealed class BodyDrag
{
    private readonly ItemsControl _list;
    private readonly ModifierKeys _blockingModifiers;

    private Thumb? _pressed;
    private Point _origin;
    private Thumb? _dragged;

    // A press with any of the blocking modifiers held is left to its own gesture.
    public BodyDrag(ItemsControl list, ModifierKeys blockingModifiers = ModifierKeys.None)
    {
        _list = list;
        _blockingModifiers = blockingModifiers;
        _list.PreviewMouseLeftButtonDown += OnDown;
        _list.PreviewMouseMove += OnMove;
        _list.PreviewMouseLeftButtonUp += OnUp;
    }

    public void Detach()
    {
        _list.PreviewMouseLeftButtonDown -= OnDown;
        _list.PreviewMouseMove -= OnMove;
        _list.PreviewMouseLeftButtonUp -= OnUp;
        _pressed = null;
    }

    // Remembers a press that may become a drag. The position is in the list's coordinates.
    public void Press(DependencyObject source, Point position)
    {
        _pressed = null;
        if (_dragged is not null || IsOnControl(source) || _list.ContainerFromElement(source) is not { } container)
        {
            return;
        }

        if (FindGrip(container) is { IsVisible: true, IsEnabled: true } grip)
        {
            _pressed = grip;
            _origin = position;
        }
    }

    public void Move(Point position, bool leftButtonDown)
    {
        if (_dragged is not null)
        {
            _dragged.RaiseEvent(new DragDeltaEventArgs(position.X - _origin.X, position.Y - _origin.Y));
            return;
        }

        if (_pressed is not { } grip)
        {
            return;
        }

        if (!leftButtonDown)
        {
            _pressed = null;
            return;
        }

        if (Math.Abs(position.X - _origin.X) < SystemParameters.MinimumHorizontalDragDistance
            && Math.Abs(position.Y - _origin.Y) < SystemParameters.MinimumVerticalDragDistance)
        {
            return;
        }

        _pressed = null;
        if (!grip.IsVisible || !grip.IsEnabled || !grip.CaptureMouse())
        {
            return;
        }

        _dragged = grip;
        grip.LostMouseCapture += OnLostCapture;
        grip.RaiseEvent(new DragStartedEventArgs(0, 0));
    }

    // True when the release ended a drag.
    public bool Release()
    {
        _pressed = null;
        if (_dragged is not { } grip)
        {
            return false;
        }

        Complete(grip, canceled: false);
        grip.ReleaseMouseCapture();
        return true;
    }

    private void OnDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 1 && (Keyboard.Modifiers & _blockingModifiers) == 0 && e.OriginalSource is DependencyObject source)
        {
            Press(source, e.GetPosition(_list));
        }
        else
        {
            _pressed = null;
        }
    }

    private void OnMove(object sender, MouseEventArgs e) => Move(e.GetPosition(_list), e.LeftButton == MouseButtonState.Pressed);

    private void OnUp(object sender, MouseButtonEventArgs e) => e.Handled |= Release();

    // The capture was taken away (the controller cancelled, or another window): the drag ends without a drop.
    private void OnLostCapture(object sender, MouseEventArgs e)
    {
        if (ReferenceEquals(e.OriginalSource, _dragged))
        {
            Complete(_dragged!, canceled: true);
        }
    }

    private void Complete(Thumb grip, bool canceled)
    {
        _dragged = null;
        grip.LostMouseCapture -= OnLostCapture;
        grip.RaiseEvent(new DragCompletedEventArgs(0, 0, canceled));
    }

    // True for a button or the grip itself (the grip drags on its own), or anything inside one.
    private bool IsOnControl(DependencyObject source)
    {
        for (var node = source; node is not null && !ReferenceEquals(node, _list); node = ParentOf(node))
        {
            if (node is ButtonBase or Thumb)
            {
                return true;
            }
        }

        return false;
    }

    private static DependencyObject? ParentOf(DependencyObject node) =>
        node is Visual ? VisualTreeHelper.GetParent(node) : LogicalTreeHelper.GetParent(node);

    private static Thumb? FindGrip(DependencyObject parent)
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            if ((child as Thumb ?? FindGrip(child)) is { } grip)
            {
                return grip;
            }
        }

        return null;
    }
}
