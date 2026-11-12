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

        var archived = fixture.Service.Archive(seeded[0].Id);

        Assert.AreEqual(ItemStatus.Archived, archived.Status);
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
}
