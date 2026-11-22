namespace Todo2026.App.Views.Reorder;

// RED skeleton: the geometry of dragging a TAG badge; implemented in the GREEN step.
public static class TagSlot
{
    public static (int Slot, int TargetIndex) Compute(
        IReadOnlyList<(double Left, double Top, double Width, double Height)> badges, double pointerX, double pointerY, int sourceIndex) =>
        (0, 0);

    public static (double X, double Top, double Height) Line(
        IReadOnlyList<(double Left, double Top, double Width, double Height)> badges, double pointerX, double pointerY) =>
        (-1, -1, -1);
}
