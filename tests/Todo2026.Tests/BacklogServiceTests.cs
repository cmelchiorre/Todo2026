using Todo2026.Core.Domain;
using Todo2026.Core.Storage;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

[TestClass]
public sealed class BacklogServiceTests
{
    private static readonly DateOnly Today = new(2026, 11, 10);
    private static readonly string[] OnlyTag = ["tag"];
    private static readonly bool[] BothStatuses = [false, true];

    [TestMethod, TestCategory("Unit")]
    public void Create_InsertsFirst_OpenMedium_DatedToday()
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = fixture.Seed("one", "two", "three");

        var created = fixture.Service.Create("new", "about it");

        var ordered = fixture.Backlog.GetOrderedBacklog();
        Assert.AreEqual(created.Id, ordered[0].Id);
        CollectionAssert.AreEqual(
            new[] { created.Id, seeded[0].Id, seeded[1].Id, seeded[2].Id },
            ordered.Select(item => item.Id).ToArray());
        CollectionAssert.AreEqual(
            new[] { created.Id, seeded[0].Id, seeded[1].Id, seeded[2].Id },
            fixture.Backlog.GetCurrentOrdering().ToArray());
        var stored = fixture.Items.FindById(created.Id)!;
        Assert.AreEqual(ItemStatus.Open, stored.Status);
        Assert.AreEqual(Priority.Medium, stored.Priority);
        Assert.AreEqual(Today, stored.CreatedDate);
        Assert.AreEqual(Today, stored.LastModifiedDate);
    }

    [TestMethod, TestCategory("Unit")]
    public void Create_OnEmptyStore_CreatesOrderingWithOnlyTheNewId()
    {
        using var fixture = BacklogFixture.Create(Today);
        Assert.AreEqual(0, fixture.Database.GetCollection(StoreCollections.BacklogOrder).Count());

        var created = fixture.Service.Create("first", "");

        Assert.AreEqual(1, fixture.Database.GetCollection(StoreCollections.BacklogOrder).Count());
        CollectionAssert.AreEqual(new[] { created.Id }, fixture.Backlog.GetCurrentOrdering().ToArray());
    }

    [TestMethod, TestCategory("Unit")]
    public void Create_TwoSameTitles_AreDistinctItems_NewerFirst()
    {
        using var fixture = BacklogFixture.Create(Today);

        var older = fixture.Service.Create("Same", "");
        var newer = fixture.Service.Create("Same", "");

        Assert.AreNotEqual(older.Id, newer.Id);
        CollectionAssert.AreEqual(
            new[] { newer.Id, older.Id },
            fixture.Backlog.GetOrderedBacklog().Select(item => item.Id).ToArray());
        Assert.AreEqual(2, fixture.Items.GetAll().Count);
    }

    [TestMethod, TestCategory("Unit")]
    public void Create_StoresTitleAndDescriptionAsEntered()
    {
        using var fixture = BacklogFixture.Create(Today);

        var padded = fixture.Service.Create("  padded title  ", "  padded text ");
        var bare = fixture.Service.Create("bare", "");

        var storedPadded = fixture.Items.FindById(padded.Id)!;
        Assert.AreEqual("  padded title  ", storedPadded.Title);
        Assert.AreEqual("  padded text ", storedPadded.Description);
        Assert.AreEqual("", fixture.Items.FindById(bare.Id)!.Description);
    }

    [TestMethod, TestCategory("Unit")]
    public void Create_PushesOneStep_NamedCreateWithTheQuotedTitle()
    {
        using var fixture = BacklogFixture.Create(Today);

        var created = fixture.Service.Create("Pay rent", "");

        Assert.AreEqual(1, fixture.History.UndoCount);
        Assert.AreEqual("Create 'Pay rent'", fixture.History.NextUndo!.Description);
        Assert.AreEqual(created.Id, fixture.History.NextUndo.AffectedItemId);
    }

    [TestMethod, TestCategory("Unit")]
    public void UndoCreate_RemovesTheItemAndItsId()
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = fixture.Seed("one", "two");
        var before = fixture.StoreSnapshot();
        var created = fixture.Service.Create("new", "");

        Assert.IsTrue(fixture.History.Undo());

        Assert.IsNull(fixture.Items.FindById(created.Id));
        CollectionAssert.AreEqual(
            new[] { seeded[0].Id, seeded[1].Id },
            fixture.Backlog.GetCurrentOrdering().ToArray());
        Assert.AreEqual(before, fixture.StoreSnapshot());
    }

    [TestMethod, TestCategory("Unit")]
    public void RedoCreate_RestoresTheSameIdAtTheSamePosition()
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = fixture.Seed("one", "two", "three");
        var created = fixture.Service.Create("new", "about it");
        var afterCreate = fixture.StoreSnapshot();

        fixture.History.Undo();
        Assert.IsTrue(fixture.History.Redo());

        CollectionAssert.AreEqual(
            new[] { created.Id, seeded[0].Id, seeded[1].Id, seeded[2].Id },
            fixture.Backlog.GetOrderedBacklog().Select(item => item.Id).ToArray());
        var stored = fixture.Items.FindById(created.Id)!;
        Assert.AreEqual("new", stored.Title);
        Assert.AreEqual("about it", stored.Description);
        Assert.AreEqual(afterCreate, fixture.StoreSnapshot());
    }

    [TestMethod, TestCategory("Unit")]
    public void LongTitle_IsCutInTheStepDescription()
    {
        using var fixture = BacklogFixture.Create(Today);
        var exactly40 = new string('a', 40);
        var longer = new string('b', 41);

        fixture.Service.Create(exactly40, "");
        Assert.AreEqual("Create '" + exactly40 + "'", fixture.History.NextUndo!.Description);

        fixture.Service.Create(longer, "");
        Assert.AreEqual("Create '" + new string('b', 39) + "…'", fixture.History.NextUndo.Description);
    }

    [TestMethod, TestCategory("Unit")]
    public void Undo_KeepsItemsThatWereMissingFromTheStoredOrdering()
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = fixture.Seed("one", "two");
        var stray = Item.Create("stray", "", Today);
        fixture.Items.Insert(stray);

        fixture.Service.Create("new", "");
        fixture.History.Undo();

        CollectionAssert.AreEqual(
            new[] { seeded[0].Id, seeded[1].Id, stray.Id },
            fixture.Backlog.GetOrderedBacklog().Select(item => item.Id).ToArray());
    }

    [TestMethod, TestCategory("Unit")]
    public void FailedUndo_LeavesStoreAndStacksUnchanged_AndTheStepCanBeRetried()
    {
        using var fixture = BacklogFixture.Create(Today);
        fixture.Seed("one");
        var created = fixture.Service.Create("two", "");
        var step = fixture.History.NextUndo;
        Assert.IsTrue(fixture.Items.Delete(created.Id), "the ITEM is removed behind the service");
        var storeBefore = fixture.StoreSnapshot();

        var error = Assert.ThrowsExactly<InvalidOperationException>(() => fixture.History.Undo());

        StringAssert.Contains(error.Message, "no longer matches the session history");
        Assert.AreEqual(storeBefore, fixture.StoreSnapshot(), "the ordering and every ITEM are as before");
        Assert.AreEqual(1, fixture.History.UndoCount);
        Assert.AreEqual(0, fixture.History.RedoCount);
        Assert.AreSame(step, fixture.History.NextUndo);

        // The cause goes away: the same step is still on top and can be retried.
        fixture.Items.Insert(created);
        Assert.IsTrue(fixture.History.Undo());
        Assert.IsNull(fixture.Items.FindById(created.Id));
        Assert.AreEqual(1, fixture.History.RedoCount);
    }

    [TestMethod, TestCategory("Unit")]
    public void FailedRedo_LeavesStoreAndStacksUnchanged()
    {
        using var fixture = BacklogFixture.Create(Today);
        fixture.Seed("one");
        var created = fixture.Service.Create("two", "");
        fixture.History.Undo();
        fixture.Items.Insert(created);
        var storeBefore = fixture.StoreSnapshot();

        var error = Assert.ThrowsExactly<InvalidOperationException>(() => fixture.History.Redo());

        StringAssert.Contains(error.Message, "no longer matches the session history");
        Assert.AreEqual(storeBefore, fixture.StoreSnapshot());
        Assert.AreEqual(0, fixture.History.UndoCount);
        Assert.AreEqual(1, fixture.History.RedoCount);
    }

    [TestMethod, TestCategory("Unit")]
    public void FailedCreate_PushesNoStep()
    {
        using var fixture = BacklogFixture.Create(Today);

        Assert.ThrowsExactly<ArgumentException>(() => fixture.Service.Create("  ", ""));

        Assert.AreEqual(0, fixture.History.UndoCount);
    }

    [TestMethod, TestCategory("Unit")]
    public void ItemClone_IsADeepCopy()
    {
        var original = Item.Create("a", "b", Today);
        original.Tags.Add("tag");
        original.Links.Add(new Link { Caption = "c", Target = "t" });
        original.Reminder = new Reminder { Date = Today, IntervalDays = 3 };

        var clone = original.Clone();
        original.Tags.Add("later");
        original.Links[0].Caption = "changed";
        original.Reminder.IntervalDays = 9;

        CollectionAssert.AreEqual(OnlyTag, clone.Tags);
        Assert.AreEqual("c", clone.Links.Single().Caption);
        Assert.AreEqual(3, clone.Reminder!.IntervalDays);
        Assert.AreEqual(original.Id, clone.Id);
    }

    [TestMethod, TestCategory("Unit")]
    public void Toggle_OpenBecomesScheduled_AndBack()
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = fixture.Seed("one", "two");

        var scheduled = fixture.Service.ToggleStatus(seeded[1].Id);
        Assert.AreEqual(ItemStatus.Scheduled, scheduled.Status);
        Assert.AreEqual(ItemStatus.Scheduled, fixture.Items.FindById(seeded[1].Id)!.Status);

        var reopened = fixture.Service.ToggleStatus(seeded[1].Id);
        Assert.AreEqual(ItemStatus.Open, reopened.Status);
        Assert.AreEqual(ItemStatus.Open, fixture.Items.FindById(seeded[1].Id)!.Status);
    }

    [TestMethod, TestCategory("Unit")]
    public void Toggle_ArchivedItem_Throws_AndChangesNothing()
    {
        using var fixture = BacklogFixture.Create(Today);
        fixture.Seed("one");
        var archived = Item.Create("archived", "", Today);
        archived.Status = ItemStatus.Archived;
        archived.ArchivedDate = Today;
        fixture.Items.Insert(archived);
        var before = fixture.StoreSnapshot();

        Assert.ThrowsExactly<InvalidOperationException>(() => fixture.Service.ToggleStatus(archived.Id));

        Assert.AreEqual(before, fixture.StoreSnapshot());
        Assert.AreEqual(ItemStatus.Archived, fixture.Items.FindById(archived.Id)!.Status);
        Assert.AreEqual(0, fixture.History.UndoCount);
    }

    [TestMethod, TestCategory("Unit")]
    public void Toggle_ChangesOnlyTheStatus()
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = fixture.Seed("one");
        var rich = fixture.Items.FindById(seeded[0].Id)!;
        rich.Description = "about it";
        rich.Priority = Priority.High;
        rich.CreatedDate = Today.AddDays(-30);
        rich.LastModifiedDate = Today.AddDays(-3);
        rich.Deadline = Today.AddDays(5);
        rich.Reminder = new Reminder { Date = Today.AddDays(2), IntervalDays = 7 };
        rich.Tags = ["home", "work"];
        rich.Links = [new Link { Caption = "docs", Target = "https://example.org" }];
        fixture.Items.Update(rich);
        var original = fixture.Items.FindById(rich.Id)!;

        fixture.Service.ToggleStatus(rich.Id);

        var stored = fixture.Items.FindById(rich.Id)!;
        Assert.AreEqual(ItemStatus.Scheduled, stored.Status);
        Assert.AreEqual(original.Title, stored.Title);
        Assert.AreEqual(original.Description, stored.Description);
        Assert.AreEqual(original.Priority, stored.Priority);
        Assert.AreEqual(original.CreatedDate, stored.CreatedDate);
        Assert.AreEqual(original.LastModifiedDate, stored.LastModifiedDate, "a Status toggle leaves LastModifiedDate alone");
        Assert.AreEqual(original.Deadline, stored.Deadline);
        Assert.AreEqual(original.Reminder!.Date, stored.Reminder!.Date);
        Assert.AreEqual(original.Reminder.IntervalDays, stored.Reminder.IntervalDays);
        CollectionAssert.AreEqual(original.Tags, stored.Tags);
        Assert.AreEqual(1, stored.Links.Count);
        Assert.AreEqual("docs", stored.Links[0].Caption);
        Assert.AreEqual("https://example.org", stored.Links[0].Target);
    }

    [TestMethod, TestCategory("Unit")]
    public void Toggle_KeepsTheOrderingDocument_IncludingAfterUndoAndRedo()
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = fixture.Seed("one", "two", "three");
        var ordering = StoreHelpers.Snapshot(fixture.Database, StoreCollections.BacklogOrder);

        fixture.Service.ToggleStatus(seeded[1].Id);
        Assert.AreEqual(ordering, StoreHelpers.Snapshot(fixture.Database, StoreCollections.BacklogOrder));

        Assert.IsTrue(fixture.History.Undo());
        Assert.AreEqual(ordering, StoreHelpers.Snapshot(fixture.Database, StoreCollections.BacklogOrder));

        Assert.IsTrue(fixture.History.Redo());
        Assert.AreEqual(ordering, StoreHelpers.Snapshot(fixture.Database, StoreCollections.BacklogOrder));
        Assert.AreEqual(ItemStatus.Scheduled, fixture.Items.FindById(seeded[1].Id)!.Status);
    }

    [TestMethod, TestCategory("Unit")]
    public void Toggle_OnlyItem_StaysAtIndexZero()
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = fixture.Seed("only");
        var ordering = StoreHelpers.Snapshot(fixture.Database, StoreCollections.BacklogOrder);

        fixture.Service.ToggleStatus(seeded[0].Id);

        Assert.AreEqual(seeded[0].Id, fixture.Backlog.GetOrderedBacklog()[0].Id);
        Assert.AreEqual(1, fixture.Backlog.GetOrderedBacklog().Count);
        Assert.AreEqual(ordering, StoreHelpers.Snapshot(fixture.Database, StoreCollections.BacklogOrder));
    }

    [TestMethod, TestCategory("Unit")]
    public void Toggle_OneOfTwoAdjacent_LeavesTheOtherUnchanged()
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = fixture.Seed("left", "right");
        var rightBefore = fixture.Items.FindById(seeded[1].Id)!;

        fixture.Service.ToggleStatus(seeded[0].Id);

        var ordered = fixture.Backlog.GetOrderedBacklog();
        CollectionAssert.AreEqual(new[] { seeded[0].Id, seeded[1].Id }, ordered.Select(item => item.Id).ToArray());
        Assert.AreEqual(ItemStatus.Scheduled, ordered[0].Status);
        Assert.AreEqual(ItemStatus.Open, ordered[1].Status);
        Assert.AreEqual(rightBefore.Title, ordered[1].Title);
        Assert.AreEqual(rightBefore.LastModifiedDate, ordered[1].LastModifiedDate);
    }

    [TestMethod, TestCategory("Unit")]
    public void TwoToggles_AddTwoSteps_UndoingBothRestoresTheStatus()
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = fixture.Seed("one");
        var original = fixture.StoreSnapshot();

        fixture.Service.ToggleStatus(seeded[0].Id);
        fixture.Service.ToggleStatus(seeded[0].Id);

        Assert.AreEqual(2, fixture.History.UndoCount);
        Assert.AreEqual(ItemStatus.Open, fixture.Items.FindById(seeded[0].Id)!.Status);

        Assert.IsTrue(fixture.History.Undo());
        Assert.AreEqual(ItemStatus.Scheduled, fixture.Items.FindById(seeded[0].Id)!.Status);
        Assert.IsTrue(fixture.History.Undo());
        Assert.AreEqual(ItemStatus.Open, fixture.Items.FindById(seeded[0].Id)!.Status);
        Assert.AreEqual(original, fixture.StoreSnapshot());
    }

    [TestMethod, TestCategory("Unit")]
    public void Toggle_PushesScheduleOrUnscheduleStep()
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = fixture.Seed("Pay rent");

        fixture.Service.ToggleStatus(seeded[0].Id);
        Assert.AreEqual("Schedule 'Pay rent'", fixture.History.NextUndo!.Description);
        Assert.AreEqual(seeded[0].Id, fixture.History.NextUndo.AffectedItemId);

        fixture.Service.ToggleStatus(seeded[0].Id);
        Assert.AreEqual("Unschedule 'Pay rent'", fixture.History.NextUndo!.Description);
    }

    [TestMethod, TestCategory("Unit")]
    public void FailedToggle_LeavesStoreAndHistoryUnchanged()
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = fixture.Seed("one", "two");
        Assert.IsTrue(fixture.Items.Delete(seeded[1].Id), "the ITEM is removed behind the service");
        var before = fixture.StoreSnapshot();

        Assert.ThrowsExactly<InvalidOperationException>(() => fixture.Service.ToggleStatus(seeded[1].Id));

        Assert.AreEqual(before, fixture.StoreSnapshot());
        Assert.AreEqual(0, fixture.History.UndoCount);
        Assert.AreEqual(0, fixture.History.RedoCount);
    }

    [TestMethod, TestCategory("Unit")]
    public void Archive_SetsStatusAndArchivedDate_KeepsLastModifiedDate()
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = fixture.Seed("one", "two");
        var older = fixture.Items.FindById(seeded[0].Id)!;
        older.LastModifiedDate = Today.AddDays(-3);
        older.CreatedDate = Today.AddDays(-30);
        fixture.Items.Update(older);

        fixture.Service.Archive(seeded[0].Id);

        var stored = fixture.Items.FindById(seeded[0].Id)!;
        Assert.AreEqual(ItemStatus.Archived, stored.Status);
        Assert.AreEqual(Today, stored.ArchivedDate, "ArchivedDate is today from the TimeProvider");
        Assert.AreEqual(Today.AddDays(-3), stored.LastModifiedDate, "Archive leaves LastModifiedDate alone");
        Assert.AreEqual(Today.AddDays(-30), stored.CreatedDate);
        Assert.AreEqual("one", stored.Title);
        Assert.IsNull(fixture.Items.FindById(seeded[1].Id)!.ArchivedDate, "the other ITEM is untouched");
    }

    [TestMethod, TestCategory("Unit")]
    public void Archive_MiddleItem_LeavesTheOthersInTheirOrder()
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = fixture.Seed("one", "two", "three");

        fixture.Service.Archive(seeded[1].Id);

        CollectionAssert.AreEqual(
            new[] { seeded[0].Id, seeded[2].Id },
            fixture.Backlog.GetOrderedBacklog().Select(item => item.Id).ToArray());
        CollectionAssert.AreEqual(
            new[] { seeded[0].Id, seeded[2].Id },
            fixture.Backlog.GetCurrentOrdering().ToArray());
        Assert.IsNotNull(fixture.Items.FindById(seeded[1].Id), "the ITEM is kept in the store for the ARCHIVE PAGE");
    }

    [TestMethod, TestCategory("Unit")]
    public void Archive_LastItem_LeavesAnEmptyOrdering()
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = fixture.Seed("only");

        fixture.Service.Archive(seeded[0].Id);

        Assert.AreEqual(0, fixture.Backlog.GetOrderedBacklog().Count);
        Assert.AreEqual(0, fixture.Backlog.GetCurrentOrdering().Count, "the ordering document holds no ids");
    }

    [TestMethod, TestCategory("Unit")]
    public void UndoArchive_RestoresIndexStatusAndClearsArchivedDate()
    {
        foreach (var scheduled in BothStatuses)
        {
            using var fixture = BacklogFixture.Create(Today);
            var seeded = fixture.Seed("one", "two", "three");
            if (scheduled)
            {
                fixture.Service.ToggleStatus(seeded[1].Id);
            }

            var before = fixture.StoreSnapshot();
            var expectedStatus = scheduled ? ItemStatus.Scheduled : ItemStatus.Open;

            fixture.Service.Archive(seeded[1].Id);
            Assert.IsTrue(fixture.History.Undo());

            var restored = fixture.Items.FindById(seeded[1].Id)!;
            Assert.AreEqual(expectedStatus, restored.Status);
            Assert.IsNull(restored.ArchivedDate);
            CollectionAssert.AreEqual(
                new[] { seeded[0].Id, seeded[1].Id, seeded[2].Id },
                fixture.Backlog.GetOrderedBacklog().Select(item => item.Id).ToArray());
            Assert.AreEqual(before, fixture.StoreSnapshot());

            Assert.IsTrue(fixture.History.Redo());
            Assert.AreEqual(ItemStatus.Archived, fixture.Items.FindById(seeded[1].Id)!.Status);
        }
    }

    [TestMethod, TestCategory("Unit")]
    public void Archive_AlreadyArchived_Throws_AndChangesNothing()
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = fixture.Seed("one", "two");
        fixture.Service.Archive(seeded[0].Id);
        var before = fixture.StoreSnapshot();
        var steps = fixture.History.UndoCount;

        Assert.ThrowsExactly<InvalidOperationException>(() => fixture.Service.Archive(seeded[0].Id));

        Assert.AreEqual(before, fixture.StoreSnapshot());
        Assert.AreEqual(steps, fixture.History.UndoCount);
    }

    [TestMethod, TestCategory("Unit")]
    public void FailedArchive_LeavesStoreAndHistoryUnchanged()
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = fixture.Seed("one", "two");
        Assert.IsTrue(fixture.Items.Delete(seeded[1].Id), "the ITEM is removed behind the service");
        var before = fixture.StoreSnapshot();

        Assert.ThrowsExactly<InvalidOperationException>(() => fixture.Service.Archive(seeded[1].Id));

        Assert.AreEqual(before, fixture.StoreSnapshot());
        Assert.AreEqual(0, fixture.History.UndoCount);
        Assert.AreEqual(0, fixture.History.RedoCount);
    }

    [TestMethod, TestCategory("Unit")]
    public void Archive_DoesNotEmptyTheHistory_AndPushesOneStep()
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = fixture.Seed("Pay rent", "two");
        fixture.Service.ToggleStatus(seeded[1].Id);
        Assert.AreEqual(1, fixture.History.UndoCount);

        fixture.Service.Archive(seeded[0].Id);

        Assert.AreEqual(2, fixture.History.UndoCount);
        Assert.AreEqual("Archive 'Pay rent'", fixture.History.NextUndo!.Description);
        Assert.AreEqual(seeded[0].Id, fixture.History.NextUndo.AffectedItemId);
    }

    [TestMethod, TestCategory("Unit")]
    public void Delete_RemovesTheItemAndItsId_OthersKeepTheirOrder()
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = fixture.Seed("one", "two", "three");

        fixture.Service.DeletePermanently(seeded[1].Id);

        Assert.IsNull(fixture.Items.FindById(seeded[1].Id), "the ITEM is gone from the store");
        CollectionAssert.DoesNotContain(fixture.Items.GetAll().Select(item => item.Id).ToArray(), seeded[1].Id);
        CollectionAssert.AreEqual(
            new[] { seeded[0].Id, seeded[2].Id },
            fixture.Backlog.GetCurrentOrdering().ToArray(),
            "the id is gone from the ordering and the others keep their order");
        CollectionAssert.AreEqual(
            new[] { seeded[0].Id, seeded[2].Id },
            fixture.Backlog.GetOrderedBacklog().Select(item => item.Id).ToArray());
    }

    [TestMethod, TestCategory("Unit")]
    public void Delete_OneOfTwoSameTitles_DeletesOnlyThatId()
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = fixture.Seed("Same", "Same");

        fixture.Service.DeletePermanently(seeded[1].Id);

        Assert.IsNotNull(fixture.Items.FindById(seeded[0].Id));
        Assert.IsNull(fixture.Items.FindById(seeded[1].Id));
        Assert.AreEqual(1, fixture.Items.GetAll().Count);
    }

    [TestMethod, TestCategory("Unit")]
    public void Delete_LastItem_LeavesTheItemsCollectionEmpty()
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = fixture.Seed("only");

        fixture.Service.DeletePermanently(seeded[0].Id);

        Assert.AreEqual(0, fixture.Items.GetAll().Count);
        Assert.AreEqual(0, fixture.Backlog.GetOrderedBacklog().Count);
        Assert.AreEqual(0, fixture.Backlog.GetCurrentOrdering().Count);
    }

    [TestMethod, TestCategory("Unit")]
    public void Delete_EmptiesBothStacks_AlsoRightAfterAnUndo()
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = fixture.Seed("one", "two");
        fixture.Service.ToggleStatus(seeded[0].Id);
        fixture.Service.ToggleStatus(seeded[1].Id);
        Assert.IsTrue(fixture.History.Undo());
        Assert.AreEqual(1, fixture.History.UndoCount);
        Assert.AreEqual(1, fixture.History.RedoCount);

        fixture.Service.DeletePermanently(seeded[0].Id);

        Assert.AreEqual(0, fixture.History.UndoCount);
        Assert.AreEqual(0, fixture.History.RedoCount);
        Assert.IsFalse(fixture.History.Undo(), "an Undo after a Delete finds nothing to undo");
        Assert.IsFalse(fixture.History.Redo());
    }

    [TestMethod, TestCategory("Unit")]
    public void Delete_WithAnEmptyHistory_RaisesNoError()
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = fixture.Seed("one");
        Assert.AreEqual(0, fixture.History.UndoCount);

        fixture.Service.DeletePermanently(seeded[0].Id);

        Assert.AreEqual(0, fixture.History.UndoCount);
        Assert.AreEqual(0, fixture.History.RedoCount);
        Assert.IsNull(fixture.Items.FindById(seeded[0].Id));
    }

    [TestMethod, TestCategory("Unit")]
    public void Delete_CommitsBeforeTheHistoryIsEmptied()
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = fixture.Seed("one", "two");
        fixture.Service.ToggleStatus(seeded[1].Id);
        var goneWhenTheHistoryChanged = new List<bool>();
        fixture.History.Changed += (_, _) => goneWhenTheHistoryChanged.Add(fixture.Items.FindById(seeded[0].Id) is null);

        fixture.Service.DeletePermanently(seeded[0].Id);

        Assert.AreEqual(1, goneWhenTheHistoryChanged.Count, "the history was emptied once");
        Assert.IsTrue(goneWhenTheHistoryChanged[0], "the Delete had already committed when the history was emptied");
    }

    [TestMethod, TestCategory("Unit")]
    public void Delete_MissingItem_Throws_AndChangesNothing()
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = fixture.Seed("one", "two");
        fixture.Service.ToggleStatus(seeded[0].Id);
        fixture.Service.DeletePermanently(seeded[1].Id);
        fixture.Service.ToggleStatus(seeded[0].Id);
        var before = fixture.StoreSnapshot();
        var steps = fixture.History.UndoCount;

        Assert.ThrowsExactly<InvalidOperationException>(() => fixture.Service.DeletePermanently(seeded[1].Id), "a second Delete of the same id");
        Assert.ThrowsExactly<InvalidOperationException>(() => fixture.Service.DeletePermanently(Guid.NewGuid()));

        Assert.AreEqual(before, fixture.StoreSnapshot());
        Assert.AreEqual(steps, fixture.History.UndoCount, "a rejected Delete does not empty the history");
    }

    [TestMethod, TestCategory("Unit")]
    public void FailedDelete_KeepsStoreAndHistory()
    {
        using var folder = new TempFolder();
        Guid[] ids;
        using (var store = StoreFile.OpenOrCreate(folder.Path, mayCreateFolder: false))
        {
            using var seed = BacklogFixture.Over(store.Database!, Today);
            ids = [.. seed.Seed("one", "two").Select(item => item.Id)];
        }

        var readOnly = new LiteDB.ConnectionString
        {
            Filename = System.IO.Path.Combine(folder.Path, StoreFile.FileName),
            Connection = LiteDB.ConnectionType.Direct,
            ReadOnly = true,
        };
        using var database = new LiteDB.LiteDatabase(readOnly, StoreMapper.Create());
        using var fixture = BacklogFixture.Over(database, Today);
        fixture.History.Push(new Todo2026.Core.History.HistoryStep("earlier step", () => { }, () => { }));
        fixture.History.Push(new Todo2026.Core.History.HistoryStep("another step", () => { }, () => { }));
        var before = fixture.StoreSnapshot();

        Assert.Throws<Exception>(() => fixture.Service.DeletePermanently(ids[0]));

        Assert.AreEqual(before, fixture.StoreSnapshot());
        Assert.AreEqual(2, fixture.History.UndoCount, "every history step is kept");
        Assert.IsNotNull(fixture.Items.FindById(ids[0]));
    }

    // A, B, C in this stored order with C SCHEDULED, so Default order must move C to the top.
    private static Item[] AbcWithScheduledC()
    {
        var a = Item.Create("A", "", Today);
        var b = Item.Create("B", "", Today);
        var c = Item.Create("C", "", Today);
        c.Status = ItemStatus.Scheduled;
        return [a, b, c];
    }

    [TestMethod, TestCategory("Unit")]
    public void ApplyDefaultOrder_PersistsTheSortedOrdering_AndPushesOneStep()
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = fixture.Seed(AbcWithScheduledC());

        var changed = fixture.Service.ApplyDefaultOrder();

        Assert.IsTrue(changed);
        CollectionAssert.AreEqual(
            new[] { seeded[2].Id, seeded[0].Id, seeded[1].Id },
            fixture.Backlog.GetCurrentOrdering().ToArray(),
            "the sorted ordering is the persisted ordering");
        Assert.AreEqual(1, fixture.History.UndoCount);
        Assert.AreEqual("Default order", fixture.History.NextUndo!.Description);
        Assert.IsNull(fixture.History.NextUndo.AffectedItemId, "no single card to reveal");
    }

    [TestMethod, TestCategory("Unit")]
    public void UndoAndRedoDefaultOrder_RestoreAndReapplyTheOrdering()
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = fixture.Seed(AbcWithScheduledC());
        var before = fixture.StoreSnapshot();
        fixture.Service.ApplyDefaultOrder();
        var after = fixture.StoreSnapshot();

        Assert.IsTrue(fixture.History.Undo());
        Assert.AreEqual(before, fixture.StoreSnapshot(), "Undo restores the exact previous ordering");
        CollectionAssert.AreEqual(
            new[] { seeded[0].Id, seeded[1].Id, seeded[2].Id },
            fixture.Backlog.GetCurrentOrdering().ToArray());

        Assert.IsTrue(fixture.History.Redo());
        Assert.AreEqual(after, fixture.StoreSnapshot(), "Redo re-applies the Default order");
    }

    [TestMethod, TestCategory("Unit")]
    public void ApplyDefaultOrder_ChangesNoItemField()
    {
        using var fixture = BacklogFixture.Create(Today);
        fixture.Seed(AbcWithScheduledC());
        var itemsBefore = StoreHelpers.Snapshot(fixture.Database, StoreCollections.Items);
        fixture.Time.SetDate(Today.AddDays(3));

        fixture.Service.ApplyDefaultOrder();

        Assert.AreEqual(itemsBefore, StoreHelpers.Snapshot(fixture.Database, StoreCollections.Items), "LastModifiedDate included");
    }

    [TestMethod, TestCategory("Unit")]
    public void ApplyDefaultOrder_AlreadySorted_WritesNothing_AndAddsNoStep()
    {
        using var fixture = BacklogFixture.Create(Today);
        var abc = AbcWithScheduledC();
        fixture.Seed(abc[2], abc[0], abc[1]);
        var before = fixture.StoreSnapshot();

        var changed = fixture.Service.ApplyDefaultOrder();

        Assert.IsFalse(changed);
        Assert.AreEqual(before, fixture.StoreSnapshot(), "no write");
        Assert.AreEqual(0, fixture.History.UndoCount, "no history step");
    }

    [TestMethod, TestCategory("Unit")]
    public void ApplyDefaultOrder_Twice_SecondIsANoOp()
    {
        using var fixture = BacklogFixture.Create(Today);
        fixture.Seed(AbcWithScheduledC());

        Assert.IsTrue(fixture.Service.ApplyDefaultOrder());
        var afterFirst = fixture.StoreSnapshot();
        Assert.AreEqual(1, fixture.History.UndoCount);

        Assert.IsFalse(fixture.Service.ApplyDefaultOrder());

        Assert.AreEqual(afterFirst, fixture.StoreSnapshot());
        Assert.AreEqual(1, fixture.History.UndoCount, "the second press pushed nothing");
    }

    [TestMethod, TestCategory("Unit")]
    public void ApplyDefaultOrder_EmptyBacklog_ReturnsFalse_AndCreatesNoOrdering()
    {
        using var fixture = BacklogFixture.Create(Today);

        Assert.IsFalse(fixture.Service.ApplyDefaultOrder());

        Assert.AreEqual(0, fixture.Database.GetCollection(StoreCollections.BacklogOrder).Count());
        Assert.AreEqual(0, fixture.History.UndoCount);
    }

    [TestMethod, TestCategory("Unit")]
    public void ApplyDefaultOrder_UsesTheDayOfTheClock()
    {
        using var fixture = BacklogFixture.Create(Today);
        var plain = Item.Create("plain", "", Today);
        var dated = Item.Create("dated", "", Today);
        dated.Deadline = Today.AddDays(2);
        var seeded = fixture.Seed(plain, dated);

        Assert.IsFalse(fixture.Service.ApplyDefaultOrder(), "the Deadline is still two days away");

        fixture.Time.SetDate(Today.AddDays(2));
        Assert.IsTrue(fixture.Service.ApplyDefaultOrder(), "on the Deadline day the ITEM is expired");

        CollectionAssert.AreEqual(
            new[] { seeded[1].Id, seeded[0].Id },
            fixture.Backlog.GetCurrentOrdering().ToArray());
    }

    [TestMethod, TestCategory("Unit")]
    public void FailedDefaultOrder_LeavesStoreAndHistoryUnchanged()
    {
        using var folder = new TempFolder();
        using (var store = StoreFile.OpenOrCreate(folder.Path, mayCreateFolder: false))
        {
            using var seed = BacklogFixture.Over(store.Database!, Today);
            seed.Seed(AbcWithScheduledC());
        }

        var readOnly = new LiteDB.ConnectionString
        {
            Filename = System.IO.Path.Combine(folder.Path, StoreFile.FileName),
            Connection = LiteDB.ConnectionType.Direct,
            ReadOnly = true,
        };
        using var database = new LiteDB.LiteDatabase(readOnly, StoreMapper.Create());
        using var fixture = BacklogFixture.Over(database, Today);
        fixture.History.Push(new Todo2026.Core.History.HistoryStep("earlier step", () => { }, () => { }));
        var before = fixture.StoreSnapshot();

        Assert.Throws<Exception>(() => fixture.Service.ApplyDefaultOrder());

        Assert.AreEqual(before, fixture.StoreSnapshot());
        Assert.AreEqual(1, fixture.History.UndoCount, "the history is as it was");
        Assert.AreEqual(0, fixture.History.RedoCount);
    }

    [TestMethod, TestCategory("Unit")]
    public void Create_BlankTitle_Throws_AndWritesNothing()
    {
        using var fixture = BacklogFixture.Create(Today);
        fixture.Seed("one");
        var before = fixture.StoreSnapshot();

        Assert.ThrowsExactly<ArgumentException>(() => fixture.Service.Create("", "x"));
        Assert.ThrowsExactly<ArgumentException>(() => fixture.Service.Create("   ", "x"));
        Assert.ThrowsExactly<ArgumentException>(() => fixture.Service.Create("\t", "x"));

        Assert.AreEqual(before, fixture.StoreSnapshot());
    }

    // Order BACKLOG, Manual Ordering (BKLG-10): the target is the zero-based index the ITEM occupies in the resulting list.
    [TestMethod, TestCategory("Unit")]
    public void Move_Down_ShiftsTheItemsBetweenUp()
    {
        using var fixture = BacklogFixture.Create(Today);
        var s = fixture.Seed("a", "b", "c", "d");

        var changed = fixture.Service.MoveItem(s[0].Id, 2);

        Assert.IsTrue(changed);
        CollectionAssert.AreEqual(new[] { s[1].Id, s[2].Id, s[0].Id, s[3].Id }, fixture.Backlog.GetCurrentOrdering().ToArray());
        CollectionAssert.AreEqual(new[] { s[1].Id, s[2].Id, s[0].Id, s[3].Id }, fixture.Backlog.GetOrderedBacklog().Select(item => item.Id).ToArray());
    }

    [TestMethod, TestCategory("Unit")]
    public void Move_Up_ShiftsTheItemsBetweenDown()
    {
        using var fixture = BacklogFixture.Create(Today);
        var s = fixture.Seed("a", "b", "c", "d");

        var changed = fixture.Service.MoveItem(s[3].Id, 1);

        Assert.IsTrue(changed);
        CollectionAssert.AreEqual(new[] { s[0].Id, s[3].Id, s[1].Id, s[2].Id }, fixture.Backlog.GetCurrentOrdering().ToArray());
    }

    [TestMethod, TestCategory("Unit")]
    public void Move_ToTheFirstAndLastIndex_Works()
    {
        using var fixture = BacklogFixture.Create(Today);
        var s = fixture.Seed("a", "b", "c");

        Assert.IsTrue(fixture.Service.MoveItem(s[2].Id, 0));
        CollectionAssert.AreEqual(new[] { s[2].Id, s[0].Id, s[1].Id }, fixture.Backlog.GetCurrentOrdering().ToArray());

        Assert.IsTrue(fixture.Service.MoveItem(s[2].Id, 2));
        CollectionAssert.AreEqual(new[] { s[0].Id, s[1].Id, s[2].Id }, fixture.Backlog.GetCurrentOrdering().ToArray());
    }

    [TestMethod, TestCategory("Unit")]
    public void Move_ToTheSameIndex_WritesNothing_AndAddsNoStep()
    {
        using var fixture = BacklogFixture.Create(Today);
        var s = fixture.Seed("a", "b", "c");
        var before = fixture.StoreSnapshot();

        var changed = fixture.Service.MoveItem(s[1].Id, 1);

        Assert.IsFalse(changed);
        Assert.AreEqual(before, fixture.StoreSnapshot());
        Assert.AreEqual(0, fixture.History.UndoCount);
    }

    [TestMethod, TestCategory("Unit")]
    public void Move_OutOfRange_Throws_AndChangesNothing()
    {
        using var fixture = BacklogFixture.Create(Today);
        var s = fixture.Seed("a", "b", "c");
        var before = fixture.StoreSnapshot();

        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => fixture.Service.MoveItem(s[0].Id, -1));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => fixture.Service.MoveItem(s[0].Id, 3));

        Assert.AreEqual(before, fixture.StoreSnapshot());
        Assert.AreEqual(0, fixture.History.UndoCount);
    }

    [TestMethod, TestCategory("Unit")]
    public void Move_UnknownItem_Throws_AndChangesNothing()
    {
        using var fixture = BacklogFixture.Create(Today);
        fixture.Seed("a", "b");
        var before = fixture.StoreSnapshot();

        Assert.ThrowsExactly<InvalidOperationException>(() => fixture.Service.MoveItem(Guid.NewGuid(), 1));

        Assert.AreEqual(before, fixture.StoreSnapshot());
        Assert.AreEqual(0, fixture.History.UndoCount);
    }

    [TestMethod, TestCategory("Unit")]
    public void Move_ChangesNoItemField()
    {
        using var fixture = BacklogFixture.Create(Today);
        var s = fixture.Seed("a", "b", "c");
        var itemsBefore = StoreHelpers.Snapshot(fixture.Database, StoreCollections.Items);

        fixture.Service.MoveItem(s[0].Id, 2);

        Assert.AreEqual(itemsBefore, StoreHelpers.Snapshot(fixture.Database, StoreCollections.Items));
    }

    [TestMethod, TestCategory("Unit")]
    public void UndoMove_RestoresTheOrdering()
    {
        using var fixture = BacklogFixture.Create(Today);
        var s = fixture.Seed("a", "b", "c", "d");
        var before = fixture.StoreSnapshot();
        fixture.Service.MoveItem(s[0].Id, 3);

        Assert.IsTrue(fixture.History.Undo());

        Assert.AreEqual(before, fixture.StoreSnapshot());
        Assert.IsTrue(fixture.History.Redo());
        CollectionAssert.AreEqual(new[] { s[1].Id, s[2].Id, s[3].Id, s[0].Id }, fixture.Backlog.GetCurrentOrdering().ToArray());
    }

    [TestMethod, TestCategory("Unit")]
    public void Move_PushesAMoveStepNamedAfterTheTitle()
    {
        using var fixture = BacklogFixture.Create(Today);
        var s = fixture.Seed("Pay rent", "two");

        fixture.Service.MoveItem(s[0].Id, 1);

        Assert.AreEqual(1, fixture.History.UndoCount);
        Assert.AreEqual("Move 'Pay rent'", fixture.History.NextUndo!.Description);
        Assert.AreEqual(s[0].Id, fixture.History.NextUndo.AffectedItemId);
    }

    // Every BACKLOG change is made on the BACKLOG page, so each step records it as its origin (Undo Last Change flow 1b(a)).
    [TestMethod, TestCategory("Unit")]
    public void EveryBacklogStep_RecordsTheBacklogPage()
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = fixture.Seed(AbcWithScheduledC());
        var undoCount = 0;

        void AssertPushed(string what)
        {
            Assert.AreEqual(++undoCount, fixture.History.UndoCount, what + " pushed one step");
            Assert.AreEqual(Todo2026.Core.History.SessionPage.Backlog, fixture.History.NextUndo!.OriginPage, what);
        }

        fixture.Service.Create("new", "");
        AssertPushed("Create");

        fixture.Service.ToggleStatus(seeded[0].Id);
        AssertPushed("ToggleStatus");

        fixture.Service.Archive(seeded[1].Id);
        AssertPushed("Archive");

        Assert.IsTrue(fixture.Service.ApplyDefaultOrder(), "the ordering differs from the default one");
        AssertPushed("ApplyDefaultOrder");

        Assert.IsTrue(fixture.Service.MoveItem(seeded[2].Id, fixture.Backlog.GetOrderedBacklog().Count - 1), "the ITEM moves");
        AssertPushed("MoveItem");
    }

    [TestMethod, TestCategory("Unit")]
    public void FailedMove_LeavesStoreAndHistoryUnchanged()
    {
        using var folder = new TempFolder();
        Guid[] ids;
        using (var store = StoreFile.OpenOrCreate(folder.Path, mayCreateFolder: false))
        {
            using var seed = BacklogFixture.Over(store.Database!, Today);
            ids = [.. seed.Seed("one", "two", "three").Select(item => item.Id)];
        }

        var readOnly = new LiteDB.ConnectionString
        {
            Filename = System.IO.Path.Combine(folder.Path, StoreFile.FileName),
            Connection = LiteDB.ConnectionType.Direct,
            ReadOnly = true,
        };
        using var database = new LiteDB.LiteDatabase(readOnly, StoreMapper.Create());
        using var fixture = BacklogFixture.Over(database, Today);
        fixture.History.Push(new Todo2026.Core.History.HistoryStep("earlier step", () => { }, () => { }));
        var before = fixture.StoreSnapshot();

        Assert.Throws<Exception>(() => fixture.Service.MoveItem(ids[0], 2));

        Assert.AreEqual(before, fixture.StoreSnapshot());
        Assert.AreEqual(1, fixture.History.UndoCount, "the history is as it was");
        Assert.AreEqual(0, fixture.History.RedoCount);
    }
}
