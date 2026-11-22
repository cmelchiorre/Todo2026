using Todo2026.App.Views.Reorder;

namespace Todo2026.Tests;

// The geometry of dragging a TAG badge (ITEM-05, Order TAGs): the slot follows reading order (row, then x), the target index is the
// zero-based index in the resulting list, and the insertion line sits at the slot of the row the pointer is in.
[TestClass]
public sealed class TagSlotTests
{
    // Two rows of 50 x 20 badges, 10 apart: row 1 = a, b, c at x 0/60/120 (top 0); row 2 = d, e at x 0/60 (top 30).
    private static readonly (double Left, double Top, double Width, double Height)[] TwoRows =
    [
        (0, 0, 50, 20),
        (60, 0, 50, 20),
        (120, 0, 50, 20),
        (0, 30, 50, 20),
        (60, 30, 50, 20),
    ];

    [TestMethod, TestCategory("Unit")]
    public void PointerAtTheMiddleLeftOfE_WithSourceA_LandsBeforeE()
    {
        var (slot, target) = TagSlot.Compute(TwoRows, 70, 40, 0);

        Assert.AreEqual(4, slot);
        Assert.AreEqual(3, target, "a leaves index 0, so the list shifts and a ends at 3");
    }

    [TestMethod, TestCategory("Unit")]
    public void PointerRightOfC_WithSourceA_LandsAfterC()
    {
        var (slot, target) = TagSlot.Compute(TwoRows, 175, 10, 0);

        Assert.AreEqual(3, slot);
        Assert.AreEqual(2, target);
    }

    [TestMethod, TestCategory("Unit")]
    public void PointerLeftOfA_WithSourceC_LandsFirst()
    {
        var (slot, target) = TagSlot.Compute(TwoRows, 5, 10, 2);

        Assert.AreEqual(0, slot);
        Assert.AreEqual(0, target);
    }

    [TestMethod, TestCategory("Unit")]
    public void PointerBetweenBAndC_WithSourceB_IsNoMove()
    {
        var (_, target) = TagSlot.Compute(TwoRows, 115, 10, 1);

        Assert.AreEqual(1, target, "the target equals the source: dropped where it was");
    }

    [TestMethod, TestCategory("Unit")]
    public void PointerAboveTheFirstRow_UsesTheFirstRow_AndBelowTheLastRow_TheLast()
    {
        Assert.AreEqual(1, TagSlot.Compute(TwoRows, 55, -30, 4).Slot, "above the first row: the first row, left of b");
        Assert.AreEqual(5, TagSlot.Compute(TwoRows, 500, 200, 0).Slot, "below the last row, right of e: after e");
        Assert.AreEqual(3, TagSlot.Compute(TwoRows, 5, 200, 0).Slot, "below the last row, left of d: before d");
    }

    [TestMethod, TestCategory("Unit")]
    public void PointerInTheGapBetweenRows_BelongsToTheRowAbove()
    {
        Assert.AreEqual(1, TagSlot.Compute(TwoRows, 55, 25, 4).Slot);
    }

    [TestMethod, TestCategory("Unit")]
    public void NoBadges_IsSlotZero()
    {
        var (slot, target) = TagSlot.Compute([], 10, 10, 0);

        Assert.AreEqual(0, slot);
        Assert.AreEqual(0, target);
    }

    [TestMethod, TestCategory("Unit")]
    public void Line_SitsAtTheLeftEdgeOfTheSlotBadge_WithTheHeightOfItsRow()
    {
        var (x, top, height) = TagSlot.Line(TwoRows, 70, 40);

        Assert.AreEqual(60, x, 0.001);
        Assert.AreEqual(30, top, 0.001);
        Assert.AreEqual(20, height, 0.001);
    }

    [TestMethod, TestCategory("Unit")]
    public void Line_AfterTheLastBadgeOfARow_SitsAtItsRightEdge_OnThatRow()
    {
        var (x, top, height) = TagSlot.Line(TwoRows, 175, 10);

        Assert.AreEqual(170, x, 0.001, "after c, not before d");
        Assert.AreEqual(0, top, 0.001);
        Assert.AreEqual(20, height, 0.001);
    }

    [TestMethod, TestCategory("Unit")]
    public void Line_WithNoBadges_IsAtTheOrigin()
    {
        var (x, top, height) = TagSlot.Line([], 10, 10);

        Assert.AreEqual(0, x, 0.001);
        Assert.AreEqual(0, top, 0.001);
        Assert.AreEqual(0, height, 0.001);
    }
}
