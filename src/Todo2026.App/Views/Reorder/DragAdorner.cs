using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;

namespace Todo2026.App.Views.Reorder;

// The feedback drawn over the card list while a card is dragged (D-13): a translucent copy of the card that follows the
// pointer, and a thin accent line at the slot where the card would land. It lives on the ScrollViewer's adorner layer.
public sealed class DragAdorner : Adorner
{
    public DragAdorner(ScrollViewer scroller, FrameworkElement sourceCard)
        : base(scroller)
    {
        SourceCard = sourceCard;
    }

    public FrameworkElement SourceCard { get; }

    public double GhostTop { get; private set; }

    public double LineY { get; private set; }

    public void Update(double ghostTop, double lineY)
    {
        GhostTop = ghostTop;
        LineY = lineY;
    }
}
