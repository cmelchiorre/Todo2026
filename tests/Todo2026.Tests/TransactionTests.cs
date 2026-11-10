using LiteDB;
using Todo2026.Core.Domain;
using Todo2026.Core.Storage;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

[TestClass]
public sealed class TransactionTests
{
    private static readonly DateOnly Today = new(2026, 11, 10);

    [TestMethod, TestCategory("Unit")]
    public void LiteExceptionMidway_RollsBackItemsTagsAndOrdering_AndSurvivesReopen()
    {
        using var folder = new TempFolder();
        var seeded = Item.Create("seed", "", Today);
        using (var store = StoreFile.OpenOrCreate(folder.Path, mayCreateFolder: false))
        {
            new ItemRepository(store.Database!).Insert(seeded);
            new TagRepository(store.Database!).Insert(Tag.Create("Work", "#3F4FA0"));
            new BacklogRepository(store.Database!).SaveCurrentOrdering([seeded.Id]);
        }

        var before = Snapshot(folder.Path);
        var added = Item.Create("added", "", Today);

        using (var store = StoreFile.OpenOrCreate(folder.Path, mayCreateFolder: false))
        {
            var data = new DataStore(store.Database!);
            var items = new ItemRepository(store.Database!);
            var tags = new TagRepository(store.Database!);
            var backlog = new BacklogRepository(store.Database!);

            // The duplicate TAG name (differs only by case and spaces) makes the unique index throw midway.
            Assert.ThrowsExactly<LiteException>(() => data.InTransaction(() =>
            {
                items.Insert(added);
                backlog.SaveCurrentOrdering([seeded.Id, added.Id]);
                tags.Insert(Tag.Create("  work ", "#000001"));
            }));
        }

        Assert.AreEqual(before, Snapshot(folder.Path));
    }

    [TestMethod, TestCategory("Unit")]
    public void InvalidOperationAfterTwoWrites_IsRolledBack()
    {
        using var folder = new TempFolder();
        using (var store = StoreFile.OpenOrCreate(folder.Path, mayCreateFolder: false))
        {
            new ItemRepository(store.Database!).Insert(Item.Create("seed", "", Today));
        }

        var before = Snapshot(folder.Path);
        using (var store = StoreFile.OpenOrCreate(folder.Path, mayCreateFolder: false))
        {
            var data = new DataStore(store.Database!);
            var items = new ItemRepository(store.Database!);
            var backlog = new BacklogRepository(store.Database!);

            Assert.ThrowsExactly<InvalidOperationException>(() => data.InTransaction(() =>
            {
                items.Insert(Item.Create("one", "", Today));
                backlog.SaveCurrentOrdering([Guid.NewGuid()]);
                throw new InvalidOperationException("midway");
            }));
        }

        Assert.AreEqual(before, Snapshot(folder.Path));
    }

    [TestMethod, TestCategory("Unit")]
    public void NestedTransaction_JoinsOuter_AndInnerFailureRollsBackOuterWork()
    {
        using var folder = new TempFolder();
        using (var store = StoreFile.OpenOrCreate(folder.Path, mayCreateFolder: false))
        {
            new ItemRepository(store.Database!).Insert(Item.Create("seed", "", Today));
        }

        var before = Snapshot(folder.Path);
        using (var store = StoreFile.OpenOrCreate(folder.Path, mayCreateFolder: false))
        {
            var data = new DataStore(store.Database!);
            var items = new ItemRepository(store.Database!);

            Assert.ThrowsExactly<InvalidOperationException>(() => data.InTransaction(() =>
            {
                items.Insert(Item.Create("outer", "", Today));
                data.InTransaction(() => throw new InvalidOperationException("inner"));
            }));
        }

        Assert.AreEqual(before, Snapshot(folder.Path));
    }

    [TestMethod, TestCategory("Unit")]
    public void SuccessfulTransaction_ReturnsResult_AndCommits()
    {
        using var folder = new TempFolder();
        var added = Item.Create("kept", "", Today);
        using (var store = StoreFile.OpenOrCreate(folder.Path, mayCreateFolder: false))
        {
            var data = new DataStore(store.Database!);
            var result = data.InTransaction(() =>
            {
                new ItemRepository(store.Database!).Insert(added);
                return 42;
            });
            Assert.AreEqual(42, result);
        }

        using var reopened = StoreFile.OpenOrCreate(folder.Path, mayCreateFolder: false);
        Assert.IsNotNull(new ItemRepository(reopened.Database!).FindById(added.Id));
    }

    // Items, tags and the ordering as a restart would read them.
    private static string Snapshot(string folder)
    {
        using var store = StoreFile.OpenOrCreate(folder, mayCreateFolder: false);
        var database = store.Database!;
        return string.Join("\n---\n",
            StoreHelpers.Snapshot(database, StoreCollections.Items),
            StoreHelpers.Snapshot(database, StoreCollections.Tags),
            StoreHelpers.Snapshot(database, StoreCollections.BacklogOrder));
    }
}
