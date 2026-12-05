using Todo2026.App.Services;
using Todo2026.App.ViewModels;
using Todo2026.App.ViewModels.Dialogs;
using Todo2026.Core.Backlog;
using Todo2026.Core.Domain;
using Todo2026.Core.Storage;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

[TestClass]
public sealed class ItemPageViewModelTests
{
    private static readonly DateOnly Today = new(2026, 11, 10);

    private static readonly string[] ExpectedOrder = ["one", "second", "three"];

    private static readonly Priority[] PriorityOrder = [Priority.Highest, Priority.High, Priority.Medium, Priority.Low];

    private static readonly string[] PriorityLabels = ["Highest", "High", "Medium", "Low"];

    private static readonly Priority[] OnlyMedium = [Priority.Medium];

    private static readonly Priority[] OnlyLow = [Priority.Low];

    private static readonly string[] SeededOrder =["one", "two", "three"];

    private static readonly string[] DefaultOrdered = ["three", "one", "two"];

    private static readonly string[] DeadlineChanges = [nameof(ItemPageViewModel.HasDeadline), nameof(ItemPageViewModel.DeadlineText), nameof(ItemPageViewModel.DeadlineSelection)];

    [TestMethod, TestCategory("Unit")]
    public void OpensWithThePersistedValues_AndNoChanges()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed(Item.Create("Pay rent", "Before the 5th", Today))[0];

        using var page = fixture.NewItemPage(item.Id);

        Assert.AreEqual(item.Id, page.Id);
        Assert.AreEqual("Pay rent", page.Title);
        Assert.AreEqual("Before the 5th", page.Description);
        Assert.IsFalse(page.HasChanges);
        Assert.IsFalse(page.SaveCommand.CanExecute(null), "Save is disabled while nothing changed");
    }

    [TestMethod, TestCategory("Unit")]
    public void EditingTheTitle_EnablesSave()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed("Pay rent")[0];
        using var page = fixture.NewItemPage(item.Id);
        var changes = 0;
        page.SaveCommand.CanExecuteChanged += (_, _) => changes++;

        page.Title = "Pay the rent";

        Assert.IsTrue(page.HasChanges);
        Assert.IsTrue(page.SaveCommand.CanExecute(null));
        Assert.IsTrue(changes >= 1, "CanExecuteChanged is raised when the draft changes");
        Assert.AreEqual("Pay rent", fixture.Items.FindById(item.Id)!.Title, "nothing is written while the USER types");
    }

    [TestMethod, TestCategory("Unit")]
    public void Save_WritesTheDraft_AndTheDraftBecomesTheBaseline()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed("Pay rent")[0];
        using var page = fixture.NewItemPage(item.Id);
        var saves = 0;
        page.Saved += (_, _) => saves++;
        page.Title = "Pay the rent";
        page.Description = "By the 5th";

        Assert.IsTrue(page.TrySave());

        var stored = fixture.Items.FindById(item.Id)!;
        Assert.AreEqual("Pay the rent", stored.Title);
        Assert.AreEqual("By the 5th", stored.Description);
        Assert.AreEqual(1, saves);
        Assert.IsFalse(page.HasChanges);
        Assert.IsFalse(page.SaveCommand.CanExecute(null), "Save is disabled right after a Save");
    }

    [TestMethod, TestCategory("Unit")]
    public void Close_RequestsCloseFromTheNavigator()
    {
        using var fixture = BacklogFixture.Create(Today);
        var closes = 0;
        fixture.Navigator.ItemCloseRequested += (_, _) => closes++;
        using var page = fixture.NewItemPage(Item.Create("Pay rent", "", Today));

        page.CloseCommand.Execute(null);

        Assert.AreEqual(1, closes);
    }

    [TestMethod, TestCategory("Unit")]
    public void BlankTitle_IsAcceptedInTheDraft_DisablesSave_AndShowsTheMessage()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed("Pay rent")[0];
        using var page = fixture.NewItemPage(item.Id);
        Assert.IsFalse(page.IsTitleRequiredVisible, "a valid Title shows no message");
        Assert.AreEqual("Save (Ctrl+S)", page.SaveToolTip);

        foreach (var blank in new[] { "", "   " })
        {
            page.Title = blank;

            Assert.AreEqual(blank, page.Draft.Title, "the blank Title is accepted in the draft");
            Assert.IsFalse(page.SaveCommand.CanExecute(null), $"Save is disabled for '{blank}'");
            Assert.IsTrue(page.IsTitleRequiredVisible);
            Assert.AreEqual("A title is required to save.", page.TitleRequiredMessage);
            Assert.AreEqual("A title is required to save.", page.SaveToolTip);
        }

        page.Title = "x";

        Assert.IsFalse(page.IsTitleRequiredVisible, "the message disappears with a visible character");
        Assert.AreEqual("Save (Ctrl+S)", page.SaveToolTip);
        Assert.IsTrue(page.SaveCommand.CanExecute(null));
    }

    [TestMethod, TestCategory("Unit")]
    public void RetypingThePersistedTitle_DisablesSaveAgain()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed("Pay rent")[0];
        using var page = fixture.NewItemPage(item.Id);

        page.Title = "Pay rents";
        Assert.IsTrue(page.SaveCommand.CanExecute(null));

        page.Title = "Pay rent";

        Assert.IsFalse(page.HasChanges);
        Assert.IsFalse(page.SaveCommand.CanExecute(null));
    }

    [TestMethod, TestCategory("Unit")]
    public void EmptyOrWhitespaceDescription_IsValid_AndEnablesSave()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed(Item.Create("Pay rent", "Before the 5th", Today))[0];
        using var page = fixture.NewItemPage(item.Id);

        page.Description = "";
        Assert.IsTrue(page.HasChanges, "clearing the Description is a change");
        Assert.IsTrue(page.SaveCommand.CanExecute(null));

        page.Description = "  ";
        Assert.IsTrue(page.HasChanges);
        Assert.IsTrue(page.SaveCommand.CanExecute(null));

        Assert.IsTrue(page.TrySave());
        Assert.AreEqual("  ", fixture.Items.FindById(item.Id)!.Description, "a whitespace Description is saved as given");
        Assert.IsFalse(page.HasChanges);
    }

    [TestMethod, TestCategory("Unit")]
    public void FailedSave_ShowsOneNotice_KeepsTheDraft_AndSaveStaysEnabled()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed("Pay rent")[0];
        using var page = fixture.NewItemPage(item.Id);
        page.Title = "Pay the rent";
        page.Description = "By the 5th";
        Assert.IsTrue(fixture.Items.Delete(item.Id), "the ITEM is removed behind the service");

        var saved = page.TrySave();

        Assert.IsFalse(saved);
        var notice = fixture.Notifications.Items.Single();
        Assert.AreEqual("The ITEM could not be saved", notice.Title);
        StringAssert.EndsWith(notice.Detail, "Your data is unchanged.");
        Assert.AreEqual("Pay the rent", page.Title, "the draft is kept");
        Assert.AreEqual("By the 5th", page.Description);
        Assert.IsTrue(page.HasChanges);
        Assert.IsTrue(page.SaveCommand.CanExecute(null), "Save stays enabled to try again");
    }

    [TestMethod, TestCategory("Unit")]
    public void SaveIsDisabled_BehindAnOpenDialog()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed("Pay rent")[0];
        using var page = fixture.NewItemPage(item.Id);
        page.Title = "Pay the rent";
        Assert.IsTrue(page.SaveCommand.CanExecute(null));
        var changes = 0;
        page.SaveCommand.CanExecuteChanged += (_, _) => changes++;

        _ = fixture.Dialogs.ShowAsync(new ArchiveDeleteDialogViewModel("Stand-in"));

        Assert.IsFalse(page.SaveCommand.CanExecute(null), "a dialog is open");
        Assert.IsTrue(changes >= 1, "CanExecuteChanged is raised when the dialog opens");

        fixture.Dialogs.Current!.CancelCommand.Execute(null);

        Assert.IsTrue(page.SaveCommand.CanExecute(null), "the dialog closed");
    }

    [TestMethod, TestCategory("Unit")]
    public void Save_NeverReordersTheBacklog()
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = fixture.Seed("one", "two", "three");
        var orderingBefore = StoreHelpers.Snapshot(fixture.Database, StoreCollections.BacklogOrder);
        using var page = fixture.NewItemPage(seeded[1].Id);
        page.Title = "second";

        Assert.IsTrue(page.TrySave());

        Assert.AreEqual(orderingBefore, StoreHelpers.Snapshot(fixture.Database, StoreCollections.BacklogOrder));
        CollectionAssert.AreEqual(
            ExpectedOrder,
            fixture.Backlog.GetOrderedBacklog().Select(item => item.Title).ToArray());
    }

    [TestMethod, TestCategory("Unit")]
    public void LineBreaksInAPastedTitle_BecomeSpacesAtSave()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed("Pay rent")[0];
        using var page = fixture.NewItemPage(item.Id);
        page.Title = "a\r\nb";

        Assert.IsTrue(page.TrySave());

        Assert.AreEqual("a b", page.Title, "the page shows the saved, normalized Title");
        Assert.AreEqual("a b", fixture.Items.FindById(item.Id)!.Title);
        Assert.IsFalse(page.HasChanges);
    }

    // *Set ITEM Deadline*: only the draft Deadline changes, as one named page step; the store is untouched until Save.
    [TestMethod, TestCategory("Unit")]
    public void SetDeadline_ChangesOnlyTheDraftDeadline_AndAddsOneStep()
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = Item.Create("Pay rent", "", Today);
        seeded.Reminder = new Reminder { Date = new DateOnly(2026, 12, 1), IntervalDays = 7 };
        var item = fixture.Seed(seeded)[0];
        using var page = fixture.NewItemPage(item.Id);
        var deadline = new DateOnly(2026, 11, 20);

        page.SetDeadlineCommand.Execute(deadline);

        Assert.AreEqual(deadline, page.Draft.Deadline);
        Assert.AreEqual(new ReminderDraft(new DateOnly(2026, 12, 1), 7), page.Draft.Reminder, "the Reminder is untouched");
        Assert.IsTrue(page.HasDeadline);
        Assert.AreEqual(1, page.PageUndoCount, "one page step");
        Assert.AreEqual("Undo: Set deadline", page.History.UndoToolTip);
        Assert.IsNull(fixture.Items.FindById(item.Id)!.Deadline, "nothing is written before Save");
        Assert.IsTrue(page.HasChanges);
        Assert.IsTrue(page.SaveCommand.CanExecute(null));
    }

    // D-02 and use case 2: the selector is given the DRAFT Deadline, as a selection; none means no selection and today's month.
    [TestMethod, TestCategory("Unit")]
    public void TheSelectorValues_FollowTheDraft_AndTheMonthOfTodayWhenThereIsNone()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed("Pay rent")[0];
        using var page = fixture.NewItemPage(item.Id);
        var changed = new List<string?>();
        page.PropertyChanged += (_, args) => changed.Add(args.PropertyName);

        Assert.IsFalse(page.HasDeadline);
        Assert.IsNull(page.DeadlineSelection, "no selection while the draft has no Deadline");
        Assert.AreEqual("", page.DeadlineText, "icon only");
        Assert.AreEqual(Today.ToDateTime(TimeOnly.MinValue), page.TodayDisplayDate);

        page.SetDeadlineCommand.Execute(new DateOnly(2026, 11, 20));

        Assert.AreEqual(new DateTime(2026, 11, 20), page.DeadlineSelection);
        Assert.AreEqual(DateText.Format(new DateOnly(2026, 11, 20)), page.DeadlineText);
        CollectionAssert.IsSubsetOf(DeadlineChanges, changed);
    }

    // ITEM-08 adjacency (use case 3a): choosing the date already in the draft is no change and no step.
    [TestMethod, TestCategory("Unit")]
    public void ChoosingTheSameDeadline_ChangesNothing_AndAddsNoStep()
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = Item.Create("Pay rent", "", Today);
        seeded.Deadline = new DateOnly(2026, 11, 20);
        var item = fixture.Seed(seeded)[0];
        using var page = fixture.NewItemPage(item.Id);
        var before = page.Draft;

        page.SetDeadlineCommand.Execute(new DateOnly(2026, 11, 20));

        Assert.AreEqual(before, page.Draft);
        Assert.IsFalse(page.HasChanges, "the draft is not marked as changed");
        Assert.AreEqual(0, page.PageUndoCount, "no step");

        // The same holds for a Deadline set in the draft and chosen again.
        page.SetDeadlineCommand.Execute(new DateOnly(2026, 11, 25));
        Assert.AreEqual(1, page.PageUndoCount);
        page.SetDeadlineCommand.Execute(new DateOnly(2026, 11, 25));
        Assert.AreEqual(1, page.PageUndoCount, "choosing the draft date again adds no step");
    }

    // ITEM-08 (use case 3b): Clear exists only while a Deadline is set, touches nothing else, and is one step.
    [TestMethod, TestCategory("Unit")]
    public void ClearDeadline_OnlyWhenSet_ClearsTheDraft_AndAddsOneStep()
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = Item.Create("Pay rent", "", Today);
        seeded.Reminder = new Reminder { Date = new DateOnly(2026, 12, 1), IntervalDays = null };
        var item = fixture.Seed(seeded)[0];
        using var page = fixture.NewItemPage(item.Id);
        Assert.IsFalse(page.ClearDeadlineCommand.CanExecute(null), "nothing to clear");
        var enablement = 0;
        page.ClearDeadlineCommand.CanExecuteChanged += (_, _) => enablement++;

        page.SetDeadlineCommand.Execute(new DateOnly(2026, 11, 20));
        Assert.IsTrue(page.ClearDeadlineCommand.CanExecute(null));
        Assert.IsTrue(enablement >= 1, "CanExecuteChanged is raised when a Deadline appears");

        page.ClearDeadlineCommand.Execute(null);

        Assert.IsNull(page.Draft.Deadline);
        Assert.IsFalse(page.HasDeadline);
        Assert.AreEqual(new ReminderDraft(new DateOnly(2026, 12, 1), null), page.Draft.Reminder, "the Reminder is untouched");
        Assert.AreEqual(2, page.PageUndoCount, "setting and clearing are two steps");
        Assert.AreEqual("Undo: Clear deadline", page.History.UndoToolTip);
        Assert.IsFalse(page.HasChanges, "the draft is back at the persisted values");
        Assert.IsFalse(page.ClearDeadlineCommand.CanExecute(null));
    }

    // ITEM-08 adjacency: today and past dates are accepted; the Deadline is then expired.
    [TestMethod, TestCategory("Unit")]
    public void APastDeadline_IsAccepted()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed("Pay rent")[0];
        using var page = fixture.NewItemPage(item.Id);

        page.SetDeadlineCommand.Execute(Today.AddDays(-1));

        Assert.AreEqual(Today.AddDays(-1), page.Draft.Deadline);
        Assert.IsTrue(page.TrySave());
        Assert.AreEqual(Today.AddDays(-1), fixture.Items.FindById(item.Id)!.Deadline);
    }

    // Typing in an open text visit and then editing a property: the property edit is its own step and the typing another one,
    // and leaving the field afterwards records nothing more (D-04).
    [TestMethod, TestCategory("Unit")]
    public void AnEdit_CommitsThePendingTextEditFirst_AndOwnsItsStep()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed("Pay rent")[0];
        using var page = fixture.NewItemPage(item.Id);
        page.BeginTextEdit(ItemTextField.Title);
        page.Title = "Pay the rent";

        page.SetDeadlineCommand.Execute(new DateOnly(2026, 11, 20));
        page.EndTextEdit();

        Assert.AreEqual(2, page.PageUndoCount, "the typing and the Deadline are two steps");
        page.History.UndoCommand.Execute(null);
        Assert.IsNull(page.Draft.Deadline, "Undo reverts only the Deadline");
        Assert.AreEqual("Pay the rent", page.Title, "the typing is still there");
    }

    // *Edit ITEM Priority* (main flow, 3a): the step is named with the NEW value; nothing else changes.
    [TestMethod, TestCategory("Unit")]
    public void SetPriority_ChangesOnlyThePriority_AndNamesTheStepWithTheNewValue()
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = Item.Create("Pay rent", "", Today);
        seeded.Deadline = new DateOnly(2026, 11, 20);
        var item = fixture.Seed(seeded)[0];
        using var page = fixture.NewItemPage(item.Id);
        Assert.AreEqual("Medium", page.PriorityText);

        page.SetPriorityCommand.Execute(Priority.High);

        Assert.AreEqual(Priority.High, page.Draft.Priority);
        Assert.AreEqual("High", page.PriorityText);
        Assert.AreEqual(new DateOnly(2026, 11, 20), page.Draft.Deadline, "the Deadline is untouched");
        Assert.AreEqual(1, page.PageUndoCount);
        Assert.AreEqual("Undo: Set priority 'High'", page.History.UndoToolTip);
        Assert.AreEqual(Priority.Medium, fixture.Items.FindById(item.Id)!.Priority, "nothing is written before Save");

        page.History.UndoCommand.Execute(null);

        Assert.AreEqual(Priority.Medium, page.Draft.Priority);
        Assert.AreEqual("Medium", page.PriorityText);
        Assert.IsFalse(page.HasChanges);
    }

    // *Edit ITEM Priority* 3a: choosing the current value is no change and no step.
    [TestMethod, TestCategory("Unit")]
    public void ChoosingTheCurrentPriority_ChangesNothing_AndAddsNoStep()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed("Pay rent")[0];
        using var page = fixture.NewItemPage(item.Id);

        page.SetPriorityCommand.Execute(Priority.Medium);

        Assert.IsFalse(page.HasChanges, "the draft is not marked as changed");
        Assert.AreEqual(0, page.PageUndoCount);
        Assert.IsFalse(page.History.UndoCommand.CanExecute(null));
    }

    // ITEM-07: exactly four choices, always in this order; the draft one is the selected one and it follows Undo.
    [TestMethod, TestCategory("Unit")]
    public void PriorityOptions_AreTheFourValuesInOrder_WithTheDraftOneSelected()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed("Pay rent")[0];
        using var page = fixture.NewItemPage(item.Id);

        CollectionAssert.AreEqual(PriorityOrder, page.PriorityOptions.Select(option => option.Value).ToArray());
        CollectionAssert.AreEqual(PriorityLabels, page.PriorityOptions.Select(option => option.Label).ToArray());
        CollectionAssert.AreEqual(OnlyMedium, page.PriorityOptions.Where(option => option.IsSelected).Select(option => option.Value).ToArray());

        page.SetPriorityCommand.Execute(Priority.Low);
        CollectionAssert.AreEqual(OnlyLow, page.PriorityOptions.Where(option => option.IsSelected).Select(option => option.Value).ToArray());

        page.History.UndoCommand.Execute(null);
        CollectionAssert.AreEqual(OnlyMedium, page.PriorityOptions.Where(option => option.IsSelected).Select(option => option.Value).ToArray(), "the mark follows an Undo");
    }

    // ITEM-07 ordering: the Priority never moves the Deadline and the reverse.
    [TestMethod, TestCategory("Unit")]
    public void PriorityAndDeadline_NeverAffectEachOther()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed("Pay rent")[0];
        using var page = fixture.NewItemPage(item.Id);

        page.SetPriorityCommand.Execute(Priority.Highest);
        page.SetDeadlineCommand.Execute(new DateOnly(2026, 11, 20));
        Assert.AreEqual(Priority.Highest, page.Draft.Priority, "setting a Deadline kept the Priority");

        page.ClearDeadlineCommand.Execute(null);
        Assert.AreEqual(Priority.Highest, page.Draft.Priority, "clearing the Deadline kept the Priority");

        page.SetPriorityCommand.Execute(Priority.Low);
        Assert.IsNull(page.Draft.Deadline, "setting the Priority kept the Deadline cleared");
    }

    // ITEM-07/ITEM-08 ordering: Save of a Deadline never reorders the BACKLOG; a later Default order applies it.
    [TestMethod, TestCategory("Unit")]
    public void SaveWritesTheDeadline_AndDefaultOrderAppliesIt()
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = fixture.Seed("one", "two", "three");
        var orderingBefore = StoreHelpers.Snapshot(fixture.Database, StoreCollections.BacklogOrder);
        using var page = fixture.NewItemPage(seeded[2].Id);
        page.SetDeadlineCommand.Execute(Today);

        Assert.IsTrue(page.TrySave());

        Assert.AreEqual(Today, fixture.Items.FindById(seeded[2].Id)!.Deadline, "Save wrote the Deadline");
        Assert.AreEqual(orderingBefore, StoreHelpers.Snapshot(fixture.Database, StoreCollections.BacklogOrder), "Save did not reorder");
        CollectionAssert.AreEqual(SeededOrder, fixture.Backlog.GetOrderedBacklog().Select(item => item.Title).ToArray());

        fixture.Service.ApplyDefaultOrder();

        CollectionAssert.AreEqual(
            DefaultOrdered,
            fixture.Backlog.GetOrderedBacklog().Select(item => item.Title).ToArray(),
            "an expired Deadline comes first once Default order runs");
    }

    // The open Reminder editor of the page; fails when none is open.
    private static ReminderEditorDialogViewModel OpenEditor(BacklogFixture fixture) =>
        fixture.Dialogs.Current as ReminderEditorDialogViewModel ?? throw new AssertFailedException("The Reminder editor is not open.");

    // Answers the open editor with a date and an interval text, as the USER would, and confirms.
    private static void Confirm(BacklogFixture fixture, DateOnly date, string interval)
    {
        var editor = OpenEditor(fixture);
        editor.SelectedDate = date.ToDateTime(TimeOnly.MinValue);
        editor.IntervalText = interval;
        editor.ConfirmCommand.Execute(null);
    }

    // D-02: the editor shows what the USER would save, so after an unsaved Set it opens on that draft Reminder.
    [TestMethod, TestCategory("Unit")]
    public void EditReminder_OpensTheEditorOnTheDraftReminder()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed("Pay rent")[0];
        using var page = fixture.NewItemPage(item.Id);

        page.EditReminderCommand.Execute(null);
        var first = OpenEditor(fixture);
        Assert.IsNull(first.SelectedDate, "no Reminder: no date");
        Assert.AreEqual("", first.IntervalText);
        Confirm(fixture, new DateOnly(2026, 11, 20), "7");

        page.EditReminderCommand.Execute(null);

        var editor = OpenEditor(fixture);
        Assert.AreEqual(new DateTime(2026, 11, 20), editor.SelectedDate, "the draft date, not the persisted one");
        Assert.AreEqual("7", editor.IntervalText);
        editor.CancelCommand.Execute(null);
    }

    // *Set ITEM Reminder* main flow: only the draft Reminder changes, as one named step; the store is untouched until Save.
    [TestMethod, TestCategory("Unit")]
    public void SettingAReminder_ChangesOnlyTheDraftReminder_AndAddsOneStep()
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = Item.Create("Pay rent", "", Today);
        seeded.Deadline = new DateOnly(2026, 11, 30);
        var item = fixture.Seed(seeded)[0];
        using var page = fixture.NewItemPage(item.Id);
        Assert.IsFalse(page.HasReminder);

        page.EditReminderCommand.Execute(null);
        Confirm(fixture, new DateOnly(2026, 11, 20), "7");

        Assert.AreEqual(new ReminderDraft(new DateOnly(2026, 11, 20), 7), page.Draft.Reminder);
        Assert.IsTrue(page.HasReminder);
        Assert.AreEqual(new DateOnly(2026, 11, 30), page.Draft.Deadline, "the Deadline never changes");
        Assert.AreEqual(1, page.PageUndoCount, "one page step");
        Assert.AreEqual("Undo: Set reminder", page.History.UndoToolTip);
        Assert.IsNull(fixture.Items.FindById(item.Id)!.Reminder, "nothing is written before Save");
        Assert.IsTrue(page.HasChanges);
        Assert.IsFalse(fixture.Dialogs.IsOpen, "the editor closed");

        Assert.IsTrue(page.TrySave());
        var stored = fixture.Items.FindById(item.Id)!.Reminder;
        Assert.AreEqual(new DateOnly(2026, 11, 20), stored!.Date);
        Assert.AreEqual(7, stored.IntervalDays);
    }

    // Use case 3c: confirming the same date and interval is no change and no step.
    [TestMethod, TestCategory("Unit")]
    public void ConfirmingTheSameReminder_ChangesNothing()
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = Item.Create("Pay rent", "", Today);
        seeded.Reminder = new Reminder { Date = new DateOnly(2026, 12, 1), IntervalDays = 7 };
        var item = fixture.Seed(seeded)[0];
        using var page = fixture.NewItemPage(item.Id);
        var before = page.Draft;

        page.EditReminderCommand.Execute(null);
        OpenEditor(fixture).ConfirmCommand.Execute(null);

        Assert.AreEqual(before, page.Draft);
        Assert.IsFalse(page.HasChanges, "the draft is not marked as changed");
        Assert.AreEqual(0, page.PageUndoCount, "no step");
    }

    // Use case 2a: "Clear reminder" in the editor clears date and interval from the draft, as one step; the Deadline stays.
    [TestMethod, TestCategory("Unit")]
    public void ClearInTheEditor_ClearsTheReminder()
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = Item.Create("Pay rent", "", Today);
        seeded.Deadline = new DateOnly(2026, 11, 30);
        seeded.Reminder = new Reminder { Date = new DateOnly(2026, 12, 1), IntervalDays = 7 };
        var item = fixture.Seed(seeded)[0];
        using var page = fixture.NewItemPage(item.Id);

        page.EditReminderCommand.Execute(null);
        OpenEditor(fixture).ClearCommand.Execute(null);

        Assert.IsNull(page.Draft.Reminder);
        Assert.IsFalse(page.HasReminder);
        Assert.AreEqual("", page.ReminderText);
        Assert.AreEqual(new DateOnly(2026, 11, 30), page.Draft.Deadline, "the Deadline never changes");
        Assert.AreEqual(1, page.PageUndoCount);
        Assert.AreEqual("Undo: Clear reminder", page.History.UndoToolTip);
        Assert.IsNotNull(fixture.Items.FindById(item.Id)!.Reminder, "nothing is written before Save");
    }

    // Use case 3d: Cancel changes nothing.
    [TestMethod, TestCategory("Unit")]
    public void CancelInTheEditor_ChangesNothing()
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = Item.Create("Pay rent", "", Today);
        seeded.Reminder = new Reminder { Date = new DateOnly(2026, 12, 1), IntervalDays = null };
        var item = fixture.Seed(seeded)[0];
        using var page = fixture.NewItemPage(item.Id);
        var before = page.Draft;

        page.EditReminderCommand.Execute(null);
        var editor = OpenEditor(fixture);
        editor.SelectedDate = new DateTime(2026, 12, 24);
        editor.CancelCommand.Execute(null);

        Assert.AreEqual(before, page.Draft);
        Assert.AreEqual(0, page.PageUndoCount);
        Assert.IsFalse(page.HasChanges);
        Assert.IsFalse(fixture.Dialogs.IsOpen);
    }

    // ITEM-10, T-3-22: Refresh exists only for an expired, recurring draft Reminder whose next occurrence exists.
    [TestMethod, TestCategory("Unit")]
    [DataRow(-5, "", false, DisplayName = "one-time and expired")]
    [DataRow(1, "7", false, DisplayName = "recurring, tomorrow: not expired")]
    [DataRow(-5, "2147483647", false, DisplayName = "recurring, expired, next occurrence overflows")]
    [DataRow(0, "7", true, DisplayName = "recurring, today: expired")]
    [DataRow(-30, "7", true, DisplayName = "recurring, last month")]
    public void Refresh_IsAvailableOnlyForAnExpiredRecurringDraftReminder(int dayOffset, string interval, bool expected)
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed("Pay rent")[0];
        using var page = fixture.NewItemPage(item.Id);
        Assert.IsFalse(page.IsRefreshAvailable, "no Reminder: no Refresh");
        Assert.IsFalse(page.RefreshReminderCommand.CanExecute(null));

        page.EditReminderCommand.Execute(null);
        Confirm(fixture, Today.AddDays(dayOffset), interval);

        Assert.AreEqual(expected, page.IsRefreshAvailable);
        Assert.AreEqual(expected, page.RefreshReminderCommand.CanExecute(null));
    }

    // ITEM-10 (use case 2c): Refresh moves only the draft date to the next occurrence after today and keeps the interval.
    [TestMethod, TestCategory("Unit")]
    public void Refresh_AdvancesTheDraftDate_KeepsTheInterval_WritesNothing()
    {
        var today = new DateOnly(2026, 1, 8);
        using var fixture = BacklogFixture.Create(today);
        var seeded = Item.Create("Pay rent", "", today);
        seeded.Deadline = new DateOnly(2026, 1, 3);
        seeded.Reminder = new Reminder { Date = new DateOnly(2026, 1, 1), IntervalDays = 7 };
        var item = fixture.Seed(seeded)[0];
        using var page = fixture.NewItemPage(item.Id);
        Assert.IsTrue(page.IsRefreshAvailable);

        page.RefreshReminderCommand.Execute(null);

        Assert.AreEqual(new ReminderDraft(new DateOnly(2026, 1, 15), 7), page.Draft.Reminder);
        Assert.AreEqual(new DateOnly(2026, 1, 3), page.Draft.Deadline, "the Deadline never changes");
        Assert.AreEqual(1, page.PageUndoCount, "one page step");
        Assert.AreEqual("Undo: Refresh reminder", page.History.UndoToolTip);
        Assert.AreEqual(new DateOnly(2026, 1, 1), fixture.Items.FindById(item.Id)!.Reminder!.Date, "nothing is written before Save");
        Assert.IsFalse(page.IsRefreshAvailable, "the refreshed Reminder is no longer expired");
        Assert.IsFalse(page.RefreshReminderCommand.CanExecute(null));
        Assert.AreEqual(DateText.FormatReminder(new ReminderDraft(new DateOnly(2026, 1, 15), 7)), page.ReminderText);

        page.History.UndoCommand.Execute(null);
        Assert.AreEqual(new ReminderDraft(new DateOnly(2026, 1, 1), 7), page.Draft.Reminder, "Undo puts the expired Reminder back");
        Assert.IsTrue(page.IsRefreshAvailable);
    }

    // ITEM-10 and use case Additional Information: expiry is evaluated on the DRAFT, so an unsaved change can be refreshed.
    [TestMethod, TestCategory("Unit")]
    public void Refresh_IsEvaluatedOnTheDraft()
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = Item.Create("Pay rent", "", Today);
        seeded.Reminder = new Reminder { Date = new DateOnly(2026, 12, 1), IntervalDays = 7 };
        var item = fixture.Seed(seeded)[0];
        using var page = fixture.NewItemPage(item.Id);
        Assert.IsFalse(page.IsRefreshAvailable, "the persisted Reminder is in the future");
        var changed = new List<string?>();
        page.PropertyChanged += (_, args) => changed.Add(args.PropertyName);

        page.EditReminderCommand.Execute(null);
        Confirm(fixture, new DateOnly(2026, 11, 1), "7");

        Assert.IsTrue(page.IsRefreshAvailable, "the draft Reminder is expired before any Save");
        Assert.IsTrue(page.RefreshReminderCommand.CanExecute(null));
        CollectionAssert.Contains(changed, nameof(ItemPageViewModel.IsRefreshAvailable));
    }

    // D-12: the day is read when the command runs; a Reminder that is no longer expired is left alone.
    [TestMethod, TestCategory("Unit")]
    public void Refresh_WhenTodayMovedAndTheReminderIsNoLongerExpired_DoesNothing()
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = Item.Create("Pay rent", "", Today);
        seeded.Reminder = new Reminder { Date = Today.AddDays(-5), IntervalDays = 7 };
        var item = fixture.Seed(seeded)[0];
        using var page = fixture.NewItemPage(item.Id);
        Assert.IsTrue(page.IsRefreshAvailable);
        var before = page.Draft;

        fixture.Time.SetDate(Today.AddDays(-10));
        page.RefreshReminderCommand.Execute(null);

        Assert.AreEqual(before, page.Draft, "the Reminder is not expired any more: nothing changes");
        Assert.AreEqual(0, page.PageUndoCount, "no step");
        Assert.IsFalse(page.HasChanges);
    }

    // ITEM-09 (use case 1a): the small "x" clears date and interval of the draft, only with a Reminder, never the Deadline.
    [TestMethod, TestCategory("Unit")]
    public void ClearReminderX_OnlyWithAReminder_ClearsDateAndInterval()
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = Item.Create("Pay rent", "", Today);
        seeded.Deadline = new DateOnly(2026, 11, 30);
        var item = fixture.Seed(seeded)[0];
        using var page = fixture.NewItemPage(item.Id);
        Assert.IsFalse(page.ClearReminderCommand.CanExecute(null), "nothing to clear");
        var enablement = 0;
        page.ClearReminderCommand.CanExecuteChanged += (_, _) => enablement++;

        page.EditReminderCommand.Execute(null);
        Confirm(fixture, new DateOnly(2026, 11, 20), "7");
        Assert.IsTrue(page.ClearReminderCommand.CanExecute(null));
        Assert.IsTrue(enablement >= 1, "CanExecuteChanged is raised when a Reminder appears");

        page.ClearReminderCommand.Execute(null);

        Assert.IsNull(page.Draft.Reminder, "date and interval are both gone");
        Assert.AreEqual(new DateOnly(2026, 11, 30), page.Draft.Deadline, "the Deadline never changes");
        Assert.AreEqual(2, page.PageUndoCount, "setting and clearing are two steps");
        Assert.AreEqual("Undo: Clear reminder", page.History.UndoToolTip);
        Assert.IsFalse(page.HasChanges, "the draft is back at the persisted values");
        Assert.IsFalse(page.ClearReminderCommand.CanExecute(null));
    }

    // D-06: the control text is the date (through DateText, as on the cards) then the recurrence.
    [TestMethod, TestCategory("Unit")]
    public void ReminderText_IsDateThenTheRecurrence()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed("Pay rent")[0];
        using var page = fixture.NewItemPage(item.Id);
        var date = new DateOnly(2026, 11, 20);
        Assert.AreEqual("", page.ReminderText, "no Reminder: icon only");

        page.EditReminderCommand.Execute(null);
        Confirm(fixture, date, "");
        Assert.AreEqual(DateText.Format(date), page.ReminderText, "one-time");

        page.EditReminderCommand.Execute(null);
        Confirm(fixture, date, "1");
        Assert.AreEqual(DateText.Format(date) + ", every day", page.ReminderText);

        page.EditReminderCommand.Execute(null);
        Confirm(fixture, date, "7");
        Assert.AreEqual(DateText.Format(date) + ", every 7 days", page.ReminderText);
    }
}
