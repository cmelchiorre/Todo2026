using Todo2026.Core.History;

namespace Todo2026.Tests;

[TestClass]
public sealed class ChangeHistoryTests
{
    private static readonly string[] ExpectedLog = ["undo", "redo"];

    [TestMethod, TestCategory("Unit")]
    public void Constructor_RejectsCapacityBelow20_AndDefaultIs50()
    {
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new ChangeHistory(19));
        Assert.AreEqual(50, new ChangeHistory().Capacity);
    }

    [TestMethod, TestCategory("Unit")]
    public void Push25IntoCapacity20_KeepsTwentyAndDropsTheOldestFive()
    {
        var history = new ChangeHistory(20);
        var undone = new List<string>();
        for (var i = 1; i <= 25; i++)
        {
            var name = "s" + i;
            history.Push(new HistoryStep(name, () => undone.Add(name), () => { }));
        }

        Assert.AreEqual(20, history.UndoCount);
        while (history.Undo())
        {
        }

        Assert.AreEqual("s25", undone.First());
        Assert.AreEqual("s6", undone.Last());
    }

    [TestMethod, TestCategory("Unit")]
    public void UndoAndRedo_RunTheDelegates_AndMoveTheStep()
    {
        var log = new List<string>();
        var history = new ChangeHistory();
        history.Push(new HistoryStep("rename", () => log.Add("undo"), () => log.Add("redo")));

        Assert.IsTrue(history.Undo());
        Assert.AreEqual(1, history.RedoCount);
        Assert.IsTrue(history.Redo());
        CollectionAssert.AreEqual(ExpectedLog, log);
        Assert.AreEqual(1, history.UndoCount);
    }

    [TestMethod, TestCategory("Unit")]
    public void PushAfterUndo_ClearsRedo()
    {
        var history = new ChangeHistory();
        history.Push(new HistoryStep("a", () => { }, () => { }));
        history.Undo();
        history.Push(new HistoryStep("b", () => { }, () => { }));

        Assert.AreEqual(0, history.RedoCount);
        Assert.IsFalse(history.CanRedo);
    }

    [TestMethod, TestCategory("Unit")]
    public void ThrowingUndo_LeavesBothStacksUnchanged()
    {
        var history = new ChangeHistory();
        history.Push(new HistoryStep("ok", () => { }, () => { }));
        history.Push(new HistoryStep("bad", () => throw new InvalidOperationException("undo failed"), () => { }));

        Assert.ThrowsExactly<InvalidOperationException>(() => history.Undo());
        Assert.AreEqual(2, history.UndoCount);
        Assert.AreEqual(0, history.RedoCount);
    }

    [TestMethod, TestCategory("Unit")]
    public void ThrowingRedo_LeavesBothStacksUnchanged()
    {
        var history = new ChangeHistory();
        history.Push(new HistoryStep("bad", () => { }, () => throw new InvalidOperationException("redo failed")));
        history.Undo();

        Assert.ThrowsExactly<InvalidOperationException>(() => history.Redo());
        Assert.AreEqual(0, history.UndoCount);
        Assert.AreEqual(1, history.RedoCount);
    }

    [TestMethod, TestCategory("Unit")]
    public void EmptyStacks_ReturnFalse_AndClearEmptiesBoth()
    {
        var history = new ChangeHistory();
        Assert.IsFalse(history.Undo());
        Assert.IsFalse(history.Redo());

        history.Push(new HistoryStep("a", () => { }, () => { }));
        history.Undo();
        history.Push(new HistoryStep("b", () => { }, () => { }));
        history.Clear();

        Assert.AreEqual(0, history.UndoCount);
        Assert.AreEqual(0, history.RedoCount);
    }

    [TestMethod, TestCategory("Unit")]
    public void Changed_IsRaisedAfterSuccessOnly()
    {
        var history = new ChangeHistory();
        var raised = 0;
        history.Changed += (_, _) => raised++;

        history.Push(new HistoryStep("ok", () => { }, () => { }));
        Assert.AreEqual(1, raised);
        history.Undo();
        Assert.AreEqual(2, raised);
        history.Redo();
        Assert.AreEqual(3, raised);
        history.Clear();
        Assert.AreEqual(4, raised);

        history.Push(new HistoryStep("bad", () => throw new InvalidOperationException(), () => { }));
        var before = raised;
        Assert.ThrowsExactly<InvalidOperationException>(() => history.Undo());
        Assert.AreEqual(before, raised);
    }
}
