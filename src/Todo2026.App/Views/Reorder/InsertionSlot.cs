namespace Todo2026.App.Views.Reorder;

// The geometry of dragging a card to a new position, as plain numbers (no WPF types): where the card would land for a
// pointer position, where the insertion line is drawn, and how fast the list scrolls near its edges. Pure and unit tested.
public static class InsertionSlot
{
    // slot = the number of cards whose vertical midpoint is above the pointer (0 to N). TargetIndex is the zero-based index
    // the dragged card occupies in the resulting list; a target equal to sourceIndex means "dropped where it was".
    public static (int Slot, int TargetIndex) Compute(IReadOnlyList<(double Top, double Height)> cards, double pointerY, int sourceIndex)
    {
        var slot = 0;
        while (slot < cards.Count && pointerY > cards[slot].Top + (cards[slot].Height / 2))
        {
            slot++;
        }

        var target = slot > sourceIndex ? slot - 1 : slot;
        return (slot, target);
    }

    // How far the list scrolls on one tick for a pointer at pointerY in a viewport of viewportHeight: negative (up) inside the
    // top band, positive (down) inside the bottom band, 0 elsewhere. It grows in proportion to how deep the pointer is in the
    // band and never exceeds maxStep in size.
    public static double AutoScrollStep(double pointerY, double viewportHeight, double band, double maxStep)
    {
        if (band <= 0)
        {
            return 0;
        }

        if (pointerY < band)
        {
            return -maxStep * Math.Min(1, (band - pointerY) / band);
        }

        var bottomEdge = viewportHeight - band;
        return pointerY > bottomEdge ? maxStep * Math.Min(1, (pointerY - bottomEdge) / band) : 0;
    }

    // The Y of the insertion line for a slot: just above card `slot`, or just below the last card for slot N. `gap` is the
    // space between two cards, so the line sits in the middle of it.
    public static double LineY(IReadOnlyList<(double Top, double Height)> cards, int slot, double gap)
    {
        if (cards.Count == 0)
        {
            return 0;
        }

        return slot >= cards.Count
            ? cards[^1].Top + cards[^1].Height + (gap / 2)
            : cards[slot].Top - (gap / 2);
    }
}
