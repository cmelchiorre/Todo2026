using LiteDB;
using Todo2026.App.ViewModels;
using Todo2026.Core.Domain;
using Todo2026.Core.Storage;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

[TestClass]
public sealed class StoreRoundTripTests
{
    private static readonly string[] ExpectedStoredOrder = ["B", "A", "C"];
    private static readonly string[] ExpectedTags = ["b", "a"];
    private static readonly DateOnly Today = new(2026, 11, 10);

    [TestMethod, TestCategory("Unit")]
    public void PersistedItems_AppearInStoredOrdering_AfterRestart()
    {
        using var appData = new TempFolder();
        using var baseDirectory = new TempFolder();
        var dataFolder = baseDirectory.Combine("Data");
        var a = Item.Create("A", "", Today);
        var b = Item.Create("B", "", Today);
        var c = Item.Create("C", "", Today);
        using (var seed = StoreFile.OpenOrCreate(dataFolder, mayCreateFolder: true))
        {
            var items = new ItemRepository(seed.Database!);
            items.Insert(a);
            items.Insert(b);
            items.Insert(c);
            new BacklogRepository(seed.Database!).SaveCurrentOrdering([b.Id, a.Id, c.Id]);
        }

        var startup = StoreHelpers.StartPointingAt(appData.Path, dataFolder, baseDirectory.Path);
        try
        {
            var before = StoreHelpers.Snapshot(startup.Database!, StoreCollections.BacklogOrder);
            var viewModel = new BacklogPageViewModel(new BacklogRepository(startup.Database!));

            CollectionAssert.AreEqual(ExpectedStoredOrder, viewModel.Items.Select(i => i.Title).ToArray());
            Assert.AreEqual(before, StoreHelpers.Snapshot(startup.Database!, StoreCollections.BacklogOrder));
        }
        finally
        {
            startup.Database?.Dispose();
        }
    }

    [TestMethod, TestCategory("Unit")]
    public void OrderingWithOnlyMissingOrArchivedIds_ShowsEmptyState_AndIsNotRewritten()
    {
        using var appData = new TempFolder();
        using var baseDirectory = new TempFolder();
        var dataFolder = baseDirectory.Combine("Data");
        var archived = Item.Create("archived", "", Today);
        archived.Status = ItemStatus.Archived;
        using (var seed = StoreFile.OpenOrCreate(dataFolder, mayCreateFolder: true))
        {
            new ItemRepository(seed.Database!).Insert(archived);
            new BacklogRepository(seed.Database!).SaveCurrentOrdering([archived.Id, Guid.NewGuid()]);
        }

        var startup = StoreHelpers.StartPointingAt(appData.Path, dataFolder, baseDirectory.Path);
        try
        {
            var before = StoreHelpers.Snapshot(startup.Database!, StoreCollections.BacklogOrder);
            var viewModel = new BacklogPageViewModel(new BacklogRepository(startup.Database!));

            Assert.IsTrue(viewModel.IsEmpty);
            Assert.AreEqual(0, viewModel.Items.Count);
            Assert.AreEqual(before, StoreHelpers.Snapshot(startup.Database!, StoreCollections.BacklogOrder));
        }
        finally
        {
            startup.Database?.Dispose();
        }
    }

    [TestMethod, TestCategory("Unit")]
    public void ItemsMissingFromOrdering_AreAppendedByCreatedDateThenId()
    {
        using var folder = new TempFolder();
        using var store = StoreFile.OpenOrCreate(folder.Path, mayCreateFolder: false);
        var database = store.Database!;
        var items = new ItemRepository(database);
        var first = WithCreated(Item.Create("first", "", Today), new DateOnly(2026, 1, 2));
        var second = WithCreated(Item.Create("second", "", Today), new DateOnly(2026, 1, 1));
        var third = WithCreated(Item.Create("third", "", Today), new DateOnly(2026, 1, 3));
        var fourth = WithCreated(Item.Create("fourth", "", Today), new DateOnly(2026, 1, 2));
        foreach (var item in new[] { first, second, third, fourth })
        {
            items.Insert(item);
        }

        // The ordering lists `third` and one id with no ITEM, which must be skipped.
        new BacklogRepository(database).SaveCurrentOrdering([third.Id, Guid.NewGuid()]);

        var appended = new[] { first, second, fourth }
            .OrderBy(i => i.CreatedDate).ThenBy(i => i.Id)
            .Select(i => i.Title);
        var expected = new List<string> { "third" };
        expected.AddRange(appended);

        var titles = new BacklogRepository(database).GetOrderedBacklog().Select(i => i.Title).ToArray();
        CollectionAssert.AreEqual(expected, titles);
    }

    [TestMethod, TestCategory("Unit")]
    public void Item_RoundTripsEveryField_PreservingEmptyAndWhitespace()
    {
        using var folder = new TempFolder();
        var original = new Item
        {
            Id = Guid.CreateVersion7(),
            Title = " padded ",
            Description = "",
            Contents = "  x ",
            Tags = ["b", "a"],
            Priority = Priority.High,
            Status = ItemStatus.Scheduled,
            CreatedDate = new DateOnly(2026, 11, 1),
            LastModifiedDate = new DateOnly(2026, 11, 2),
            ArchivedDate = null,
            Deadline = null,
            Reminder = new Reminder { Date = new DateOnly(2026, 12, 1), IntervalDays = 7 },
            Links = [new Link { Caption = "L2", Target = "t2" }, new Link { Caption = "L1", Target = "t1" }],
        };
        var bare = Item.Create("bare", "", Today);
        bare.Deadline = new DateOnly(2027, 2, 3);

        using (var store = StoreFile.OpenOrCreate(folder.Path, mayCreateFolder: false))
        {
            var items = new ItemRepository(store.Database!);
            items.Insert(original);
            items.Insert(bare);
        }

        using var reopened = StoreFile.OpenOrCreate(folder.Path, mayCreateFolder: false);
        var read = new ItemRepository(reopened.Database!).FindById(original.Id)!;

        Assert.AreEqual(" padded ", read.Title);
        Assert.AreEqual("", read.Description);
        Assert.AreEqual("  x ", read.Contents);
        CollectionAssert.AreEqual(ExpectedTags, read.Tags);
        Assert.AreEqual(Priority.High, read.Priority);
        Assert.AreEqual(ItemStatus.Scheduled, read.Status);
        Assert.AreEqual(original.CreatedDate, read.CreatedDate);
        Assert.AreEqual(original.LastModifiedDate, read.LastModifiedDate);
        Assert.IsNull(read.ArchivedDate);
        Assert.IsNull(read.Deadline);
        Assert.AreEqual(new DateOnly(2026, 12, 1), read.Reminder!.Date);
        Assert.AreEqual(7, read.Reminder.IntervalDays);
        Assert.AreEqual("L2", read.Links[0].Caption);
        Assert.AreEqual("L1", read.Links[1].Caption);

        var bareRead = new ItemRepository(reopened.Database!).FindById(bare.Id)!;
        Assert.IsNull(bareRead.Reminder);
        Assert.AreEqual(new DateOnly(2027, 2, 3), bareRead.Deadline);
    }

    [TestMethod, TestCategory("Unit")]
    public void Tag_RoundTrips_AndDuplicateNameIgnoringCaseIsRejected()
    {
        using var folder = new TempFolder();
        using var store = StoreFile.OpenOrCreate(folder.Path, mayCreateFolder: false);
        var tags = new TagRepository(store.Database!);
        tags.Insert(Tag.Create("Work", "#3F4FA0"));

        var found = tags.FindByName("  WORK ");
        Assert.IsNotNull(found);
        Assert.AreEqual("Work", found.Name);
        Assert.AreEqual("#3F4FA0", found.Color);
        Assert.AreEqual("work", Tag.KeyOf("  Work "));

        Assert.ThrowsExactly<LiteException>(() => tags.Insert(Tag.Create("  work ", "#000001")));
        Assert.AreEqual(1, tags.GetAll().Count);
    }

    [TestMethod, TestCategory("Unit")]
    public void MalformedRecord_MakesTheFirstPageReadFail_ThatStartupDegradesFrom()
    {
        using var folder = new TempFolder();
        using (var store = StoreFile.OpenOrCreate(folder.Path, mayCreateFolder: false))
        {
            store.Database!.GetCollection(StoreCollections.Items).Insert(
                new BsonDocument { ["_id"] = Guid.NewGuid(), ["Status"] = "Open", ["CreatedDate"] = "not-a-date" });
        }

        using var reopened = StoreFile.OpenOrCreate(folder.Path, mayCreateFolder: false);

        Assert.ThrowsExactly<FormatException>(() => new BacklogRepository(reopened.Database!).GetOrderedBacklog());
    }

    private static Item WithCreated(Item item, DateOnly created)
    {
        item.CreatedDate = created;
        return item;
    }
}
