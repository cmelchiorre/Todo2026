using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using Todo2026.App.ViewModels;

namespace Todo2026.App.Views.Reorder;

// Drag to reorder (BKLG-10, Order BACKLOG, Manual Ordering): one controller for all cards. Each card's grip is a Thumb that
// takes the mouse capture itself and raises DragStarted, DragDelta and DragCompleted, which bubble up to the card list.
// The controller turns the pointer position into a target index with the pure InsertionSlot maths and reports
// (cardId, targetIndex) through onMove, only when the card lands somewhere else. It never touches the data.
public sealed class CardReorderController
{
    private readonly ScrollViewer _scroller;
    private readonly ItemsControl _list;
    private readonly Action<Guid, int> _onMove;
    private readonly Func<Point> _pointer;

    private readonly DragStartedEventHandler _started;
    private readonly DragCompletedEventHandler _completed;

    private Drag? _drag;

    // readPointer defaults to the mouse position relative to the scroller; a test passes a scripted position.
    public CardReorderController(ScrollViewer scroller, ItemsControl list, Action<Guid, int> onMove, Func<Point>? readPointer = null)
    {
        _scroller = scroller;
        _list = list;
        _onMove = onMove;
        _pointer = readPointer ?? (() => Mouse.GetPosition(scroller));

        _started = OnDragStarted;
        _completed = OnDragCompleted;
        _list.AddHandler(Thumb.DragStartedEvent, _started);
        _list.AddHandler(Thumb.DragCompletedEvent, _completed);
    }

    // True from DragStarted until the drag completes, is cancelled with Esc, or the page unloads.
    public bool IsDragging => _drag is not null;

    // Removes the handlers; an unfinished drag ends without moving anything.
    public void Detach()
    {
        _list.RemoveHandler(Thumb.DragStartedEvent, _started);
        _list.RemoveHandler(Thumb.DragCompletedEvent, _completed);
        _drag = null;
    }

    private void OnDragStarted(object sender, DragStartedEventArgs e)
    {
        if (e.OriginalSource is not Thumb { DataContext: BacklogCardViewModel card })
        {
            return;
        }

        var sourceIndex = _list.Items.IndexOf(card);
        if (sourceIndex < 0)
        {
            return;
        }

        _drag = new Drag(card.Id, sourceIndex);
    }

    private void OnDragCompleted(object sender, DragCompletedEventArgs e)
    {
        var drag = _drag;
        _drag = null;
        if (drag is null || e.Canceled)
        {
            return;
        }

        var target = TargetIndex(drag.SourceIndex);
        if (target is { } index && index != drag.SourceIndex)
        {
            _onMove(drag.CardId, index);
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

            // The card view inside the container, so the gap between two cards is not part of a card.
            var card = VisualTreeHelper.GetChildrenCount(container) > 0
                && VisualTreeHelper.GetChild(container, 0) is FrameworkElement view
                    ? view
                    : container;
            cards.Add((card.TranslatePoint(new Point(0, 0), _scroller).Y, card.ActualHeight));
        }

        return cards;
    }

    private sealed record Drag(Guid CardId, int SourceIndex);
}
