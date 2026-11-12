using Todo2026.App.ViewModels.Dialogs;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

// The Undo/Redo command pair shared by the header buttons and the window shortcuts (APP-05, APP-06, D-18).
[TestClass]
public sealed class SessionHistoryCommandsTests
{
    private static readonly DateOnly Today = new(2026, 11, 10);
    private static readonly bool[] UndoThenRedoDirections = [true, false];

    [TestMethod, TestCategory("Unit")]
    public void Commands_AreDisabled_WhenTheHistoryIsEmpty()
    {
        using var fixture = BacklogFixture.Create(Today);

        Assert.AreEqual(0, fixture.History.UndoCount);
        Assert.IsFalse(fixture.SessionHistory.UndoCommand.CanExecute(null));
        Assert.IsFalse(fixture.SessionHistory.RedoCommand.CanExecute(null));
    }

    [TestMethod, TestCategory("Unit")]
    public void UndoThenRedo_RunTheStep_AndRaiseApplied()
    {
        using var fixture = BacklogFixture.Create(Today);
        var created = fixture.Service.Create("Pay rent", "");
        var applied = new List<bool>();
        fixture.SessionHistory.Applied += (_, args) => applied.Add(args.IsUndo);
        Assert.IsTrue(fixture.SessionHistory.UndoCommand.CanExecute(null));
        Assert.IsFalse(fixture.SessionHistory.RedoCommand.CanExecute(null));

        fixture.SessionHistory.UndoCommand.Execute(null);
        Assert.IsNull(fixture.Items.FindById(created.Id));
        Assert.IsFalse(fixture.SessionHistory.UndoCommand.CanExecute(null));
        Assert.IsTrue(fixture.SessionHistory.RedoCommand.CanExecute(null));

        fixture.SessionHistory.RedoCommand.Execute(null);
        Assert.IsNotNull(fixture.Items.FindById(created.Id));
        CollectionAssert.AreEqual(UndoThenRedoDirections, applied);
    }

    [TestMethod, TestCategory("Unit")]
    public void CanExecuteChanged_IsRaised_WhenTheHistoryChanges()
    {
        using var fixture = BacklogFixture.Create(Today);
        var raised = 0;
        fixture.SessionHistory.UndoCommand.CanExecuteChanged += (_, _) => raised++;

        fixture.Service.Create("Pay rent", "");

        Assert.IsTrue(raised > 0);
    }

    [TestMethod, TestCategory("Unit")]
    public void Commands_AreDisabled_WhileADialogIsOpen()
    {
        using var fixture = BacklogFixture.Create(Today);
        fixture.Service.Create("Pay rent", "");
        Assert.IsTrue(fixture.SessionHistory.UndoCommand.CanExecute(null));

        _ = fixture.Dialogs.ShowAsync(new CaptureItemDialogViewModel());
        Assert.IsFalse(fixture.SessionHistory.UndoCommand.CanExecute(null), "Undo while a dialog is open");
        Assert.IsFalse(fixture.SessionHistory.RedoCommand.CanExecute(null));

        ((CaptureItemDialogViewModel)fixture.Dialogs.Current!).CancelCommand.Execute(null);
        Assert.IsTrue(fixture.SessionHistory.UndoCommand.CanExecute(null), "Undo after the dialog closed");
    }

    [TestMethod, TestCategory("Unit")]
    public void Commands_AreDisabled_WhenNotAvailable()
    {
        using var fixture = BacklogFixture.Create(Today);
        fixture.Service.Create("Pay rent", "");
        fixture.History.Undo();
        Assert.IsTrue(fixture.SessionHistory.RedoCommand.CanExecute(null));

        fixture.SessionHistory.IsAvailable = false;

        Assert.IsFalse(fixture.SessionHistory.UndoCommand.CanExecute(null));
        Assert.IsFalse(fixture.SessionHistory.RedoCommand.CanExecute(null));

        fixture.SessionHistory.IsAvailable = true;
        Assert.IsTrue(fixture.SessionHistory.RedoCommand.CanExecute(null));
    }

    [TestMethod, TestCategory("Unit")]
    public void NewStep_DiscardsTheStepsThatCouldBeRedone()
    {
        using var fixture = BacklogFixture.Create(Today);
        fixture.Service.Create("one", "");
        fixture.History.Undo();
        Assert.IsTrue(fixture.SessionHistory.RedoCommand.CanExecute(null));

        fixture.Service.Create("two", "");

        Assert.IsFalse(fixture.SessionHistory.RedoCommand.CanExecute(null));
        Assert.AreEqual(1, fixture.History.UndoCount);
    }
}
