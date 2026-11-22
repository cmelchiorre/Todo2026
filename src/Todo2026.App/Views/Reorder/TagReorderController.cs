using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using Todo2026.App.ViewModels;

namespace Todo2026.App.Views.Reorder;

// The feedback drawn over the tag bar while a badge is dragged (the card drag's feedback, ui-ux-specs 1.10): a translucent copy of
// the badge that follows the pointer, and a thin vertical accent line at the slot where the badge would land. It lives on the
// adorner layer, so every coordinate is in the tag bar's own coordinate space. It is never hit-tested and never draws outside the bar.
public sealed class TagDragAdorner : Adorner
{
    private readonly VisualBrush _ghost;
    private readonly Brush _accent;
    private readonly double _lineThickness;
    private readonly Size _size;
    private Point _ghostAt;
    private Rect _line = Rect.Empty;

    public TagDragAdorner(FrameworkElement bar, FrameworkElement sourceBadge)
        : base(bar)
    {
        IsHitTestVisible = false;
        ClipToBounds = true;

        _size = new Size(sourceBadge.ActualWidth, sourceBadge.ActualHeight);
        _ghost = new VisualBrush(sourceBadge)
        {
            Opacity = (double)bar.FindResource("Opacity.Ghost"),
            ViewboxUnits = BrushMappingMode.Absolute,
            Viewbox = new Rect(_size),
            Stretch = Stretch.Fill,
        };
        _accent = (Brush)bar.FindResource("Brush.Accent");
        _lineThickness = (double)bar.FindResource("Size.InsertionLine");
    }

    // Top left of the translucent copy, and the insertion line (Rect.Empty while the pointer is outside the bar: a drop there cancels).
    public Point GhostAt => _ghostAt;

    public Rect Line => _line;

    public void Update(Point ghostAt, double lineX, double lineTop, double lineHeight, bool showLine)
    {
        _ghostAt = ghostAt;
        _line = showLine ? new Rect(lineX - (_lineThickness / 2), lineTop, _lineThickness, lineHeight) : Rect.Empty;
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        drawingContext.DrawRectangle(_ghost, null, new Rect(_ghostAt, _size));
        if (!_line.IsEmpty)
        {
            drawingContext.DrawRoundedRectangle(_accent, null, _line, _lineThickness / 2, _lineThickness / 2);
        }
    }
}

// Drag to reorder the TAGs of an ITEM (ITEM-05, Order TAGs): press the body of a badge in the tag bar and drag it to the target
// position. The press takes the mouse capture on the bar; once the pointer has moved beyond the system drag distance the drag
// starts, and the pure TagSlot maths turn the pointer into a slot (row-aware, in reading order). A drop inside the bar reports
// (name, targetIndex) through onMove, only when the badge lands somewhere else. The controller never touches the data.
//
// While the drag lasts it dims the source badge, draws a translucent copy and an accent line at the slot on the adorner layer and
// shows the move cursor. A drag ends in one place, EndDrag, whatever ends it: a drop, a release outside the bar, Esc, a lost mouse
// capture, the bar unloading, a change of the badge list (a removal, an Undo), a restored draft (an Undo or Redo that leaves the
// badges as they are) or a dialog that opens.
// EndDrag removes every piece of the feedback, also when building or moving it throws: each piece is recorded on the drag as it is
// applied. The "x" of a badge is a button and never starts a drag.
public sealed class TagReorderController
{
    private readonly FrameworkElement _bar;
    private readonly ItemsControl _badges;
    private readonly Action<string, int> _onMove;
    private readonly Func<Point> _pointer;

    private readonly MouseButtonEventHandler _pressed;
    private readonly MouseEventHandler _moved;
    private readonly MouseButtonEventHandler _released;
    private readonly MouseEventHandler _lostCapture;
    private readonly RoutedEventHandler _unloaded;
    private readonly KeyEventHandler _keyDown;
    private readonly NotifyCollectionChangedEventHandler _listChanged;
    private readonly ItemPageViewModel? _page;
    private readonly EventHandler _draftRestored;
    private readonly PropertyChangedEventHandler _pageChanged;

    private Drag? _drag;

    // readPointer defaults to the mouse position relative to the bar; a test passes a scripted position (in the bar's coordinates).
    public TagReorderController(
        FrameworkElement bar, ItemsControl badges, Action<string, int> onMove, Func<Point>? readPointer = null, ItemPageViewModel? page = null)
    {
        _page = page;
        _bar = bar;
        _badges = badges;
        _onMove = onMove;
        _pointer = readPointer ?? (() => Mouse.GetPosition(bar));

        _pressed = OnPreviewMouseLeftButtonDown;
        _moved = OnMouseMove;
        _released = OnMouseLeftButtonUp;
        _lostCapture = OnLostMouseCapture;
        _unloaded = OnUnloaded;
        _keyDown = OnPreviewKeyDown;
        _listChanged = OnListChanged;
        _draftRestored = OnDraftRestored;
        _pageChanged = OnPageChanged;
        _badges.PreviewMouseLeftButtonDown += _pressed;
        _bar.MouseMove += _moved;
        _bar.MouseLeftButtonUp += _released;
        _bar.LostMouseCapture += _lostCapture;
        _bar.Unloaded += _unloaded;
    }

    // True from the moment the pointer has moved far enough until the badge is dropped or the drag is cancelled.
    public bool IsDragging => _drag is { Started: true };

    // Removes the handlers; an unfinished drag ends without moving anything.
    public void Detach()
    {
        _badges.PreviewMouseLeftButtonDown -= _pressed;
        _bar.MouseMove -= _moved;
        _bar.MouseLeftButtonUp -= _released;
        _bar.LostMouseCapture -= _lostCapture;
        _bar.Unloaded -= _unloaded;
        EndDrag();
    }

    private void OnPreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (_drag is not null || e.OriginalSource is not DependencyObject source)
        {
            return;
        }

        // The "x" (and anything else that is a button) keeps its own click.
        if (IsInsideButton(source) || ItemsControl.ContainerFromElement(_badges, source) is not FrameworkElement container
            || _badges.ItemContainerGenerator.ItemFromContainer(container) is not TagBadgeViewModel badge)
        {
            return;
        }

        // The press is recorded before anything is applied, so EndDrag can undo exactly what was applied when a later step throws.
        var drag = new Drag(badge.Name, container, _pointer(), Mouse.OverrideCursor);
        _drag = drag;
        try
        {
            if (_badges.Items is INotifyCollectionChanged items)
            {
                drag.Items = items;
                items.CollectionChanged += _listChanged;
            }

            // The page is watched for the whole press and drag: an Undo or Redo (the draft is replaced) or a dialog that opens ends it.
            if (_page is not null)
            {
                drag.Page = _page;
                _page.DraftRestored += _draftRestored;
                _page.PropertyChanged += _pageChanged;
            }

            drag.Captured = _bar.CaptureMouse();
        }
        catch
        {
            EndDrag();
            throw;
        }
    }

    private void OnMouseMove(object sender, MouseEventArgs e)
    {
        if (_drag is not { } drag)
        {
            return;
        }

        try
        {
            if (!drag.Started)
            {
                var moved = _pointer() - drag.Start;
                if (Math.Abs(moved.X) < SystemParameters.MinimumHorizontalDragDistance
                    && Math.Abs(moved.Y) < SystemParameters.MinimumVerticalDragDistance)
                {
                    return;
                }

                StartDrag(drag);
            }

            UpdateFeedback();
        }
        catch
        {
            EndDrag();
            throw;
        }
    }

    private void OnMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        var drag = _drag;
        if (drag is null)
        {
            return;
        }

        // Where the badge is now, read from its name: a drop is decided from the list as it is at this moment, and only inside the bar.
        var source = drag.Started ? IndexOfBadge(drag.Name) : -1;
        var pointer = _pointer();
        var target = source < 0 || !Bounds().Contains(pointer) ? null : TargetIndex(pointer, source);
        EndDrag();
        if (target is { } index && index != source)
        {
            _onMove(drag.Name, index);
        }
    }

    // The mouse capture was taken away (a dialog, another window, the system): the drag ends with no change.
    private void OnLostMouseCapture(object sender, MouseEventArgs e) => EndDrag();

    private void OnUnloaded(object sender, RoutedEventArgs e) => EndDrag();

    // The badge list changed while a badge is dragged (an Undo or Redo, a removal): the drag ends without moving anything.
    private void OnListChanged(object? sender, NotifyCollectionChangedEventArgs e) => EndDrag();

    // A page Undo or Redo replaced the draft under the drag, even if the badges look the same: the drag ends without moving anything.
    private void OnDraftRestored(object? sender, EventArgs e) => EndDrag();

    // A dialog opened (a shortcut works during a drag): the drag ends without moving anything (ui-ux-specs 1.10).
    private void OnPageChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ItemPageViewModel.IsDialogOpen) && _page is { IsDialogOpen: true })
        {
            EndDrag();
        }
    }

    // Esc cancels the drag with no change and no history step; the key is consumed, so the ITEM PAGE does not close
    // (ui-ux-specs 1.10: that first Esc is consumed by the drag).
    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Escape || !IsDragging)
        {
            return;
        }

        e.Handled = true;
        EndDrag();
    }

    // Applies the drag's global state one piece at a time and records each on the drag as it is applied.
    private void StartDrag(Drag drag)
    {
        drag.Started = true;
        Mouse.OverrideCursor = Cursors.SizeAll;
        drag.CursorOverridden = true;

        drag.ContainerOpacity = drag.Container.Opacity;
        drag.Container.Opacity = (double)_bar.FindResource("Opacity.Dragged");
        drag.Dimmed = true;

        var origin = drag.Container.TranslatePoint(new Point(0, 0), _bar);
        drag.GrabOffset = drag.Start - origin;
        if (AdornerLayer.GetAdornerLayer(_bar) is { } layer)
        {
            drag.Layer = layer;
            drag.Adorner = new TagDragAdorner(_bar, drag.Container);
            layer.Add(drag.Adorner);
        }

        if (Window.GetWindow(_bar) is { } window)
        {
            drag.Window = window;
            window.PreviewKeyDown += _keyDown;
        }
    }

    // The single exit of every drag, and of a press that never became one.
    private void EndDrag()
    {
        var drag = _drag;
        _drag = null;
        if (drag is null)
        {
            return;
        }

        if (drag.Items is not null)
        {
            drag.Items.CollectionChanged -= _listChanged;
        }

        if (drag.Page is not null)
        {
            drag.Page.DraftRestored -= _draftRestored;
            drag.Page.PropertyChanged -= _pageChanged;
        }

        if (drag.Adorner is not null)
        {
            drag.Layer?.Remove(drag.Adorner);
        }

        if (drag.Dimmed)
        {
            drag.Container.Opacity = drag.ContainerOpacity;
        }

        if (drag.CursorOverridden)
        {
            Mouse.OverrideCursor = drag.PreviousCursor;
        }

        if (drag.Window is not null)
        {
            drag.Window.PreviewKeyDown -= _keyDown;
        }

        // Last: giving the capture back raises LostMouseCapture, which finds no drag.
        if (drag.Captured && _bar.IsMouseCaptured)
        {
            _bar.ReleaseMouseCapture();
        }
    }

    // Moves the ghost and the insertion line to the current pointer; the line is hidden while the pointer is outside the bar.
    private void UpdateFeedback()
    {
        if (_drag is not { Adorner: { } adorner } drag)
        {
            return;
        }

        var pointer = _pointer();
        var rectangles = BadgeRectangles();
        if (rectangles.Count == 0)
        {
            return;
        }

        var (x, top, height) = TagSlot.Line(rectangles, pointer.X, pointer.Y);
        adorner.Update(pointer - drag.GrabOffset, x, top, height, Bounds().Contains(pointer));
    }

    // The index the dragged badge would occupy for the pointer, or null when the layout is not complete.
    private int? TargetIndex(Point pointer, int sourceIndex)
    {
        var rectangles = BadgeRectangles();
        if (rectangles.Count == 0 || rectangles.Count != _badges.Items.Count)
        {
            return null;
        }

        return TagSlot.Compute(rectangles, pointer.X, pointer.Y, sourceIndex).TargetIndex;
    }

    private Rect Bounds() => new(0, 0, _bar.ActualWidth, _bar.ActualHeight);

    // The current position of a badge in the list, found from its name; -1 when it is not listed.
    private int IndexOfBadge(string name)
    {
        for (var i = 0; i < _badges.Items.Count; i++)
        {
            if (_badges.Items[i] is TagBadgeViewModel badge && badge.Name == name)
            {
                return i;
            }
        }

        return -1;
    }

    // Left, top, width and height of every badge in the bar's coordinates; empty when a badge has no container yet.
    private List<(double Left, double Top, double Width, double Height)> BadgeRectangles()
    {
        var rectangles = new List<(double Left, double Top, double Width, double Height)>(_badges.Items.Count);
        for (var i = 0; i < _badges.Items.Count; i++)
        {
            if (_badges.ItemContainerGenerator.ContainerFromIndex(i) is not FrameworkElement container)
            {
                return [];
            }

            var origin = container.TranslatePoint(new Point(0, 0), _bar);
            rectangles.Add((origin.X, origin.Y, container.ActualWidth, container.ActualHeight));
        }

        return rectangles;
    }

    // True when the element is, or sits inside, a button of the badge (the "x").
    private bool IsInsideButton(DependencyObject element)
    {
        for (var node = element; node is not null && !ReferenceEquals(node, _badges); node = ParentOf(node))
        {
            if (node is ButtonBase)
            {
                return true;
            }
        }

        return false;
    }

    private static DependencyObject? ParentOf(DependencyObject node) =>
        node is Visual or System.Windows.Media.Media3D.Visual3D ? VisualTreeHelper.GetParent(node) : LogicalTreeHelper.GetParent(node);

    // Everything one drag has put in place and must take away again. A press that has not moved far enough holds only the list
    // subscription and the capture.
    private sealed class Drag(string name, FrameworkElement container, Point start, Cursor? previousCursor)
    {
        public string Name { get; } = name;

        public FrameworkElement Container { get; } = container;

        public Point Start { get; } = start;

        public Cursor? PreviousCursor { get; } = previousCursor;

        public bool Started { get; set; }

        public bool Captured { get; set; }

        public INotifyCollectionChanged? Items { get; set; }

        public ItemPageViewModel? Page { get; set; }

        public bool CursorOverridden { get; set; }

        public bool Dimmed { get; set; }

        public double ContainerOpacity { get; set; } = 1;

        public Vector GrabOffset { get; set; }

        public AdornerLayer? Layer { get; set; }

        public TagDragAdorner? Adorner { get; set; }

        public Window? Window { get; set; }
    }
}
