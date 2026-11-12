using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace Todo2026.App.Views.Reorder;

// The feedback drawn over the card list while a card is dragged (D-13): a translucent copy of the card that follows the
// pointer, and a thin accent line at the slot where the card would land. It lives on the ScrollViewer's adorner layer, so
// every coordinate is in the scroller's own coordinate space. It is never hit-tested and never draws outside the scroller.
public sealed class DragAdorner : Adorner
{
    private readonly VisualBrush _ghost;
    private readonly Brush _accent;
    private readonly double _lineThickness;
    private readonly double _left;
    private readonly Size _size;

    public DragAdorner(ScrollViewer scroller, FrameworkElement sourceCard)
        : base(scroller)
    {
        IsHitTestVisible = false;
        ClipToBounds = true;

        _size = new Size(sourceCard.ActualWidth, sourceCard.ActualHeight);
        _left = sourceCard.TranslatePoint(new Point(0, 0), scroller).X;
        _ghost = new VisualBrush(sourceCard)
        {
            Opacity = (double)scroller.FindResource("Opacity.Ghost"),
            ViewboxUnits = BrushMappingMode.Absolute,
            Viewbox = new Rect(_size),
            Stretch = Stretch.Fill,
        };
        _accent = (Brush)scroller.FindResource("Brush.Accent");
        _lineThickness = (double)scroller.FindResource("Size.InsertionLine");
    }

    // Top of the translucent copy, and the vertical centre of the insertion line.
    public double GhostTop { get; private set; }

    public double LineY { get; private set; }

    public void Update(double ghostTop, double lineY)
    {
        GhostTop = ghostTop;
        LineY = lineY;
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        drawingContext.DrawRectangle(_ghost, null, new Rect(new Point(_left, GhostTop), _size));
        drawingContext.DrawRoundedRectangle(
            _accent,
            null,
            new Rect(_left, LineY - (_lineThickness / 2), _size.Width, _lineThickness),
            _lineThickness / 2,
            _lineThickness / 2);
    }
}
