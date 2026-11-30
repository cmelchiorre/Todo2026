using Todo2026.Core.Archive;
using Todo2026.Core.Domain;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

// ARCH-01 (Show ARCHIVE PAGE, D-06): the ARCHIVE is every ARCHIVED ITEM, ArchivedDate most recent first, then CreatedDate most
// recent first, then the Id as the deterministic last key (assumption A5). The read is one query over a real store and writes
// nothing.
[TestClass]
public sealed class ArchiveServiceTests
{
    private static readonly DateOnly Today = new(2026, 11, 30);

    private static readonly string[] ExpectedSpecOrder = ["archived 11-25, created 11-10", "archived 11-25, created 11-02", "archived 11-20, created 11-01"];

    private static readonly string[] WorkOnly = ["work"];

    private static Item Archived(string title, DateOnly archivedDate, DateOnly createdDate)
    {
        var item = Item.Create(title, "", createdDate);
        item.Status = ItemStatus.Archived;
        item.ArchivedDate = archivedDate;
        return item;
    }

    private static Item WithId(Item item, Guid id)
    {
        item.Id = id;
        return item;
    }

    [TestMethod, TestCategory("Unit")]
    public void Order_IsArchivedDateDescending_ThenCreatedDateDescending()
    {
        Item[] items =
        [
            Archived("archived 11-20, created 11-01", new(2026, 11, 20), new(2026, 11, 1)),
            Archived("archived 11-25, created 11-02", new(2026, 11, 25), new(2026, 11, 2)),
            Archived("archived 11-25, created 11-10", new(2026, 11, 25), new(2026, 11, 10)),
        ];

        var ordered = ArchiveOrdering.Order(items);

        CollectionAssert.AreEqual(ExpectedSpecOrder, ordered.Select(item => item.Title).ToArray());
    }

    // Adjacency and ordering edges: same ArchivedDate and same CreatedDate -> Id order, whatever the input order, on every call;
    // neither ITEM is merged nor dropped.
    [TestMethod, TestCategory("Unit")]
    public void Order_SameDays_FollowsTheId_WhateverTheInputOrder()
    {
        var low = WithId(Archived("low", new(2026, 11, 25), new(2026, 11, 2)), Guid.Parse("00000000-0000-0000-0000-000000000001"));
        var high = WithId(Archived("high", new(2026, 11, 25), new(2026, 11, 2)), Guid.Parse("00000000-0000-0000-0000-000000000002"));

        var forward = ArchiveOrdering.Order([low, high]);
        var backward = ArchiveOrdering.Order([high, low]);

        Assert.AreEqual(2, forward.Count, "neither ITEM is merged nor dropped");
        CollectionAssert.AreEqual(new[] { low.Id, high.Id }, forward.Select(item => item.Id).ToArray());
        CollectionAssert.AreEqual(new[] { low.Id, high.Id }, backward.Select(item => item.Id).ToArray());
        CollectionAssert.AreEqual(forward.ToArray(), ArchiveOrdering.Order([high, low]).ToArray(), "stable across calls");
    }

    [TestMethod, TestCategory("Unit")]
    public void GetArchive_ListsOnlyArchivedItems_NeverOpenOrScheduled()
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = fixture.Seed("open", "scheduled");
        fixture.Service.ToggleStatus(seeded[1].Id);
        var archived = Archived("archived", new(2026, 11, 20), new(2026, 11, 1));
        fixture.Items.Insert(archived);

        var archive = fixture.ArchiveService.GetArchive();

        Assert.AreEqual(archived.Id, archive.Single().Id);
        Assert.AreEqual(ItemStatus.Archived, archive.Single().Status);
    }

    [TestMethod, TestCategory("Unit")]
    public void GetArchive_IsEmpty_WithNoArchivedItem_AndHoldsExactlyOne_WithOne()
    {
        using var fixture = BacklogFixture.Create(Today);
        fixture.Seed("open");
        Assert.AreEqual(0, fixture.ArchiveService.GetArchive().Count);

        fixture.Items.Insert(Archived("only", new(2026, 11, 20), new(2026, 11, 1)));

        Assert.AreEqual("only", fixture.ArchiveService.GetArchive().Single().Title);
    }

    [TestMethod, TestCategory("Unit")]
    public void GetArchive_FollowsTheArchiveOrder()
    {
        using var fixture = BacklogFixture.Create(Today);
        fixture.Items.Insert(Archived("archived 11-20, created 11-01", new(2026, 11, 20), new(2026, 11, 1)));
        fixture.Items.Insert(Archived("archived 11-25, created 11-02", new(2026, 11, 25), new(2026, 11, 2)));
        fixture.Items.Insert(Archived("archived 11-25, created 11-10", new(2026, 11, 25), new(2026, 11, 10)));

        var archive = fixture.ArchiveService.GetArchive();

        CollectionAssert.AreEqual(ExpectedSpecOrder, archive.Select(item => item.Title).ToArray());
    }

    // The ITEMs returned are copies: a caller that changes one changes nothing in the store.
    [TestMethod, TestCategory("Unit")]
    public void GetArchive_ReturnsCopies_AndWritesNothing()
    {
        using var fixture = BacklogFixture.Create(Today);
        fixture.Seed("open");
        var archived = Archived("archived", new(2026, 11, 20), new(2026, 11, 1));
        archived.Tags = ["work"];
        fixture.Items.Insert(archived);
        var before = fixture.StoreSnapshot();

        var first = fixture.ArchiveService.GetArchive().Single();
        first.Title = "changed";
        first.Tags.Add("home");

        Assert.AreEqual(before, fixture.StoreSnapshot(), "showing the ARCHIVE writes nothing");
        var again = fixture.ArchiveService.GetArchive().Single();
        Assert.AreEqual("archived", again.Title);
        CollectionAssert.AreEqual(WorkOnly, again.Tags);
    }

    // Encoding edge: no length or normalization rule applies; Title and Description come back exactly as stored.
    [TestMethod, TestCategory("Unit")]
    public void GetArchive_KeepsTitleAndDescriptionExactlyAsStored()
    {
        using var fixture = BacklogFixture.Create(Today);
        var archived = Archived("  Café  é  ", new(2026, 11, 20), new(2026, 11, 1));
        archived.Description = "line one\nline two  ";
        fixture.Items.Insert(archived);

        var read = fixture.ArchiveService.GetArchive().Single();

        Assert.AreEqual(archived.Title, read.Title);
        Assert.AreEqual(archived.Description, read.Description);
    }

    [TestMethod, TestCategory("Unit")]
    public void Today_IsTheLocalDateOfTheTimeProvider()
    {
        using var fixture = BacklogFixture.Create(Today);

        Assert.AreEqual(Today, fixture.ArchiveService.Today());
    }
}
