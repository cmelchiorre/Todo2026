using Todo2026.App.Views.Reorder;

namespace Todo2026.Tests;

// The drag maths with plain numbers: three cards of height 80 at Top 0, 100 and 200, so the midpoints are 40, 140 and 240.
[TestClass]
public sealed class InsertionSlotTests
{
    private static readonly (double Top, double Height)[] Cards = [(0, 80), (100, 80), (200, 80)];

    [TestMethod, TestCategory("Unit")]
    [DataRow(-20.0, 0)]
    [DataRow(10.0, 0)]
    [DataRow(40.0, 0)]
    [DataRow(41.0, 1)]
    [DataRow(100.0, 1)]
    [DataRow(140.0, 1)]
    [DataRow(141.0, 2)]
    [DataRow(240.0, 2)]
    [DataRow(241.0, 3)]
    [DataRow(900.0, 3)]
    public void Slot_IsTheNumberOfCardsWhoseMidpointIsAboveThePointer(double pointerY, int expectedSlot)
    {
        var (slot, _) = InsertionSlot.Compute(Cards, pointerY, sourceIndex: 1);

        Assert.AreEqual(expectedSlot, slot);
    }

    [TestMethod, TestCategory("Unit")]
    [DataRow(0, 3, 2)]
    [DataRow(0, 2, 1)]
    [DataRow(1, 3, 2)]
    [DataRow(2, 0, 0)]
    [DataRow(2, 1, 1)]
    [DataRow(1, 0, 0)]
    public void Target_IsTheIndexInTheResultingList(int sourceIndex, int slot, int expectedTarget)
    {
        var pointerY = slot switch
        {
            0 => 10.0,
            1 => 100.0,
            2 => 200.0,
            _ => 300.0,
        };

        var (actualSlot, target) = InsertionSlot.Compute(Cards, pointerY, sourceIndex);

        Assert.AreEqual(slot, actualSlot);
        Assert.AreEqual(expectedTarget, target);
    }

    [TestMethod, TestCategory("Unit")]
    [DataRow(0, 0)]
    [DataRow(0, 1)]
    [DataRow(1, 1)]
    [DataRow(1, 2)]
    [DataRow(2, 2)]
    [DataRow(2, 3)]
    public void TheSlotsSourceAndSourcePlusOne_AreTheSamePlace(int sourceIndex, int slot)
    {
        var pointerY = slot switch
        {
            0 => 10.0,
            1 => 100.0,
            2 => 200.0,
            _ => 300.0,
        };

        var (_, target) = InsertionSlot.Compute(Cards, pointerY, sourceIndex);

        Assert.AreEqual(sourceIndex, target, "the card would land where it already is: a no-op");
    }

    [TestMethod, TestCategory("Unit")]
    public void Compute_OnNoCards_IsSlotZero()
    {
        var (slot, target) = InsertionSlot.Compute([], 50, sourceIndex: 0);

        Assert.AreEqual(0, slot);
        Assert.AreEqual(0, target);
    }

    [TestMethod, TestCategory("Unit")]
    public void LineY_IsHalfAGapAboveTheCardOfTheSlot_OrBelowTheLastCard()
    {
        Assert.AreEqual(-10, InsertionSlot.LineY(Cards, 0, gap: 20));
        Assert.AreEqual(90, InsertionSlot.LineY(Cards, 1, gap: 20));
        Assert.AreEqual(190, InsertionSlot.LineY(Cards, 2, gap: 20));
        Assert.AreEqual(290, InsertionSlot.LineY(Cards, 3, gap: 20));
    }

    [TestMethod, TestCategory("Unit")]
    public void LineY_OnNoCards_IsZero()
    {
        Assert.AreEqual(0, InsertionSlot.LineY([], 0, gap: 20));
    }

    // AutoScrollStep(pointerY, viewport 500, band 40, maxStep 20): negative near the top, positive near the bottom.
    [TestMethod, TestCategory("Unit")]
    [DataRow(250.0, 0.0)]
    [DataRow(40.0, 0.0)]
    [DataRow(460.0, 0.0)]
    [DataRow(20.0, -10.0)]
    [DataRow(0.0, -20.0)]
    [DataRow(-30.0, -20.0)]
    [DataRow(480.0, 10.0)]
    [DataRow(500.0, 20.0)]
    [DataRow(560.0, 20.0)]
    public void AutoScrollStep_IsProportionalToTheDepthInTheBand(double pointerY, double expected)
    {
        var step = InsertionSlot.AutoScrollStep(pointerY, viewportHeight: 500, band: 40, maxStep: 20);

        Assert.AreEqual(expected, step, 0.0001);
    }

    [TestMethod, TestCategory("Unit")]
    public void AutoScrollStep_GrowsAsThePointerApproachesTheEdge_AndNeverExceedsMaxStep()
    {
        var previousTop = 0.0;
        for (var y = 39.0; y >= -50; y -= 1)
        {
            var step = InsertionSlot.AutoScrollStep(y, 500, 40, 20);
            Assert.IsTrue(step < 0, $"scrolls up at {y}");
            Assert.IsTrue(step <= previousTop, $"the step grows toward the top edge at {y}");
            Assert.IsTrue(Math.Abs(step) <= 20, $"the step stays within maxStep at {y}");
            previousTop = step;
        }

        var previousBottom = 0.0;
        for (var y = 461.0; y <= 550; y += 1)
        {
            var step = InsertionSlot.AutoScrollStep(y, 500, 40, 20);
            Assert.IsTrue(step > 0, $"scrolls down at {y}");
            Assert.IsTrue(step >= previousBottom, $"the step grows toward the bottom edge at {y}");
            Assert.IsTrue(step <= 20, $"the step stays within maxStep at {y}");
            previousBottom = step;
        }
    }

    [TestMethod, TestCategory("Unit")]
    public void AutoScrollStep_InAViewportSmallerThanTwoBands_NeverExceedsMaxStep()
    {
        for (var y = -10.0; y <= 80; y += 5)
        {
            var step = InsertionSlot.AutoScrollStep(y, 60, 40, 20);

            Assert.IsTrue(Math.Abs(step) <= 20, $"at {y}");
        }
    }
}
