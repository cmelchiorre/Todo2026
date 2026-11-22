using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;

namespace Todo2026.App.Views.Reorder;

// RED skeleton: the feedback of a badge drag; implemented in the GREEN step.
public sealed class TagDragAdorner(UIElement adorned) : Adorner(adorned);

// RED skeleton: the pointer-capture drag of the tag bar badges; implemented in the GREEN step.
public sealed class TagReorderController
{
    private readonly FrameworkElement _bar;
    private readonly ItemsControl _badges;
    private readonly Action<string, int> _onMove;
    private readonly Func<Point> _pointer;

    public TagReorderController(FrameworkElement bar, ItemsControl badges, Action<string, int> onMove, Func<Point>? readPointer = null)
    {
        _bar = bar;
        _badges = badges;
        _onMove = onMove;
        _pointer = readPointer ?? (() => default);
    }

    public bool IsDragging => _bar is null || _badges is null || _onMove is null || _pointer is null;

    public void Detach() => _ = _bar;

    public void Cancel() => _ = _bar;
}
