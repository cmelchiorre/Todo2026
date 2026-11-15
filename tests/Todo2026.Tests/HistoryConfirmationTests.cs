using Todo2026.Core.History;

namespace Todo2026.Tests;

// The pure rule of Undo Last Change / Redo Last Undone Change flows 1b: ask when the step was made on another page
// than the active one, or when the Undo or Redo removes an ITEM or a TAG.
[TestClass]
public sealed class HistoryConfirmationTests
{
    private static readonly RemovedEntity SomeItem = new(RemovedEntityKind.Item, "Pay rent");

    private static HistoryStep Step(SessionPage? origin, RemovedEntity? undoRemoves = null, RemovedEntity? redoRemoves = null) =>
        new("step", () => { }, () => { })
        {
            OriginPage = origin,
            UndoRemoves = undoRemoves,
            RedoRemoves = redoRemoves,
        };

    [TestMethod, TestCategory("Unit")]
    public void SamePageAndNothingRemoved_NeverAsks()
    {
        foreach (var isUndo in new[] { true, false })
        {
            Assert.IsFalse(HistoryConfirmation.IsRequired(Step(SessionPage.Backlog), isUndo, SessionPage.Backlog));
        }
    }

    [TestMethod, TestCategory("Unit")]
    public void DifferentPages_Ask_ForUndoAndRedo()
    {
        foreach (var isUndo in new[] { true, false })
        {
            Assert.IsTrue(HistoryConfirmation.IsRequired(Step(SessionPage.Backlog), isUndo, SessionPage.Archive));
            Assert.IsTrue(HistoryConfirmation.IsRequired(Step(SessionPage.Settings), isUndo, SessionPage.Backlog));
        }
    }

    [TestMethod, TestCategory("Unit")]
    public void UnknownOriginOrUnknownActivePage_NeverTriggersThePageRule()
    {
        foreach (var isUndo in new[] { true, false })
        {
            Assert.IsFalse(HistoryConfirmation.IsRequired(Step(null), isUndo, SessionPage.Backlog), "no origin page");
            Assert.IsFalse(HistoryConfirmation.IsRequired(Step(SessionPage.Backlog), isUndo, null), "no active page");
            Assert.IsFalse(HistoryConfirmation.IsRequired(Step(null), isUndo, null), "neither is known");
        }
    }

    [TestMethod, TestCategory("Unit")]
    public void UndoRemoves_AsksForUndo_NotForRedo()
    {
        var step = Step(null, undoRemoves: SomeItem);

        Assert.IsTrue(HistoryConfirmation.IsRequired(step, isUndo: true, activePage: null));
        Assert.IsFalse(HistoryConfirmation.IsRequired(step, isUndo: false, activePage: null));
    }

    [TestMethod, TestCategory("Unit")]
    public void RedoRemoves_AsksForRedo_NotForUndo()
    {
        var step = Step(null, redoRemoves: new RemovedEntity(RemovedEntityKind.Tag, "work"));

        Assert.IsTrue(HistoryConfirmation.IsRequired(step, isUndo: false, activePage: null));
        Assert.IsFalse(HistoryConfirmation.IsRequired(step, isUndo: true, activePage: null));
    }

    [TestMethod, TestCategory("Unit")]
    public void EitherClauseAlone_IsEnough()
    {
        var removesOnTheSamePage = Step(SessionPage.Backlog, undoRemoves: SomeItem);
        Assert.IsTrue(HistoryConfirmation.IsRequired(removesOnTheSamePage, isUndo: true, SessionPage.Backlog), "removal clause");

        var otherPageNothingRemoved = Step(SessionPage.Backlog);
        Assert.IsTrue(HistoryConfirmation.IsRequired(otherPageNothingRemoved, isUndo: true, SessionPage.Settings), "page clause");
    }
}
