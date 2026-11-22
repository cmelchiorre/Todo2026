namespace Todo2026.App.Views.Reorder;

// The geometry of dragging a TAG badge to a new position (ITEM-05, Order TAGs), as plain numbers (no WPF types), the
// counterpart of InsertionSlot for badges that wrap in rows. Badges are given in reading order, each as (Left, Top, Width, Height)
// in one coordinate space. The slot follows reading order, row first and then x. Pure and unit tested.
public static class TagSlot
{
    // Badges whose Top differs by less than this share a row (WPF layout rounds to fractions of a device pixel).
    private const double RowTolerance = 0.5;

    // slot = the position in the list the pointer points between (0 to N): the index of the first badge of the pointer's row whose
    // horizontal midpoint is right of the pointer, or the index after the last badge of that row. TargetIndex is the zero-based
    // index the dragged badge occupies in the resulting list; a target equal to sourceIndex means "dropped where it was".
    public static (int Slot, int TargetIndex) Compute(
        IReadOnlyList<(double Left, double Top, double Width, double Height)> badges, double pointerX, double pointerY, int sourceIndex)
    {
        var (_, _, slot) = Locate(badges, pointerX, pointerY);
        var target = slot > sourceIndex ? slot - 1 : slot;
        return (slot, target);
    }

    // The insertion line for the pointer: x at the left edge of the slot's badge, or at the right edge of the last badge of the
    // row when the slot is after it; top and height are those of the pointer's row. The line never moves to the next row for a
    // slot that is also the first slot of that row: the pointer decides the row.
    public static (double X, double Top, double Height) Line(
        IReadOnlyList<(double Left, double Top, double Width, double Height)> badges, double pointerX, double pointerY)
    {
        if (badges.Count == 0)
        {
            return (0, 0, 0);
        }

        var (first, end, slot) = Locate(badges, pointerX, pointerY);
        var rowTop = badges[first].Top;
        var rowHeight = 0.0;
        for (var i = first; i < end; i++)
        {
            rowHeight = Math.Max(rowHeight, badges[i].Height);
        }

        var x = slot < end ? badges[slot].Left : badges[end - 1].Left + badges[end - 1].Width;
        return (x, rowTop, rowHeight);
    }

    // The pointer's row as [first, end) and the slot inside it. Above the first row is the first row, below the last the last; a
    // pointer in the gap between two rows belongs to the row above.
    private static (int First, int End, int Slot) Locate(
        IReadOnlyList<(double Left, double Top, double Width, double Height)> badges, double pointerX, double pointerY)
    {
        if (badges.Count == 0)
        {
            return (0, 0, 0);
        }

        var first = 0;
        var end = RowEnd(badges, first);
        while (end < badges.Count && pointerY >= badges[end].Top)
        {
            first = end;
            end = RowEnd(badges, first);
        }

        var slot = first;
        while (slot < end && pointerX > badges[slot].Left + (badges[slot].Width / 2))
        {
            slot++;
        }

        return (first, end, slot);
    }

    // One past the last badge of the row that starts at `first`.
    private static int RowEnd(IReadOnlyList<(double Left, double Top, double Width, double Height)> badges, int first)
    {
        var end = first + 1;
        while (end < badges.Count && badges[end].Top <= badges[first].Top + RowTolerance)
        {
            end++;
        }

        return end;
    }
}
