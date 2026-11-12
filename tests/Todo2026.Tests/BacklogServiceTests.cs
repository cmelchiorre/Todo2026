using Todo2026.Core.Domain;
using Todo2026.Core.Storage;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

[TestClass]
public sealed class BacklogServiceTests
{
    private static readonly DateOnly Today = new(2026, 11, 10);
    private static readonly string[] OnlyTag = ["tag"];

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
