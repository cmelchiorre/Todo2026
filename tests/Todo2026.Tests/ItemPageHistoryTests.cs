using Todo2026.App.ViewModels;
using Todo2026.Core.Domain;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

// The page history of the ITEM PAGE (ITEM-21, D-03, D-04, D-13, D-14): one step per text focus visit, whole-draft
// snapshots, never a confirmation. Behaviour is asserted on the view model by calling BeginTextEdit/EndTextEdit directly.
[TestClass]
public sealed class ItemPageHistoryTests
{
    private static readonly DateOnly Today = new(2026, 11, 10);

    [TestMethod, TestCategory("Unit")]
    public void TextVisit_IsOneStep_UndoAndRedoRestoreTheDraft()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed("Pay rent")[0];
        using var page = fixture.NewItemPage(item.Id);

        page.BeginTextEdit(ItemTextField.Title);
        page.Title = "Pay";
        page.Title = "Pay the";
        page.Title = "Pay the rent";
        page.EndTextEdit();

        Assert.AreEqual(1, page.PageUndoCount, "all the typing of one focus visit is one step");
        Assert.AreEqual("Undo: Edit title", page.History.UndoToolTip);
        Assert.AreEqual("Nothing to redo", page.History.RedoToolTip);

        page.History.UndoCommand.Execute(null);

        Assert.AreEqual("Pay rent", page.Title, "Undo restores the persisted value");
        Assert.AreEqual("Redo: Edit title", page.History.RedoToolTip);
        Assert.AreEqual("Nothing to undo", page.History.UndoToolTip);

        page.History.RedoCommand.Execute(null);

        Assert.AreEqual("Pay the rent", page.Title, "Redo re-applies the last typed Title");
        Assert.AreEqual("Undo: Edit title", page.History.UndoToolTip);
    }

    [TestMethod, TestCategory("Unit")]
    public void AVisitWithoutAChange_AddsNoStep()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed("Pay rent")[0];
        using var page = fixture.NewItemPage(item.Id);

        page.BeginTextEdit(ItemTextField.Title);
        page.EndTextEdit();
        page.BeginTextEdit(ItemTextField.Description);
        page.EndTextEdit();

        Assert.AreEqual(0, page.PageUndoCount);
        Assert.IsFalse(page.History.UndoCommand.CanExecute(null));
    }

    [TestMethod, TestCategory("Unit")]
    public void PageUndo_NeverAsks()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed("Pay rent")[0];
        using var page = fixture.NewItemPage(item.Id);
        page.BeginTextEdit(ItemTextField.Title);
        page.Title = "Pay the rent";
        page.EndTextEdit();

        page.History.UndoCommand.Execute(null);
        Assert.IsFalse(fixture.Dialogs.IsOpen, "a page Undo opens no confirmation");
        Assert.AreEqual("Pay rent", page.Title);

        page.History.RedoCommand.Execute(null);
        Assert.IsFalse(fixture.Dialogs.IsOpen, "a page Redo opens no confirmation");
        Assert.AreEqual("Pay the rent", page.Title);
    }

    [TestMethod, TestCategory("Unit")]
    public void TypingEnablesUndo_BeforeTheFieldIsLeft()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed("Pay rent")[0];
        using var page = fixture.NewItemPage(item.Id);

        page.BeginTextEdit(ItemTextField.Title);
        page.Title = "Pay the rent";

        Assert.IsTrue(page.History.UndoCommand.CanExecute(null), "the typing already offers Undo");
        Assert.AreEqual("Undo: Edit title", page.History.UndoToolTip);
        Assert.IsFalse(page.History.RedoCommand.CanExecute(null), "a new edit discards the redo steps");
        Assert.AreEqual("Nothing to redo", page.History.RedoToolTip);

        // The UI Automation case: Undo while the field still has the focus commits the edit as a step, then undoes it.
        page.History.UndoCommand.Execute(null);

        Assert.AreEqual("Pay rent", page.Title);
        Assert.AreEqual(1, page.PageRedoCount);
        Assert.AreEqual(0, page.PageUndoCount);
        Assert.IsTrue(page.History.RedoCommand.CanExecute(null));
    }

    [TestMethod, TestCategory("Unit")]
    public void SuccessfulSave_EmptiesBothHistories()
    {
        using var fixture = BacklogFixture.Create(Today);
        var items = fixture.Seed("Pay rent", "Call mum");
        fixture.Service.ToggleStatus(items[1].Id);
        Assert.AreEqual(1, fixture.History.UndoCount, "a session step exists");
        using var page = fixture.NewItemPage(items[0].Id);
        page.BeginTextEdit(ItemTextField.Title);
        page.Title = "Pay the rent";
        page.EndTextEdit();
        page.BeginTextEdit(ItemTextField.Description);
        page.Description = "By the 5th";
        page.EndTextEdit();
        page.History.UndoCommand.Execute(null);
        Assert.AreEqual(1, page.PageUndoCount);
        Assert.AreEqual(1, page.PageRedoCount);

        Assert.IsTrue(page.TrySave());

        Assert.AreEqual(0, page.PageUndoCount, "the page history is empty");
        Assert.AreEqual(0, page.PageRedoCount);
        Assert.IsFalse(page.History.UndoCommand.CanExecute(null));
        Assert.IsFalse(page.History.RedoCommand.CanExecute(null));
        Assert.AreEqual(0, fixture.History.UndoCount, "the session history is empty too");
        Assert.AreEqual(0, fixture.History.RedoCount);
    }

    [TestMethod, TestCategory("Unit")]
    public void FailedSave_KeepsBothHistories()
    {
        using var fixture = BacklogFixture.Create(Today);
        var items = fixture.Seed("Pay rent", "Call mum");
        fixture.Service.ToggleStatus(items[1].Id);
        using var page = fixture.NewItemPage(items[0].Id);
        page.BeginTextEdit(ItemTextField.Title);
        page.Title = "Pay the rent";
        page.EndTextEdit();
        Assert.IsTrue(fixture.Items.Delete(items[0].Id), "the ITEM is removed behind the service");

        Assert.IsFalse(page.TrySave());

        Assert.AreEqual(1, page.PageUndoCount, "the page step is still there");
        Assert.IsTrue(page.History.UndoCommand.CanExecute(null));
        Assert.AreEqual(1, fixture.History.UndoCount, "the session step is still there");
    }

    [TestMethod, TestCategory("Unit")]
    public void SaveWhileTyping_LeavesNoStepBehind()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed("Pay rent")[0];
        using var page = fixture.NewItemPage(item.Id);
        page.BeginTextEdit(ItemTextField.Title);
        page.Title = "Pay the rent";

        Assert.IsTrue(page.TrySave());
        page.EndTextEdit();

        Assert.AreEqual(0, page.PageUndoCount, "leaving the field after a Save adds no step (Pitfall 13a)");
        Assert.IsFalse(page.History.UndoCommand.CanExecute(null));
        Assert.AreEqual("Nothing to undo", page.History.UndoToolTip);
    }

    [TestMethod, TestCategory("Unit")]
    public void NewEditAfterUndo_DiscardsRedo()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed("Pay rent")[0];
        using var page = fixture.NewItemPage(item.Id);
        page.BeginTextEdit(ItemTextField.Title);
        page.Title = "Pay the rent";
        page.EndTextEdit();
        page.History.UndoCommand.Execute(null);
        Assert.AreEqual(1, page.PageRedoCount);

        page.BeginTextEdit(ItemTextField.Description);
        page.Description = "By the 5th";
        page.EndTextEdit();

        Assert.AreEqual(0, page.PageRedoCount, "a new edit after an Undo discards the redo steps");
        Assert.IsFalse(page.History.RedoCommand.CanExecute(null));
        Assert.AreEqual(1, page.PageUndoCount);
    }

    [TestMethod, TestCategory("Unit")]
    public void TheHistoryKeepsFiftySteps()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed("Pay rent")[0];
        using var page = fixture.NewItemPage(item.Id);

        for (var visit = 1; visit <= 51; visit++)
        {
            page.BeginTextEdit(ItemTextField.Title);
            page.Title = "Title " + visit;
            page.EndTextEdit();
        }

        Assert.AreEqual(50, page.PageUndoCount, "at most 50 steps are kept");
        for (var undone = 0; undone < 50; undone++)
        {
            page.History.UndoCommand.Execute(null);
        }

        Assert.AreEqual("Title 1", page.Title, "the oldest step (Pay rent to Title 1) was dropped");
        Assert.IsFalse(page.History.UndoCommand.CanExecute(null));
    }

    [TestMethod, TestCategory("Unit")]
    public void LineBreaks_BecomeSpacesWhenTheVisitIsCommitted()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed("Pay rent")[0];
        using var page = fixture.NewItemPage(item.Id);

        page.BeginTextEdit(ItemTextField.Title);
        page.Title = "a\r\n\r\nb";
        page.EndTextEdit();

        Assert.AreEqual("a b", page.Title, "each run of line breaks became one space");
        page.History.UndoCommand.Execute(null);
        Assert.AreEqual("Pay rent", page.Title);
        page.History.RedoCommand.Execute(null);
        Assert.AreEqual("a b", page.Title, "the step's Redo restores the committed text");
    }

    [TestMethod, TestCategory("Unit")]
    public void LineBreaksInTheDescription_BecomeSpacesToo()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed("Pay rent")[0];
        using var page = fixture.NewItemPage(item.Id);

        page.BeginTextEdit(ItemTextField.Description);
        page.Description = "one\ntwo";
        page.EndTextEdit();

        Assert.AreEqual("one two", page.Description);
        Assert.AreEqual("Undo: Edit description", page.History.UndoToolTip);
    }

    [TestMethod, TestCategory("Unit")]
    public void AStepIsRecordedOnlyWhenTheDraftDiffersByOrdinalValue()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed("Pay rent")[0];
        using var page = fixture.NewItemPage(item.Id);

        page.BeginTextEdit(ItemTextField.Title);
        page.Title = "Pay rent ";
        page.EndTextEdit();
        Assert.AreEqual(1, page.PageUndoCount, "a trailing space is a difference (no trimming)");

        page.BeginTextEdit(ItemTextField.Title);
        page.Title = "Pay rent";
        page.Title = "Pay rent ";
        page.EndTextEdit();
        Assert.AreEqual(1, page.PageUndoCount, "typing and removing the same text records nothing");
    }

    [TestMethod, TestCategory("Unit")]
    public void AnUntouchedPage_HasNothingToUndoOrRedo()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed("Pay rent")[0];
        using var page = fixture.NewItemPage(item.Id);

        Assert.IsFalse(page.History.UndoCommand.CanExecute(null));
        Assert.IsFalse(page.History.RedoCommand.CanExecute(null));
        Assert.AreEqual("Nothing to undo", page.History.UndoToolTip);
        Assert.AreEqual("Nothing to redo", page.History.RedoToolTip);
    }
}
