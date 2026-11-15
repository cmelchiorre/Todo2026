using Todo2026.App.Services;
using Todo2026.App.ViewModels;
using Todo2026.App.ViewModels.Dialogs;
using Todo2026.Core.Actions;
using Todo2026.Core.Backlog;
using Todo2026.Core.History;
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
        fixture.AnswerConfirmation(true);
        Assert.IsNull(fixture.Items.FindById(created.Id));
        Assert.IsFalse(fixture.SessionHistory.UndoCommand.CanExecute(null));
        Assert.IsTrue(fixture.SessionHistory.RedoCommand.CanExecute(null));

        fixture.SessionHistory.RedoCommand.Execute(null);
        Assert.IsNotNull(fixture.Items.FindById(created.Id));
        CollectionAssert.AreEqual(UndoThenRedoDirections, applied);
    }

    [TestMethod, TestCategory("Unit")]
    public void UndoOfCreate_AsksFirst_AndCancelChangesNothing()
    {
        using var fixture = BacklogFixture.Create(Today);
        var created = fixture.Service.Create("Pay rent", "");
        var storeBefore = fixture.StoreSnapshot();

        fixture.SessionHistory.UndoCommand.Execute(null);

        var dialog = fixture.ConfirmationDialog;
        Assert.IsNotNull(dialog, "the Undo of a Create asks first");
        Assert.AreEqual("Undo?", dialog.Heading);
        Assert.AreEqual("Undo", dialog.ConfirmLabel);
        Assert.AreEqual(
            "Undo \"Create 'Pay rent'\"? The ITEM 'Pay rent' will be removed. Redo can bring it back until your next change.",
            dialog.Message);
        Assert.IsNotNull(fixture.Items.FindById(created.Id), "nothing changed while the dialog is open");

        fixture.AnswerConfirmation(false);

        Assert.AreEqual(storeBefore, fixture.StoreSnapshot());
        Assert.AreEqual(1, fixture.History.UndoCount);
        Assert.AreEqual(0, fixture.History.RedoCount);
        Assert.IsNotNull(fixture.Items.FindById(created.Id));
        Assert.IsFalse(fixture.Dialogs.IsOpen);
    }

    [TestMethod, TestCategory("Unit")]
    public void UndoOfCreate_Confirmed_RemovesTheItem()
    {
        using var fixture = BacklogFixture.Create(Today);
        var created = fixture.Service.Create("Pay rent", "");

        fixture.SessionHistory.UndoCommand.Execute(null);
        fixture.AnswerConfirmation(true);

        Assert.IsNull(fixture.Items.FindById(created.Id));
        Assert.AreEqual(0, fixture.History.UndoCount);
        Assert.AreEqual(1, fixture.History.RedoCount);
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
    public void Tooltips_NameTheNextStep()
    {
        using var fixture = BacklogFixture.Create(Today);
        Assert.AreEqual("Nothing to undo", fixture.SessionHistory.UndoToolTip);
        Assert.AreEqual("Nothing to redo", fixture.SessionHistory.RedoToolTip);
        var changed = new List<string>();
        fixture.SessionHistory.PropertyChanged += (_, args) => changed.Add(args.PropertyName!);

        fixture.Service.Create("Pay rent", "");
        Assert.AreEqual("Undo: Create 'Pay rent'", fixture.SessionHistory.UndoToolTip);
        Assert.AreEqual("Nothing to redo", fixture.SessionHistory.RedoToolTip);
        CollectionAssert.Contains(changed, nameof(SessionHistoryCommands.UndoToolTip));

        fixture.History.Undo();
        Assert.AreEqual("Nothing to undo", fixture.SessionHistory.UndoToolTip);
        Assert.AreEqual("Redo: Create 'Pay rent'", fixture.SessionHistory.RedoToolTip);
        CollectionAssert.Contains(changed, nameof(SessionHistoryCommands.RedoToolTip));
    }

    [TestMethod, TestCategory("Unit")]
    public void History_KeepsTwentyStepsWithCapacityTwenty_AndFiftyByDefault()
    {
        using var fixture = BacklogFixture.Create(Today);
        var small = new ChangeHistory(20);
        var smallService = new BacklogService(fixture.Data, fixture.Items, fixture.Backlog, small, fixture.Time);

        for (var i = 1; i <= 25; i++)
        {
            smallService.Create("item " + i, "");
        }

        Assert.AreEqual(20, small.UndoCount);
        while (small.Undo())
        {
        }

        Assert.AreEqual(5, fixture.Items.GetAll().Count, "the five oldest creations can no longer be undone");

        for (var i = 1; i <= 60; i++)
        {
            fixture.Service.Create("more " + i, "");
        }

        Assert.AreEqual(50, fixture.History.UndoCount);
        Assert.AreEqual(ChangeHistory.DefaultCapacity, fixture.History.Capacity);
    }

    [TestMethod, TestCategory("Unit")]
    public void Commands_AreUnavailable_WhileTheItemPageIsOpen()
    {
        using var fixture = BacklogFixture.Create(Today);
        fixture.Service.Create("Pay rent", "");
        var entries = new List<NavigationEntry>
        {
            new(ActionRegistry.DashboardShowBacklog, "Icon.Backlog", "Nav.Backlog", true, () => fixture.NewPage()),
        };
        var dashboard = new DashboardViewModel(
            entries,
            ActionRegistry.DashboardShowBacklog.Id,
            fixture.Notifications,
            fixture.Dialogs,
            fixture.Navigator,
            id => new ItemPageViewModel(fixture.Items.FindById(id)!, fixture.Navigator),
            fixture.SessionHistory);
        Assert.IsTrue(fixture.SessionHistory.UndoCommand.CanExecute(null));

        dashboard.ShowItemPage(fixture.Items.GetAll()[0].Id);

        Assert.IsFalse(fixture.SessionHistory.UndoCommand.CanExecute(null));
        Assert.IsFalse(fixture.SessionHistory.RedoCommand.CanExecute(null));

        dashboard.CloseItemPage();

        Assert.IsTrue(fixture.SessionHistory.UndoCommand.CanExecute(null));
    }

    [TestMethod, TestCategory("Unit")]
    public void FailedUndo_ShowsOneCalmNotice()
    {
        using var fixture = BacklogFixture.Create(Today);
        var created = fixture.Service.Create("Pay rent", "");
        fixture.Items.Delete(created.Id);
        var storeBefore = fixture.StoreSnapshot();

        fixture.SessionHistory.UndoCommand.Execute(null);
        fixture.AnswerConfirmation(true);

        var notice = fixture.Notifications.Items.Single();
        Assert.AreEqual("Undo failed", notice.Title);
        Assert.IsTrue(notice.Detail.EndsWith("Your data is unchanged.", StringComparison.Ordinal), notice.Detail);
        AssertCalm(notice.Detail);
        Assert.AreEqual(storeBefore, fixture.StoreSnapshot());
        Assert.AreEqual(1, fixture.History.UndoCount, "the step is still on top, so the USER can retry it");
        Assert.AreEqual(0, fixture.History.RedoCount);
    }

    [TestMethod, TestCategory("Unit")]
    public void FailedRedo_ShowsRedoFailed()
    {
        using var fixture = BacklogFixture.Create(Today);
        var created = fixture.Service.Create("Pay rent", "");
        fixture.History.Undo();
        fixture.Items.Insert(created);
        var storeBefore = fixture.StoreSnapshot();

        fixture.SessionHistory.RedoCommand.Execute(null);

        var notice = fixture.Notifications.Items.Single();
        Assert.AreEqual("Redo failed", notice.Title);
        Assert.IsTrue(notice.Detail.EndsWith("Your data is unchanged.", StringComparison.Ordinal), notice.Detail);
        AssertCalm(notice.Detail);
        Assert.AreEqual(storeBefore, fixture.StoreSnapshot());
        Assert.AreEqual(0, fixture.History.UndoCount);
        Assert.AreEqual(1, fixture.History.RedoCount);
    }

    [TestMethod, TestCategory("Unit")]
    public void SuccessfulUndoAndRedo_ShowNoNotice()
    {
        using var fixture = BacklogFixture.Create(Today);
        fixture.Service.Create("Pay rent", "");

        fixture.SessionHistory.UndoCommand.Execute(null);
        fixture.AnswerConfirmation(true);
        fixture.SessionHistory.RedoCommand.Execute(null);

        Assert.AreEqual(0, fixture.Notifications.Items.Count, "no toast on success (D-17)");
    }

    [TestMethod, TestCategory("Unit")]
    public void ThrowingAppliedSubscriber_DoesNotReportAFailedUndo()
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = fixture.Seed("one");
        fixture.Service.ToggleStatus(seeded[0].Id);
        var laterSubscriberRan = false;
        fixture.SessionHistory.Applied += (_, _) => throw new InvalidOperationException("the view failed");
        fixture.SessionHistory.Applied += (_, _) => laterSubscriberRan = true;

        fixture.SessionHistory.UndoCommand.Execute(null);

        var notice = fixture.Notifications.Items.Single();
        Assert.AreEqual("The list could not be refreshed", notice.Title);
        Assert.IsTrue(notice.Detail.EndsWith("Reopen the page to reload it.", StringComparison.Ordinal), notice.Detail);
        Assert.IsFalse(notice.Detail.Contains("Your data is unchanged", StringComparison.Ordinal), notice.Detail);
        Assert.IsTrue(laterSubscriberRan, "the other subscribers still run");
        Assert.AreEqual(0, fixture.History.UndoCount);
        Assert.AreEqual(1, fixture.History.RedoCount, "the committed step moved to the other stack");
    }

    [TestMethod, TestCategory("Unit")]
    public void ThrowingAppliedSubscriber_DoesNotReportAFailedRedo()
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = fixture.Seed("one");
        fixture.Service.ToggleStatus(seeded[0].Id);
        fixture.SessionHistory.UndoCommand.Execute(null);
        fixture.SessionHistory.Applied += (_, _) => throw new InvalidOperationException("the view failed");

        fixture.SessionHistory.RedoCommand.Execute(null);

        var notice = fixture.Notifications.Items.Single();
        Assert.AreEqual("The list could not be refreshed", notice.Title);
        Assert.IsTrue(notice.Detail.EndsWith("Reopen the page to reload it.", StringComparison.Ordinal), notice.Detail);
        Assert.IsFalse(notice.Detail.Contains("Your data is unchanged", StringComparison.Ordinal), notice.Detail);
        Assert.AreEqual(1, fixture.History.UndoCount);
        Assert.AreEqual(0, fixture.History.RedoCount);
    }

    // No technical dump and no blaming wording (prohibition on the Undo failed and Redo failed notices).
    private static void AssertCalm(string detail)
    {
        foreach (var forbidden in new[] { "Exception", "   at ", "LiteDB", "damaged", "your fault", "You " })
        {
            Assert.IsFalse(detail.Contains(forbidden, StringComparison.Ordinal), $"'{forbidden}' in: {detail}");
        }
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
