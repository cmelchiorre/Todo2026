using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Todo2026.App.ViewModels;

namespace Todo2026.App.Views.Reorder;

// Drag to reorder (BKLG-10, Order BACKLOG, Manual Ordering): one controller for all cards. Each card's grip is a Thumb that
// takes the mouse capture itself and raises DragStarted, DragDelta and DragCompleted, which bubble up to the card list.
// The controller turns the pointer position into a target index with the pure InsertionSlot maths and reports
// (cardId, targetIndex) through onMove, only when the card lands somewhere else. It never touches the data.
//
// While the drag lasts (D-13) it dims the source card, draws a translucent copy and an accent insertion line on the
// scroller's adorner layer, shows the move cursor and scrolls the list near its top and bottom edges. A drag ends in one
// place, EndDrag, whatever ends it: a drop, a cancel, Esc, a lost mouse capture, the page unloading or a change of the
// card list (an Undo, a Redo, a refresh that adds, removes or moves a card). A list change ends the drag without moving
// anything, and the drop reads the dragged card's position from its id at that moment, never from the start of the drag.
// EndDrag removes every piece of that feedback, so nothing is ever left dimmed, overridden or ticking. That holds also
// when building or moving the feedback throws: the drag exists before any state is applied, each piece is recorded on it
// as it is applied, and a failure at the start, on a pointer move or in a timer tick ends the drag through EndDrag.
public sealed class CardReorderController
{
    private static readonly TimeSpan TickInterval = TimeSpan.FromMilliseconds(16);

    private readonly ScrollViewer _scroller;
    private readonly ItemsControl _list;
    private readonly Action<Guid, int> _onMove;
    private readonly Func<Point> _pointer;

    private readonly DragStartedEventHandler _started;
    private readonly DragDeltaEventHandler _delta;
    private readonly DragCompletedEventHandler _completed;
    private readonly RoutedEventHandler _unloaded;
    private readonly KeyEventHandler _keyDown;
    private readonly EventHandler _tick;
    private readonly NotifyCollectionChangedEventHandler _listChanged;

    private readonly BodyDrag _body;

    private Drag? _drag;

    // readPointer defaults to the mouse position relative to the scroller; a test passes a scripted position.
    public CardReorderController(ScrollViewer scroller, ItemsControl list, Action<Guid, int> onMove, Func<Point>? readPointer = null)
    {
        _scroller = scroller;
        _list = list;
        _onMove = onMove;
        _pointer = readPointer ?? (() => Mouse.GetPosition(scroller));

        _started = OnDragStarted;
        _delta = OnDragDelta;
        _completed = OnDragCompleted;
        _unloaded = OnUnloaded;
        _keyDown = OnPreviewKeyDown;
        _tick = OnTick;
        _listChanged = OnListChanged;
        _list.AddHandler(Thumb.DragStartedEvent, _started);
        _list.AddHandler(Thumb.DragDeltaEvent, _delta);
        _list.AddHandler(Thumb.DragCompletedEvent, _completed);
        _list.Unloaded += _unloaded;
        _body = new BodyDrag(_list);
    }

    // True from DragStarted until the drag completes, is cancelled with Esc, or the page unloads.
    public bool IsDragging => _drag is not null;

    // The drag that starts on the body of an item rather than on its grip.
    public BodyDrag Body => _body;

    // Removes the handlers; an unfinished drag ends without moving anything.
    public void Detach()
    {
        _list.RemoveHandler(Thumb.DragStartedEvent, _started);
        _list.RemoveHandler(Thumb.DragDeltaEvent, _delta);
        _list.RemoveHandler(Thumb.DragCompletedEvent, _completed);
        _list.Unloaded -= _unloaded;
        _body.Detach();
        EndDrag();
    }

    private void OnDragStarted(object sender, DragStartedEventArgs e)
    {
        if (e.OriginalSource is not Thumb { DataContext: BacklogCardViewModel card } thumb)
        {
            return;
        }

        var sourceIndex = _list.Items.IndexOf(card);
        if (sourceIndex < 0)
        {
            return;
        }

        EndDrag();

        // The drag is assigned before any state is applied, so EndDrag can undo exactly what was applied when a later step throws.
        var drag = new Drag(card.Id, thumb, Mouse.OverrideCursor);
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

    // The card list changed while a card is dragged (an Undo or Redo, a refresh): the drag ends without moving anything.
    private void OnListChanged(object? sender, NotifyCollectionChangedEventArgs e) => CancelActiveDrag();

    private void OnDragDelta(object sender, DragDeltaEventArgs e) => UpdateFeedbackOrCancel();

    private void OnTick(object? sender, EventArgs e) => UpdateFeedbackOrCancel();

    // A failure while moving the feedback ends the drag through the single cleanup and then surfaces. EndDrag stops the
    // timer, so a failing tick is raised once and never again.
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
            // Nothing is being dragged: the drag was cancelled with Esc or has already ended.
            return;
        }

        // Where the card is now, read from its id: no move when it is no longer listed, and a no-op drop compares with it.
        var source = e.Canceled ? -1 : IndexOfCard(drag.CardId);
        var target = source < 0 ? null : TargetIndex(source);
        EndDrag();
        if (target is { } index && index != source)
        {
            _onMove(drag.CardId, index);
        }
    }

    private void OnUnloaded(object sender, RoutedEventArgs e) => EndDrag();

    // Esc cancels the drag with no change and no history step; the key is consumed.
    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Escape || _drag is null)
        {
            return;
        }

        e.Handled = true;
        CancelActiveDrag();
    }

    // Ends the running drag without moving anything: the feedback goes at once, then the Thumb is told to drop its capture.
    // The DragCompleted(cancelled) it then raises finds no drag and is ignored.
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

    // Applies the drag's global state one piece at a time and records each piece on the drag as it is applied, so EndDrag
    // takes away exactly what is in place, however far this got before something threw.
    private void ApplyDragState(Drag drag, int sourceIndex)
    {
        Mouse.OverrideCursor = Cursors.SizeAll;
        drag.CursorOverridden = true;

        // The list is watched for the whole drag: any change of it ends the drag (OnListChanged).
        if (_list.Items is INotifyCollectionChanged items)
        {
            drag.Items = items;
            items.CollectionChanged += _listChanged;
        }

        var container = _list.ItemContainerGenerator.ContainerFromIndex(sourceIndex) as FrameworkElement;
        var card = container is null ? null : CardOf(container);
        if (container is not null)
        {
            drag.Container = container;
            drag.ContainerOpacity = container.Opacity;
            container.Opacity = (double)_scroller.FindResource("Opacity.Dragged");
        }

        if (card is not null)
        {
            var grabbedAt = _pointer().Y - card.TranslatePoint(new Point(0, 0), _scroller).Y;
            drag.GrabOffset = grabbedAt;
            if (AdornerLayer.GetAdornerLayer(_scroller) is { } layer)
            {
                drag.Layer = layer;
                drag.Adorner = new DragAdorner(_scroller, card);
                layer.Add(drag.Adorner);
            }
        }

        if (Window.GetWindow(_scroller) is { } window)
        {
            drag.Window = window;
            window.PreviewKeyDown += _keyDown;
        }

        // The timer covers a still mouse: DragDelta is not raised while the pointer rests in a scroll band.
        var timer = new DispatcherTimer(DispatcherPriority.Input, _list.Dispatcher) { Interval = TickInterval };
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

        if (drag.Window is not null)
        {
            drag.Window.PreviewKeyDown -= _keyDown;
        }
    }

    // Moves the ghost and the insertion line to the current pointer and scrolls the list near its edges.
    private void UpdateFeedback()
    {
        if (_drag is not { } drag)
        {
            return;
        }

        var pointerY = _pointer().Y;
        var cards = CardRectangles();
        var sourceIndex = IndexOfCard(drag.CardId);
        if (cards.Count > 0 && sourceIndex >= 0 && drag.Adorner is not null)
        {
            var (slot, _) = InsertionSlot.Compute(cards, pointerY, sourceIndex);
            drag.Adorner.Update(pointerY - drag.GrabOffset, InsertionSlot.LineY(cards, slot, GapBetween(cards)));
        }

        var step = InsertionSlot.AutoScrollStep(
            pointerY,
            _scroller.ViewportHeight,
            (double)_scroller.FindResource("Size.AutoScrollBand"),
            (double)_scroller.FindResource("Size.AutoScrollMaxStep"));
        if (step != 0)
        {
            _scroller.ScrollToVerticalOffset(_scroller.VerticalOffset + step);
        }
    }

    // The index the dragged card would occupy for the current pointer position, or null when the layout is not complete.
    private int? TargetIndex(int sourceIndex)
    {
        var cards = CardRectangles();
        if (cards.Count == 0 || cards.Count != _list.Items.Count)
        {
            return null;
        }

        return InsertionSlot.Compute(cards, _pointer().Y, sourceIndex).TargetIndex;
    }

    // The current position of a card in the list, found from its id; -1 when it is not listed.
    private int IndexOfCard(Guid id)
    {
        for (var i = 0; i < _list.Items.Count; i++)
        {
            if (_list.Items[i] is BacklogCardViewModel card && card.Id == id)
            {
                return i;
            }
        }

        return -1;
    }

    // Top and height of every card in the scroller's coordinates (the scroll offset is included by TranslatePoint).
    private List<(double Top, double Height)> CardRectangles()
    {
        var cards = new List<(double Top, double Height)>(_list.Items.Count);
        for (var i = 0; i < _list.Items.Count; i++)
        {
            if (_list.ItemContainerGenerator.ContainerFromIndex(i) is not FrameworkElement container)
            {
                return [];
            }

            var card = CardOf(container);
            cards.Add((card.TranslatePoint(new Point(0, 0), _scroller).Y, card.ActualHeight));
        }

        return cards;
    }

    // The card view inside the container, so the gap between two cards is not part of a card.
    private static FrameworkElement CardOf(FrameworkElement container) =>
        VisualTreeHelper.GetChildrenCount(container) > 0 && VisualTreeHelper.GetChild(container, 0) is FrameworkElement view
            ? view
            : container;

    // The space between two neighbouring cards, read from the layout so no spacing value is repeated here.
    private static double GapBetween(List<(double Top, double Height)> cards) =>
        cards.Count > 1 ? Math.Max(0, cards[1].Top - (cards[0].Top + cards[0].Height)) : 0;

    // Everything one drag has put in place and must take away again.
    private sealed class Drag(Guid cardId, Thumb thumb, Cursor? previousCursor)
    {
        public Guid CardId { get; } = cardId;

        public INotifyCollectionChanged? Items { get; set; }

        public Thumb Thumb { get; } = thumb;

        public Cursor? PreviousCursor { get; } = previousCursor;

        public bool CursorOverridden { get; set; }

        public FrameworkElement? Container { get; set; }

        public double ContainerOpacity { get; set; } = 1;

        public double GrabOffset { get; set; }

        public AdornerLayer? Layer { get; set; }

        public DragAdorner? Adorner { get; set; }

        public Window? Window { get; set; }

        public DispatcherTimer? Timer { get; set; }
    }
}
