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
