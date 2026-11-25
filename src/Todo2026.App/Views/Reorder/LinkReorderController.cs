using System.Windows;
using System.Windows.Controls;
using Todo2026.App.ViewModels;

namespace Todo2026.App.Views.Reorder;

// RED skeleton (plan 05-06 Task 1): the drag of a LINK row is not implemented yet.
public sealed class LinkReorderController(
    ScrollViewer scroller, ItemsControl rows, Action<int, int> onMove, Func<Point>? readPointer = null, ItemPageViewModel? page = null)
{
    private object? _drag = scroller is null || rows is null || onMove is null || readPointer is null || page is null ? null : null;

    public bool IsDragging => _drag is not null;

    public void Detach() => _drag = null;
}
