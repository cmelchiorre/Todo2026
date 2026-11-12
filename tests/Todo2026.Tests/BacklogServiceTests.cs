using Todo2026.Core.Domain;
using Todo2026.Core.Storage;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

[TestClass]
public sealed class BacklogServiceTests
{
    private static readonly DateOnly Today = new(2026, 11, 10);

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
