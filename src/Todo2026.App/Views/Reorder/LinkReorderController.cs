using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Todo2026.App.ViewModels;

namespace Todo2026.App.Views.Reorder;

// The feedback drawn over the Links list while a LINK row is dragged (the card drag's feedback, ui-ux-specs 1.10, D-07): a
// translucent copy of the row that follows the pointer, and a thin horizontal accent line at the slot where the row would land. It
// lives on the scroller's adorner layer, so every coordinate is in the scroller's own space. It is never hit-tested and never draws
// outside the list. Unlike the card adorner, the line can be hidden: a release outside the list cancels, so no slot is offered there.
public sealed class LinkDragAdorner : Adorner
{
    private readonly VisualBrush _ghost;
    private readonly Brush _accent;
    private readonly double _lineThickness;
    private readonly double _left;
    private readonly Size _size;

    public LinkDragAdorner(ScrollViewer scroller, FrameworkElement sourceRow)
        : base(scroller)
    {
        IsHitTestVisible = false;
        ClipToBounds = true;

        _size = new Size(sourceRow.ActualWidth, sourceRow.ActualHeight);
        _left = sourceRow.TranslatePoint(new Point(0, 0), scroller).X;
        _ghost = new VisualBrush(sourceRow)
        {
            Opacity = (double)scroller.FindResource("Opacity.Ghost"),
            ViewboxUnits = BrushMappingMode.Absolute,
            Viewbox = new Rect(_size),
            Stretch = Stretch.Fill,
        };
        _accent = (Brush)scroller.FindResource("Brush.Accent");
        _lineThickness = (double)scroller.FindResource("Size.InsertionLine");
    }

    // Top of the translucent copy.
    public double GhostTop { get; private set; }

    // The insertion line, or Rect.Empty while the pointer is outside the list.
    public Rect Line { get; private set; } = Rect.Empty;

    public void Update(double ghostTop, double lineY, bool showLine)
    {
        GhostTop = ghostTop;
        Line = showLine ? new Rect(_left, lineY - (_lineThickness / 2), _size.Width, _lineThickness) : Rect.Empty;
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        drawingContext.DrawRectangle(_ghost, null, new Rect(new Point(_left, GhostTop), _size));
        if (!Line.IsEmpty)
        {
            drawingContext.DrawRoundedRectangle(_accent, null, Line, _lineThickness / 2, _lineThickness / 2);
        }
    }
}

// Drag to reorder the LINKs of an ITEM (ITEM-17, Order LINKS, EditItem.MoveLink, D-07): one controller for all rows of the Links
// list. Each row's grip is a Thumb that takes the mouse capture itself and raises DragStarted, DragDelta and DragCompleted, which
// bubble up to the rows. The controller turns the pointer into a target index with the pure InsertionSlot maths (the card list's
// vertical geometry) and reports (from, target) through onMove, only when the LINK lands somewhere else. It never touches the data.
//
// While the drag lasts it dims the source row, draws a translucent copy and an accent insertion line on the scroller's adorner
// layer, shows the move cursor and scrolls the list near its top and bottom edges. A drag ends in one place, EndDrag, whatever ends
// it: a drop, a release outside the list, Esc (consumed), a cancelled completion (a lost mouse capture), the list unloading, a change
// of the rows, a restored draft (a page Undo or Redo that leaves the rows as they are) or a dialog that opens. Only a drop inside the
// list moves anything. EndDrag removes every piece of the feedback, also when building or moving it throws: each piece is recorded
// on the drag as it is applied. A page opened for viewing starts no drag; the pencil and the caption are buttons, never a grip.
public sealed class LinkReorderController
{
    private static readonly TimeSpan TickInterval = TimeSpan.FromMilliseconds(16);

    // The caption button of a row (EditItem.OpenLink): where the focus goes when a grip drag starts in a text field.
    private const string CaptionButtonId = "ItemPage.Link.Open";

    private readonly ScrollViewer _scroller;
    private readonly ItemsControl _rows;
    private readonly Action<int, int> _onMove;
    private readonly Func<Point> _pointer;
    private readonly ItemPageViewModel? _page;

    private readonly DragStartedEventHandler _started;
    private readonly DragDeltaEventHandler _delta;
    private readonly DragCompletedEventHandler _completed;
    private readonly RoutedEventHandler _unloaded;
    private readonly EventHandler _tick;
    private readonly NotifyCollectionChangedEventHandler _listChanged;
    private readonly KeyEventHandler _keyDown;
    private readonly EventHandler _draftRestored;
    private readonly PropertyChangedEventHandler _pageChanged;

    private readonly BodyDrag _body;

    private Drag? _drag;

    // readPointer defaults to the mouse position relative to the scroller; a test passes a scripted position. The page, when given,
    // is watched during a drag (an Undo or Redo, a dialog that opens) and a read-only page starts no drag.
    public LinkReorderController(
        ScrollViewer scroller, ItemsControl rows, Action<int, int> onMove, Func<Point>? readPointer = null, ItemPageViewModel? page = null)
    {
        _scroller = scroller;
        _rows = rows;
        _onMove = onMove;
        _page = page;
        _pointer = readPointer ?? (() => Mouse.GetPosition(scroller));

        _started = OnDragStarted;
        _delta = OnDragDelta;
        _completed = OnDragCompleted;
        _unloaded = OnUnloaded;
        _tick = OnTick;
        _listChanged = OnListChanged;
        _keyDown = OnPreviewKeyDown;
        _draftRestored = OnDraftRestored;
        _pageChanged = OnPageChanged;
        _rows.AddHandler(Thumb.DragStartedEvent, _started);
        _rows.AddHandler(Thumb.DragDeltaEvent, _delta);
        _rows.AddHandler(Thumb.DragCompletedEvent, _completed);
        _rows.Unloaded += _unloaded;
        _body = new BodyDrag(_rows, ModifierKeys.Control);
    }

    // True from DragStarted until the row is dropped or the drag is cancelled.
    public bool IsDragging => _drag is not null;

    // The drag that starts on the body of an item rather than on its grip.
    public BodyDrag Body => _body;

    // Removes the handlers; an unfinished drag ends without moving anything.
    public void Detach()
    {
        _rows.RemoveHandler(Thumb.DragStartedEvent, _started);
        _rows.RemoveHandler(Thumb.DragDeltaEvent, _delta);
        _rows.RemoveHandler(Thumb.DragCompletedEvent, _completed);
        _rows.Unloaded -= _unloaded;
        _body.Detach();
        CancelActiveDrag();
    }

    private void OnDragStarted(object sender, DragStartedEventArgs e)
    {
        if (e.OriginalSource is not Thumb { DataContext: LinkRowViewModel row } thumb)
        {
            return;
        }

        // A page opened for viewing (the grip is disabled there too) or an open dialog starts no drag; the Thumb drops its capture.
        var sourceIndex = _rows.Items.IndexOf(row);
        if (sourceIndex < 0 || _page is { IsReadOnly: true } or { IsDialogOpen: true })
        {
            thumb.CancelDrag();
            return;
        }

        CancelActiveDrag();
        MoveFocusOffTextField(sourceIndex);

        // The drag is assigned before any state is applied, so EndDrag can undo exactly what was applied when a later step throws.
        var drag = new Drag(row, thumb, Mouse.OverrideCursor);
        _drag = drag;
        try
        {
            ApplyDragState(drag, sourceIndex);
            UpdateFeedback();
        }
        catch
        {
            CancelActiveDrag();
            throw;
        }
    }

    // D-30 (Phase 5 UAT observation, UI-07): pressing a grip does not move the keyboard focus, so a caret left in a text field of the
    // page (Title, Description, tag entry, Contents) stayed there and Ctrl+Z, after the drop, went to the field instead of undoing
    // the move (ui-ux-specs 2.1: a focused text field keeps Ctrl+Z). When the drag starts while such a field has the focus, the
    // focus moves to the dragged row's caption button. The field loses it, its visit ends and its typing is committed as its own
    // page step before the "Move LINK" step. Best effort: with no such field, or no caption button, nothing moves.
    private void MoveFocusOffTextField(int sourceIndex)
    {
        if (Keyboard.FocusedElement is not TextBoxBase field
            || AncestorOf<ItemPageView>(_scroller) is not { } itemPage
            || !itemPage.IsAncestorOf(field)
            || _rows.ItemContainerGenerator.ContainerFromIndex(sourceIndex) is not { } container
            || FindCaptionButton(container) is not { } caption)
        {
            return;
        }

        Keyboard.Focus(caption);
    }

    private static T? AncestorOf<T>(DependencyObject start)
        where T : DependencyObject
    {
        for (var node = VisualTreeHelper.GetParent(start); node is not null; node = VisualTreeHelper.GetParent(node))
        {
            if (node is T found)
            {
                return found;
            }
        }

        return null;
    }

    private static ButtonBase? FindCaptionButton(DependencyObject parent)
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            if (child is ButtonBase button && AutomationProperties.GetAutomationId(button) == CaptionButtonId)
            {
                return button;
            }

            if (FindCaptionButton(child) is { } nested)
            {
                return nested;
            }
        }

        return null;
    }

    private void OnDragDelta(object sender, DragDeltaEventArgs e) => UpdateFeedbackOrCancel();

    private void OnTick(object? sender, EventArgs e) => UpdateFeedbackOrCancel();

    // A failure while moving the feedback ends the drag through the single cleanup and then surfaces.
    private void UpdateFeedbackOrCancel()
    {
        try
        {
            UpdateFeedback();
        }
        catch
        {
            CancelActiveDrag();
            throw;
        }
    }

    private void OnDragCompleted(object sender, DragCompletedEventArgs e)
    {
        var drag = _drag;
        if (drag is null)
        {
            // Nothing is being dragged: the drag was cancelled or has already ended.
            return;
        }

        // A cancelled completion (a lost mouse capture) moves nothing, and neither does a release outside the list. The source is
        // read from the rows at this moment.
        var source = e.Canceled ? -1 : _rows.Items.IndexOf(drag.Row);
        var pointer = source < 0 ? default : _pointer();
        var target = source < 0 || !IsInside(pointer) ? null : TargetIndex(source, pointer);
        EndDrag();
        if (target is { } index && index != source)
        {
            _onMove(source, index);
        }
    }

    private void OnUnloaded(object sender, RoutedEventArgs e) => CancelActiveDrag();

    // The rows changed while one is dragged (an Undo or Redo, an add, an edit): the drag ends without moving anything.
    private void OnListChanged(object? sender, NotifyCollectionChangedEventArgs e) => CancelActiveDrag();

    // A page Undo or Redo replaced the draft under the drag, even if the rows look the same: the drag ends without moving anything.
    private void OnDraftRestored(object? sender, EventArgs e) => CancelActiveDrag();

    // A dialog opened (a shortcut works during a drag): the drag ends without moving anything (ui-ux-specs 1.10).
    private void OnPageChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ItemPageViewModel.IsDialogOpen) && _page is { IsDialogOpen: true })
        {
            CancelActiveDrag();
        }
    }

    // Esc while dragging (EditItem.MoveLink) cancels with no change and no step; the key is consumed, so EditItem.Close never sees
    // it and the ITEM PAGE stays open (ui-ux-specs 1.10: that first Esc is consumed by the drag).
    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Escape || _drag is null)
        {
            return;
        }

        e.Handled = true;
        CancelActiveDrag();
    }

    // Ends the running drag without moving anything: the feedback goes at once, then the Thumb is told to drop its capture. The
    // DragCompleted(cancelled) it then raises finds no drag and is ignored.
    private void CancelActiveDrag()
    {
        var drag = _drag;
        if (drag is null)
        {
            return;
        }

        EndDrag();
        drag.Thumb.CancelDrag();
        if (drag.Thumb.IsMouseCaptured)
        {
            drag.Thumb.ReleaseMouseCapture();
        }
    }

    // Applies the drag's state one piece at a time and records each piece on the drag as it is applied, so EndDrag takes away
    // exactly what is in place, however far this got before something threw.
    private void ApplyDragState(Drag drag, int sourceIndex)
    {
        Mouse.OverrideCursor = Cursors.SizeAll;
        drag.CursorOverridden = true;

        if (_rows.Items is INotifyCollectionChanged items)
        {
            drag.Items = items;
            items.CollectionChanged += _listChanged;
        }

        // The page is watched for the whole drag: an Undo or Redo (the draft is replaced) or a dialog that opens ends it.
        if (_page is not null)
        {
            drag.Page = _page;
            _page.DraftRestored += _draftRestored;
            _page.PropertyChanged += _pageChanged;
        }

        if (Window.GetWindow(_scroller) is { } window)
        {
            drag.Window = window;
            window.PreviewKeyDown += _keyDown;
        }

        if (_rows.ItemContainerGenerator.ContainerFromIndex(sourceIndex) is FrameworkElement container)
        {
            drag.Container = container;
            drag.ContainerOpacity = container.Opacity;
            container.Opacity = (double)_scroller.FindResource("Opacity.Dragged");

            var view = RowOf(container);
            drag.GrabOffset = _pointer().Y - view.TranslatePoint(new Point(0, 0), _scroller).Y;
            if (AdornerLayer.GetAdornerLayer(_scroller) is { } layer)
            {
                drag.Layer = layer;
                drag.Adorner = new LinkDragAdorner(_scroller, view);
                layer.Add(drag.Adorner);
            }
        }

        // The timer covers a still mouse: DragDelta is not raised while the pointer rests in a scroll band.
        var timer = new DispatcherTimer(DispatcherPriority.Input, _rows.Dispatcher) { Interval = TickInterval };
        drag.Timer = timer;
        timer.Tick += _tick;
        timer.Start();
    }

    // The single exit of every drag.
    private void EndDrag()
    {
        var drag = _drag;
        _drag = null;
        if (drag is null)
        {
            return;
        }

        // The list subscription goes first: EndDrag runs before _onMove, so the controller's own move never cancels anything.
        if (drag.Items is not null)
        {
            drag.Items.CollectionChanged -= _listChanged;
        }

        if (drag.Page is not null)
        {
            drag.Page.DraftRestored -= _draftRestored;
            drag.Page.PropertyChanged -= _pageChanged;
        }

        if (drag.Window is not null)
        {
            drag.Window.PreviewKeyDown -= _keyDown;
        }

        if (drag.Timer is { } timer)
        {
            timer.Stop();
            timer.Tick -= _tick;
        }

        if (drag.Adorner is not null)
        {
            drag.Layer?.Remove(drag.Adorner);
        }

        if (drag.Container is not null)
        {
            drag.Container.Opacity = drag.ContainerOpacity;
        }

        if (drag.CursorOverridden)
        {
            Mouse.OverrideCursor = drag.PreviousCursor;
        }
    }

    // Moves the ghost and the insertion line to the current pointer and scrolls the list near its edges.
    private void UpdateFeedback()
    {
        if (_drag is not { } drag)
        {
            return;
        }

        var pointer = _pointer();
        var rows = RowRectangles();
        var sourceIndex = _rows.Items.IndexOf(drag.Row);
        if (rows.Count > 0 && sourceIndex >= 0 && drag.Adorner is not null)
        {
            var (slot, _) = InsertionSlot.Compute(rows, pointer.Y, sourceIndex);
            drag.Adorner.Update(pointer.Y - drag.GrabOffset, InsertionSlot.LineY(rows, slot, GapBetween(rows)), IsInside(pointer));
        }

        var step = InsertionSlot.AutoScrollStep(
            pointer.Y,
            _scroller.ViewportHeight,
            (double)_scroller.FindResource("Size.AutoScrollBand"),
            (double)_scroller.FindResource("Size.AutoScrollMaxStep"));
        if (step != 0)
        {
            _scroller.ScrollToVerticalOffset(_scroller.VerticalOffset + step);
        }
    }

    // The index the dragged row would occupy for the pointer, or null when the layout is not complete.
    private int? TargetIndex(int sourceIndex, Point pointer)
    {
        var rows = RowRectangles();
        if (rows.Count == 0 || rows.Count != _rows.Items.Count)
        {
            return null;
        }

        return InsertionSlot.Compute(rows, pointer.Y, sourceIndex).TargetIndex;
    }

    // True while the pointer is over the visible list (the scroller's viewport): a drop only lands there.
    private bool IsInside(Point pointer) => new Rect(0, 0, _scroller.ActualWidth, _scroller.ActualHeight).Contains(pointer);

    // Top and height of every row in the scroller's coordinates (the scroll offset is included by TranslatePoint).
    private List<(double Top, double Height)> RowRectangles()
    {
        var rows = new List<(double Top, double Height)>(_rows.Items.Count);
        for (var i = 0; i < _rows.Items.Count; i++)
        {
            if (_rows.ItemContainerGenerator.ContainerFromIndex(i) is not FrameworkElement container)
            {
                return [];
            }

            var row = RowOf(container);
            rows.Add((row.TranslatePoint(new Point(0, 0), _scroller).Y, row.ActualHeight));
        }

        return rows;
    }

    // The row view inside the container, so the margin between two rows is not part of a row.
    private static FrameworkElement RowOf(FrameworkElement container) =>
        VisualTreeHelper.GetChildrenCount(container) > 0 && VisualTreeHelper.GetChild(container, 0) is FrameworkElement view
            ? view
            : container;

    // The space between two neighbouring rows, read from the layout so no spacing value is repeated here.
    private static double GapBetween(List<(double Top, double Height)> rows) =>
        rows.Count > 1 ? Math.Max(0, rows[1].Top - (rows[0].Top + rows[0].Height)) : 0;

    // Everything one drag has put in place and must take away again.
    private sealed class Drag(LinkRowViewModel row, Thumb thumb, Cursor? previousCursor)
    {
        public LinkRowViewModel Row { get; } = row;

        public Thumb Thumb { get; } = thumb;

        public Cursor? PreviousCursor { get; } = previousCursor;

        public bool CursorOverridden { get; set; }

        public INotifyCollectionChanged? Items { get; set; }

        public ItemPageViewModel? Page { get; set; }

        public Window? Window { get; set; }

        public FrameworkElement? Container { get; set; }

        public double ContainerOpacity { get; set; } = 1;

        public double GrabOffset { get; set; }

        public AdornerLayer? Layer { get; set; }

        public LinkDragAdorner? Adorner { get; set; }

        public DispatcherTimer? Timer { get; set; }
    }
}
