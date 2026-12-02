using System.Windows.Input;
using Todo2026.App.Services;
using Todo2026.App.ViewModels;
using Todo2026.App.ViewModels.Dialogs;
using Todo2026.Core.Actions;
using Todo2026.Core.Backlog;
using Todo2026.Core.Domain;
using Todo2026.Core.History;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

// The Undo/Redo command pair shared by the header buttons and the window shortcuts (APP-05, APP-06, D-18).
[TestClass]
public sealed class SessionHistoryCommandsTests
{
    private static readonly DateOnly Today = new(2026, 11, 10);
    private static readonly bool[] UndoThenRedoDirections = [true, false];
    private static readonly string[] FlushThenUndo = ["flush", "undo"];

    [TestMethod, TestCategory("Unit")]
    public void Commands_AreDisabled_WhenTheHistoryIsEmpty()
    {
        using var fixture = BacklogFixture.Create(Today);

        Assert.AreEqual(0, fixture.History.UndoCount);
        Assert.IsFalse(fixture.SessionHistory.UndoCommand.CanExecute(null));
        Assert.IsFalse(fixture.SessionHistory.RedoCommand.CanExecute(null));
    }

    [TestMethod, TestCategory("Unit")]
    public void APendingEdit_EnablesUndo_NamesIt_DisablesRedo_AndIsFlushedFirst()
    {
        var log = new List<string>();
        var history = new ChangeHistory();
        var pending = new FakePendingEdit(log) { PendingDescription = "Edit title" };
        var commands = new SessionHistoryCommands(history, new DialogHost(), new NotificationCenter()) { PendingEdit = pending };

        Assert.IsTrue(commands.UndoCommand.CanExecute(null), "an uncommitted edit can be undone");
        Assert.AreEqual("Undo: Edit title", commands.UndoToolTip);
        Assert.IsFalse(commands.RedoCommand.CanExecute(null));
        Assert.AreEqual("Nothing to redo", commands.RedoToolTip);

        // The pending edit becomes the step when it is flushed: the history runs only after Flush.
        pending.OnFlush = () => history.Push(new HistoryStep("Edit title", () => log.Add("undo"), () => log.Add("redo")));
        commands.UndoCommand.Execute(null);

        CollectionAssert.AreEqual(FlushThenUndo, log);
    }

    [TestMethod, TestCategory("Unit")]
    public void APendingEdit_DisablesRedo_EvenWithARedoStep()
    {
        var history = new ChangeHistory();
        history.Push(new HistoryStep("Edit title", () => { }, () => { }));
        history.Undo();
        var pending = new FakePendingEdit([]);
        var commands = new SessionHistoryCommands(history, new DialogHost(), new NotificationCenter()) { PendingEdit = pending };
        Assert.IsTrue(commands.RedoCommand.CanExecute(null), "a redo step is available while nothing is pending");
        Assert.AreEqual("Redo: Edit title", commands.RedoToolTip);

        pending.PendingDescription = "Edit description";
        commands.NotifyPendingChanged();

        Assert.IsFalse(commands.RedoCommand.CanExecute(null), "a new edit discards the redo steps, so Redo is off");
        Assert.AreEqual("Nothing to redo", commands.RedoToolTip);
        Assert.AreEqual("Undo: Edit description", commands.UndoToolTip);
    }

    [TestMethod, TestCategory("Unit")]
    public void WithoutAPendingEdit_NothingChanges()
    {
        var history = new ChangeHistory();
        var commands = new SessionHistoryCommands(history, new DialogHost(), new NotificationCenter());

        Assert.IsNull(commands.PendingEdit);
        Assert.IsFalse(commands.UndoCommand.CanExecute(null));
        Assert.AreEqual("Nothing to undo", commands.UndoToolTip);
        Assert.AreEqual("Nothing to redo", commands.RedoToolTip);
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
    public void UndoOfACreateTag_AsksAndNamesTheTag()
    {
        using var fixture = BacklogFixture.Create(Today);
        var undone = 0;
        fixture.History.Push(new HistoryStep("Create TAG 'work'", () => undone++, () => { })
        {
            OriginPage = SessionPage.Settings,
            UndoRemoves = new RemovedEntity(RemovedEntityKind.Tag, "work"),
        });

        fixture.SessionHistory.UndoCommand.Execute(null);

        Assert.AreEqual(
            "Undo \"Create TAG 'work'\"? The TAG 'work' will be removed. Redo can bring it back until your next change.",
            fixture.ConfirmationDialog!.Message);
        Assert.AreEqual(0, undone, "nothing ran before the confirmation");

        fixture.AnswerConfirmation(true);

        Assert.AreEqual(1, undone);
    }

    [TestMethod, TestCategory("Unit")]
    public void RedoOfADeleteTag_AsksAndNamesTheTag()
    {
        using var fixture = BacklogFixture.Create(Today);
        var redone = 0;
        PushUndoneDeleteTag(fixture, () => redone++);

        fixture.SessionHistory.RedoCommand.Execute(null);

        var dialog = fixture.ConfirmationDialog;
        Assert.IsNotNull(dialog, "the Redo of a Delete TAG asks first");
        Assert.AreEqual("Redo?", dialog.Heading);
        Assert.AreEqual("Redo", dialog.ConfirmLabel);
        Assert.AreEqual(
            "Redo \"Delete TAG 'work'\"? The TAG 'work' will be removed. Undo can bring it back until your next change.",
            dialog.Message);
        Assert.AreEqual(0, redone, "nothing ran before the confirmation");

        fixture.AnswerConfirmation(true);

        Assert.AreEqual(1, redone);
        Assert.AreEqual(1, fixture.History.UndoCount);
        Assert.AreEqual(0, fixture.History.RedoCount);
    }

    [TestMethod, TestCategory("Unit")]
    public void CancelOfARedo_LeavesStoreAndStacksUnchanged()
    {
        using var fixture = BacklogFixture.Create(Today);
        var redone = 0;
        PushUndoneDeleteTag(fixture, () => redone++);
        var storeBefore = fixture.StoreSnapshot();

        fixture.SessionHistory.RedoCommand.Execute(null);
        fixture.AnswerConfirmation(false);

        Assert.AreEqual(0, redone);
        Assert.AreEqual(1, fixture.History.RedoCount);
        Assert.AreEqual(0, fixture.History.UndoCount);
        Assert.AreEqual(storeBefore, fixture.StoreSnapshot());
        Assert.IsFalse(fixture.Dialogs.IsOpen);
    }

    [TestMethod, TestCategory("Unit")]
    public void UndoOfAnEditTag_DoesNotAsk()
    {
        using var fixture = BacklogFixture.Create(Today);
        var undone = 0;
        fixture.History.Push(new HistoryStep("Edit TAG 'work'", () => undone++, () => { }) { OriginPage = SessionPage.Settings });

        fixture.SessionHistory.UndoCommand.Execute(null);

        Assert.IsFalse(fixture.Dialogs.IsOpen, "an Undo that removes nothing runs at once");
        Assert.AreEqual(1, undone);
    }

    [TestMethod, TestCategory("Unit")]
    public void RedoOfACreate_DoesNotAsk()
    {
        using var fixture = BacklogFixture.Create(Today);
        var created = fixture.Service.Create("Pay rent", "");
        fixture.SessionHistory.UndoCommand.Execute(null);
        fixture.AnswerConfirmation(true);

        fixture.SessionHistory.RedoCommand.Execute(null);

        Assert.IsFalse(fixture.Dialogs.IsOpen, "the Redo of a Create removes nothing");
        Assert.IsNotNull(fixture.Items.FindById(created.Id));
    }

    [TestMethod, TestCategory("Unit")]
    public void FailedConfirmedUndo_ShowsUndoFailed_AndARetryAsksAgain()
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
        Assert.AreEqual(storeBefore, fixture.StoreSnapshot());
        Assert.AreEqual(1, fixture.History.UndoCount);
        Assert.AreEqual(0, fixture.History.RedoCount);

        fixture.SessionHistory.UndoCommand.Execute(null);

        Assert.IsNotNull(fixture.ConfirmationDialog, "a retry asks again (APP-08)");
        fixture.AnswerConfirmation(false);
    }

    [TestMethod, TestCategory("Unit")]
    public void UndoOfAStepMadeOnAnotherPage_AsksFirst_NamingThatPage()
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = fixture.Seed("Pay rent");
        fixture.Service.Archive(seeded[0].Id);
        fixture.SessionHistory.ActivePage = SessionPage.Settings;
        var storeBefore = fixture.StoreSnapshot();

        fixture.SessionHistory.UndoCommand.Execute(null);

        var dialog = fixture.ConfirmationDialog;
        Assert.IsNotNull(dialog, "the Undo of a step made on another page asks first");
        Assert.AreEqual("Undo?", dialog.Heading);
        Assert.AreEqual("Undo", dialog.ConfirmLabel);
        Assert.AreEqual("Undo \"Archive 'Pay rent'\"? This change was made on the BACKLOG page.", dialog.Message);
        Assert.AreEqual(storeBefore, fixture.StoreSnapshot(), "nothing changed while the dialog is open");

        fixture.AnswerConfirmation(false);

        Assert.AreEqual(storeBefore, fixture.StoreSnapshot());
        Assert.AreEqual(1, fixture.History.UndoCount);
        Assert.AreEqual(0, fixture.History.RedoCount);
        Assert.IsFalse(fixture.Dialogs.IsOpen);

        fixture.SessionHistory.UndoCommand.Execute(null);
        fixture.AnswerConfirmation(true);

        var restored = fixture.Items.FindById(seeded[0].Id)!;
        Assert.AreEqual(Todo2026.Core.Domain.ItemStatus.Open, restored.Status);
        CollectionAssert.AreEqual(new[] { seeded[0].Id }, fixture.Backlog.GetOrderedBacklog().Select(item => item.Id).ToArray());
        Assert.AreEqual(0, fixture.History.UndoCount);
        Assert.AreEqual(1, fixture.History.RedoCount);
    }

    [TestMethod, TestCategory("Unit")]
    public void UndoOnTheSamePage_DoesNotAsk()
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = fixture.Seed("Pay rent");
        fixture.Service.Archive(seeded[0].Id);
        fixture.SessionHistory.ActivePage = SessionPage.Backlog;

        fixture.SessionHistory.UndoCommand.Execute(null);

        Assert.IsFalse(fixture.Dialogs.IsOpen, "a step made on the active page runs at once");
        Assert.AreEqual(Todo2026.Core.Domain.ItemStatus.Open, fixture.Items.FindById(seeded[0].Id)!.Status);
        Assert.AreEqual(1, fixture.History.RedoCount);
    }

    [TestMethod, TestCategory("Unit")]
    public void RedoOfAStepMadeOnAnotherPage_AsksFirst()
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = fixture.Seed("Pay rent");
        fixture.Service.Archive(seeded[0].Id);
        fixture.SessionHistory.ActivePage = SessionPage.Backlog;
        fixture.SessionHistory.UndoCommand.Execute(null);
        Assert.IsFalse(fixture.Dialogs.IsOpen, "the Undo on the same page does not ask");
        fixture.SessionHistory.ActivePage = SessionPage.Archive;

        fixture.SessionHistory.RedoCommand.Execute(null);

        var dialog = fixture.ConfirmationDialog;
        Assert.IsNotNull(dialog, "the Redo of a step made on another page asks first");
        Assert.AreEqual("Redo?", dialog.Heading);
        Assert.AreEqual("Redo", dialog.ConfirmLabel);
        Assert.AreEqual("Redo \"Archive 'Pay rent'\"? This change was made on the BACKLOG page.", dialog.Message);
        Assert.AreEqual(Todo2026.Core.Domain.ItemStatus.Open, fixture.Items.FindById(seeded[0].Id)!.Status, "nothing ran yet");

        fixture.AnswerConfirmation(true);

        Assert.AreEqual(Todo2026.Core.Domain.ItemStatus.Archived, fixture.Items.FindById(seeded[0].Id)!.Status);
        Assert.AreEqual(1, fixture.History.UndoCount);
        Assert.AreEqual(0, fixture.History.RedoCount);
    }

    [TestMethod, TestCategory("Unit")]
    public void UndoOfACreateMadeOnAnotherPage_NamesThePageAndTheItem()
    {
        using var fixture = BacklogFixture.Create(Today);
        fixture.Service.Create("Pay rent", "");
        fixture.SessionHistory.ActivePage = SessionPage.Settings;

        fixture.SessionHistory.UndoCommand.Execute(null);

        Assert.AreEqual(
            "Undo \"Create 'Pay rent'\"? This change was made on the BACKLOG page. The ITEM 'Pay rent' will be removed. Redo can bring it back until your next change.",
            fixture.ConfirmationDialog!.Message);
        fixture.AnswerConfirmation(false);
    }

    // Only the step the confirmation named may run (APP-07 edge, T-2-33).
    [TestMethod, TestCategory("Unit")]
    public void HistoryChangedWhileTheDialogWasOpen_ConfirmChangesNothing()
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = fixture.Seed("two");
        var created = fixture.Service.Create("one", "");
        fixture.SessionHistory.UndoCommand.Execute(null);
        Assert.IsNotNull(fixture.ConfirmationDialog, "the Undo of a Create asks first");

        fixture.Service.ToggleStatus(seeded[0].Id);
        var storeBefore = fixture.StoreSnapshot();
        fixture.AnswerConfirmation(true);

        Assert.AreEqual(storeBefore, fixture.StoreSnapshot(), "neither the toggle nor the Create was undone");
        Assert.AreEqual(Todo2026.Core.Domain.ItemStatus.Scheduled, fixture.Items.FindById(seeded[0].Id)!.Status);
        Assert.IsNotNull(fixture.Items.FindById(created.Id), "'one' still exists");
        Assert.AreEqual(2, fixture.History.UndoCount);
        Assert.AreEqual(0, fixture.History.RedoCount);
        Assert.AreEqual(0, fixture.Notifications.Items.Count, "no notice either");
    }

    [TestMethod, TestCategory("Unit")]
    public void HistoryEmptiedWhileTheDialogWasOpen_ConfirmChangesNothing()
    {
        using var fixture = BacklogFixture.Create(Today);
        var created = fixture.Service.Create("one", "");
        fixture.SessionHistory.UndoCommand.Execute(null);
        Assert.IsNotNull(fixture.ConfirmationDialog, "the Undo of a Create asks first");

        fixture.History.Clear();
        var storeBefore = fixture.StoreSnapshot();
        fixture.AnswerConfirmation(true);

        Assert.AreEqual(storeBefore, fixture.StoreSnapshot());
        Assert.IsNotNull(fixture.Items.FindById(created.Id), "'one' still exists");
        Assert.AreEqual(0, fixture.History.UndoCount);
        Assert.AreEqual(0, fixture.History.RedoCount);
        Assert.AreEqual(0, fixture.Notifications.Items.Count);
    }

    [TestMethod, TestCategory("Unit")]
    public void RedoChangedWhileTheDialogWasOpen_ConfirmChangesNothing()
    {
        using var fixture = BacklogFixture.Create(Today);
        var redoneB = 0;
        var redoneA = 0;
        fixture.History.Push(new HistoryStep("Step B", () => { }, () => redoneB++));
        fixture.History.Push(new HistoryStep("Delete TAG 'work'", () => { }, () => redoneA++)
        {
            OriginPage = SessionPage.Settings,
            RedoRemoves = new RemovedEntity(RemovedEntityKind.Tag, "work"),
        });
        fixture.History.Undo();
        fixture.SessionHistory.RedoCommand.Execute(null);
        Assert.IsNotNull(fixture.ConfirmationDialog, "the Redo of a Delete TAG asks first");

        fixture.History.Undo();
        Assert.AreEqual(2, fixture.History.RedoCount, "step B is now the next Redo");
        fixture.AnswerConfirmation(true);

        Assert.AreEqual(0, redoneA, "the step the dialog named did not run");
        Assert.AreEqual(0, redoneB, "the step the dialog did not name did not run either");
        Assert.AreEqual(2, fixture.History.RedoCount);
        Assert.AreEqual(0, fixture.History.UndoCount);
        Assert.AreEqual(0, fixture.Notifications.Items.Count);
    }

    [TestMethod, TestCategory("Unit")]
    public void OnTheItemPage_UndoAndRedoCannotExecute_AndOpenNoDialog()
    {
        using var fixture = BacklogFixture.Create(Today);
        var created = fixture.Service.Create("one", "");
        var redone = 0;
        fixture.History.Push(new HistoryStep("Delete TAG 'work'", () => { }, () => redone++)
        {
            OriginPage = SessionPage.Settings,
            RedoRemoves = new RemovedEntity(RemovedEntityKind.Tag, "work"),
        });
        fixture.History.Undo();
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
            id => fixture.NewItemPage(id),
            fixture.SessionHistory);
        dashboard.ShowItemPage(created.Id);
        var storeBefore = fixture.StoreSnapshot();

        Assert.IsFalse(fixture.SessionHistory.UndoCommand.CanExecute(null));
        Assert.IsFalse(fixture.SessionHistory.RedoCommand.CanExecute(null));

        fixture.SessionHistory.UndoCommand.Execute(null);
        Assert.IsFalse(fixture.Dialogs.IsOpen, "no Undo dialog opens on the ITEM PAGE");

        fixture.SessionHistory.RedoCommand.Execute(null);
        Assert.IsFalse(fixture.Dialogs.IsOpen, "no Redo dialog opens on the ITEM PAGE");
        Assert.AreEqual(storeBefore, fixture.StoreSnapshot());
        Assert.AreEqual(1, fixture.History.UndoCount);
        Assert.AreEqual(1, fixture.History.RedoCount);
        Assert.AreEqual(0, redone);
        Assert.AreEqual(0, fixture.Notifications.Items.Count);
    }

    [TestMethod, TestCategory("Unit")]
    public void UndoBehindAnOpenDialog_DoesNothing()
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = fixture.Seed("one", "two");
        fixture.Service.ToggleStatus(seeded[0].Id);
        fixture.Service.ToggleStatus(seeded[1].Id);
        fixture.History.Undo();
        var capture = new CaptureItemDialogViewModel();
        _ = fixture.Dialogs.ShowAsync(capture);

        // Checked one after the other: an Undo that ran would otherwise be redone by the Redo and hide itself.
        fixture.SessionHistory.UndoCommand.Execute(null);
        Assert.AreEqual(Todo2026.Core.Domain.ItemStatus.Scheduled, fixture.Items.FindById(seeded[0].Id)!.Status, "the Undo did not run behind the dialog");
        Assert.AreEqual(1, fixture.History.UndoCount);
        Assert.AreEqual(1, fixture.History.RedoCount);

        fixture.SessionHistory.RedoCommand.Execute(null);
        Assert.AreEqual(Todo2026.Core.Domain.ItemStatus.Open, fixture.Items.FindById(seeded[1].Id)!.Status, "the Redo did not run behind the dialog");
        Assert.AreEqual(1, fixture.History.UndoCount);
        Assert.AreEqual(1, fixture.History.RedoCount);
        Assert.AreSame(capture, fixture.Dialogs.Current, "the open dialog is still the capture dialog");
        Assert.AreEqual(0, fixture.Notifications.Items.Count);

        capture.CancelCommand.Execute(null);
    }

    [STATestMethod, TestCategory("Wpf")]
    public void ShortcutBindings_OpenTheSameConfirmation()
    {
        using var fixture = BacklogFixture.Create(Today);
        fixture.Service.Create("Pay rent", "");
        // every Dashboard action needs an entry: the window-level bindings cover all of them
        var entries = ActionRegistry.Dashboard
            .Select(action => new NavigationEntry(action, "Icon.Backlog", "Nav." + action.Id, true, () => fixture.NewPage()))
            .ToList();
        var dashboard = new DashboardViewModel(
            entries,
            ActionRegistry.DashboardShowBacklog.Id,
            fixture.Notifications,
            fixture.Dialogs,
            fixture.Navigator,
            id => fixture.NewItemPage(id),
            fixture.SessionHistory);
        var bindings = ActionKeyBindings.Create(ActionRegistry.WindowLevel, dashboard.CommandsByActionId);
        var ctrlZ = BindingFor(bindings, dashboard.CommandsByActionId["Undo"], Key.Z, ModifierKeys.Control);
        var ctrlY = BindingFor(bindings, dashboard.CommandsByActionId["Redo"], Key.Y, ModifierKeys.Control);
        var ctrlShiftZ = BindingFor(bindings, dashboard.CommandsByActionId["Redo"], Key.Z, ModifierKeys.Control | ModifierKeys.Shift);

        ctrlZ.Command.Execute(null);
        Assert.AreEqual("Undo?", fixture.ConfirmationDialog?.Heading, "Ctrl+Z asks");
        fixture.AnswerConfirmation(false);

        PushUndoneDeleteTag(fixture, () => { });
        ctrlY.Command.Execute(null);
        Assert.AreEqual("Redo?", fixture.ConfirmationDialog?.Heading, "Ctrl+Y asks");
        fixture.AnswerConfirmation(false);

        ctrlShiftZ.Command.Execute(null);
        Assert.AreEqual("Redo?", fixture.ConfirmationDialog?.Heading, "Ctrl+Shift+Z asks");
        fixture.AnswerConfirmation(false);
    }

    // A pending edit whose flush is recorded in the log, optionally running more work (pushing the step, like the page does).
    private sealed class FakePendingEdit(List<string> log) : IPendingEdit
    {
        public string? PendingDescription { get; set; }

        public Action? OnFlush { get; set; }

        public bool Flush()
        {
            log.Add("flush");
            OnFlush?.Invoke();
            return true;
        }
    }

    private static KeyBinding BindingFor(IReadOnlyList<KeyBinding> bindings, ICommand command, Key key, ModifierKeys modifiers) =>
        bindings.Single(binding => ReferenceEquals(binding.Command, command)
            && ((KeyGesture)binding.Gesture).Key == key
            && ((KeyGesture)binding.Gesture).Modifiers == modifiers);

    // A synthetic "Delete TAG 'work'" step (real TAG steps arrive in Phase 4) that was undone, so Redo is next.
    private static void PushUndoneDeleteTag(BacklogFixture fixture, Action redo)
    {
        fixture.History.Push(new HistoryStep("Delete TAG 'work'", () => { }, redo)
        {
            OriginPage = SessionPage.Settings,
            RedoRemoves = new RemovedEntity(RemovedEntityKind.Tag, "work"),
        });
        fixture.History.Undo();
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
            id => fixture.NewItemPage(id),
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

    // D-30, Phase 2 review IN-07: a ChangeHistory.Changed subscriber that throws after a committed change is a refresh failure,
    // never "Undo failed ... Your data is unchanged." nor an exception out of the write.
    private static void AssertRefreshNoticeOnly(BacklogFixture fixture)
    {
        var notice = fixture.Notifications.Items.Single();
        Assert.AreEqual("The list could not be refreshed", notice.Title);
        Assert.IsTrue(notice.Detail.EndsWith("Reopen the page to reload it.", StringComparison.Ordinal), notice.Detail);
        Assert.IsFalse(notice.Detail.Contains("Your data is unchanged", StringComparison.Ordinal), notice.Detail);
        AssertCalm(notice.Detail);
    }

    [TestMethod, TestCategory("Unit")]
    public void ThrowingChangedSubscriber_AfterACommittedUndo_ShowsTheRefreshNotice_NotUndoFailed()
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = fixture.Seed("one");
        fixture.Service.ToggleStatus(seeded[0].Id);
        fixture.History.Changed += (_, _) => throw new InvalidOperationException("the view failed");

        fixture.SessionHistory.UndoCommand.Execute(null);

        AssertRefreshNoticeOnly(fixture);
        Assert.AreEqual(0, fixture.History.UndoCount);
        Assert.AreEqual(1, fixture.History.RedoCount, "the committed step moved to the other stack");
        Assert.AreEqual(ItemStatus.Open, fixture.Items.FindById(seeded[0].Id)!.Status, "the Undo committed");
    }

    [TestMethod, TestCategory("Unit")]
    public void ThrowingChangedSubscriber_AfterACommittedRedo_ShowsTheRefreshNotice_NotRedoFailed()
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = fixture.Seed("one");
        fixture.Service.ToggleStatus(seeded[0].Id);
        fixture.SessionHistory.UndoCommand.Execute(null);
        fixture.History.Changed += (_, _) => throw new InvalidOperationException("the view failed");

        fixture.SessionHistory.RedoCommand.Execute(null);

        AssertRefreshNoticeOnly(fixture);
        Assert.AreEqual(1, fixture.History.UndoCount);
        Assert.AreEqual(0, fixture.History.RedoCount);
    }

    [TestMethod, TestCategory("Unit")]
    public void ThrowingChangedSubscriber_AfterACommittedWrite_DoesNotEscapeTheWrite()
    {
        using var fixture = BacklogFixture.Create(Today);
        fixture.History.Changed += (_, _) => throw new InvalidOperationException("the view failed");

        var created = fixture.Service.Create("Pay rent", "");

        Assert.AreEqual("Pay rent", fixture.Items.FindById(created.Id)!.Title);
        Assert.AreEqual(1, fixture.History.UndoCount, "the step was recorded");
        AssertRefreshNoticeOnly(fixture);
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

    // An ARCHIVED ITEM carrying the given TAG names, archived on 2026-11-01 and last modified on 2026-10-20.
    private static Todo2026.Core.Domain.Item ArchivedItem(string title, params string[] tags)
    {
        var item = Todo2026.Core.Domain.Item.Create(title, "", new DateOnly(2026, 10, 1));
        item.Tags = [.. tags];
        item.Status = Todo2026.Core.Domain.ItemStatus.Archived;
        item.ArchivedDate = new DateOnly(2026, 11, 1);
        item.LastModifiedDate = new DateOnly(2026, 10, 20);
        return item;
    }

    // D-15, flow 1b(b): the Undo of a Reopen removes the re-created TAG, so it asks first and names it; confirming puts the ITEM
    // back in the ARCHIVE exactly as it was. The Redo removes nothing and, on the same page, asks nothing.
    [TestMethod, TestCategory("Unit")]
    public void UndoOfAReopen_OnTheArchivePage_AsksNamingTheTag_AndRestoresTheArchivedItem()
    {
        using var fixture = BacklogFixture.Create(Today);
        var other = fixture.Seed("other");
        var item = ArchivedItem("Pay rent", "home");
        fixture.Items.Insert(item);
        var storeBefore = fixture.StoreSnapshot();
        fixture.ArchiveService.Reopen(item.Id);
        var home = fixture.Tags.FindByName("home")!;
        fixture.SessionHistory.ActivePage = SessionPage.Archive;

        fixture.SessionHistory.UndoCommand.Execute(null);

        var dialog = fixture.ConfirmationDialog;
        Assert.IsNotNull(dialog, "the Undo removes a TAG, so it asks first");
        Assert.AreEqual("Undo?", dialog.Heading);
        Assert.AreEqual(
            "Undo \"Reopen 'Pay rent'\"? The TAG(s) 'home' will be removed. Redo can bring it back until your next change.",
            dialog.Message);

        fixture.AnswerConfirmation(true);

        Assert.AreEqual(storeBefore, fixture.StoreSnapshot(), "ARCHIVED again with the old dates, out of the BACKLOG, TAG removed");
        CollectionAssert.AreEqual(new[] { other[0].Id }, fixture.Backlog.GetOrderedBacklog().Select(candidate => candidate.Id).ToArray());
        Assert.AreEqual(1, fixture.History.RedoCount);

        fixture.SessionHistory.RedoCommand.Execute(null);

        Assert.IsFalse(fixture.Dialogs.IsOpen, "the Redo of a Reopen removes nothing");
        Assert.AreEqual(home.Color, fixture.Tags.FindByName("home")!.Color, "the Redo uses the same color");
        Assert.AreEqual(Todo2026.Core.Domain.ItemStatus.Open, fixture.Items.FindById(item.Id)!.Status);
        Assert.AreEqual(0, fixture.Notifications.Items.Count);
    }

    // Flow 1b(a) and 1b(b) together: from the BACKLOG page the page sentence comes first, then the TAG sentence.
    [TestMethod, TestCategory("Unit")]
    public void UndoOfAReopen_FromTheBacklogPage_NamesTheArchivePage_AndTheTag()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = ArchivedItem("Pay rent", "home");
        fixture.Items.Insert(item);
        fixture.ArchiveService.Reopen(item.Id);
        fixture.SessionHistory.ActivePage = SessionPage.Backlog;

        fixture.SessionHistory.UndoCommand.Execute(null);

        Assert.AreEqual(
            "Undo \"Reopen 'Pay rent'\"? This change was made on the ARCHIVE page. The TAG(s) 'home' will be removed. "
            + "Redo can bring it back until your next change.",
            fixture.ConfirmationDialog!.Message);
        fixture.AnswerConfirmation(false);
    }

    // Empty edge: a Reopen that re-created no TAG is undone on the ARCHIVE page without a question, and from another page with
    // the page sentence only.
    [TestMethod, TestCategory("Unit")]
    public void UndoOfAReopenWithoutTags_AsksNothingAboutTags()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = ArchivedItem("Pay rent");
        fixture.Items.Insert(item);
        fixture.ArchiveService.Reopen(item.Id);

        fixture.SessionHistory.ActivePage = SessionPage.Backlog;
        fixture.SessionHistory.UndoCommand.Execute(null);
        Assert.AreEqual("Undo \"Reopen 'Pay rent'\"? This change was made on the ARCHIVE page.", fixture.ConfirmationDialog!.Message);
        fixture.AnswerConfirmation(false);

        fixture.SessionHistory.ActivePage = SessionPage.Archive;
        fixture.SessionHistory.UndoCommand.Execute(null);

        Assert.IsFalse(fixture.Dialogs.IsOpen, "nothing to ask on the page the change was made on");
        Assert.AreEqual(Todo2026.Core.Domain.ItemStatus.Archived, fixture.Items.FindById(item.Id)!.Status);
    }

    // Pitfall 10: several removed TAGs are named together, and "them" replaces "it".
    [TestMethod, TestCategory("Unit")]
    public void AStepRemovingSeveralTags_NamesThemTogether()
    {
        using var fixture = BacklogFixture.Create(Today);
        fixture.History.Push(new HistoryStep("Reopen 'Pay rent'", () => { }, () => { })
        {
            OriginPage = SessionPage.Archive,
            UndoRemoves = new RemovedEntity(RemovedEntityKind.Tag, "zeta") { Names = ["zeta", "alpha"] },
        });
        fixture.SessionHistory.ActivePage = SessionPage.Archive;

        fixture.SessionHistory.UndoCommand.Execute(null);

        Assert.AreEqual(
            "Undo \"Reopen 'Pay rent'\"? The TAG(s) 'zeta', 'alpha' will be removed. Redo can bring them back until your next change.",
            fixture.ConfirmationDialog!.Message);
        fixture.AnswerConfirmation(false);
    }

    // T-06-13: the re-created TAG was recolored after the Reopen: the confirmed Undo fails calmly and the step stays.
    [TestMethod, TestCategory("Unit")]
    public void UndoOfAReopen_AfterTheTagWasRecolored_ShowsUndoFailed_AndKeepsTheStep()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = ArchivedItem("Pay rent", "home");
        fixture.Items.Insert(item);
        fixture.ArchiveService.Reopen(item.Id);
        var home = fixture.Tags.FindByName("home")!;
        home.Color = "#000000";
        fixture.Tags.Update(home);
        fixture.SessionHistory.ActivePage = SessionPage.Archive;
        var storeBefore = fixture.StoreSnapshot();

        fixture.SessionHistory.UndoCommand.Execute(null);
        fixture.AnswerConfirmation(true);

        var notice = fixture.Notifications.Items.Single();
        Assert.AreEqual("Undo failed", notice.Title);
        Assert.IsTrue(notice.Detail.EndsWith("Your data is unchanged.", StringComparison.Ordinal), notice.Detail);
        Assert.AreEqual(storeBefore, fixture.StoreSnapshot());
        Assert.AreEqual(1, fixture.History.UndoCount);
        Assert.AreEqual(0, fixture.History.RedoCount);
    }
}
