using Todo2026.App.ViewModels;
using Todo2026.Core.Domain;
using Todo2026.Core.Storage;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

[TestClass]
public sealed class BacklogPageViewModelTests
{
    private static readonly DateOnly Today = new(2026, 11, 10);

    [TestMethod, TestCategory("Unit")]
    public void EmptyStore_ShowsEmptyState_AndCreatesNoOrderingDocument()
    {
        using var folder = new TempFolder();
        using var store = StoreFile.OpenOrCreate(folder.Path, mayCreateFolder: false);
        var database = store.Database!;

        var viewModel = new BacklogPageViewModel(new BacklogRepository(database));

        Assert.IsTrue(viewModel.IsEmpty);
        Assert.IsFalse(viewModel.HasItems);
        Assert.AreEqual(0, database.GetCollection(StoreCollections.BacklogOrder).Count());
    }

    [TestMethod, TestCategory("Unit")]
    public void SingleItem_HidesEmptyState_AndListsItsTitle()
    {
        using var folder = new TempFolder();
        using var store = StoreFile.OpenOrCreate(folder.Path, mayCreateFolder: false);
        var database = store.Database!;
        var item = Item.Create("Only one", "", Today);
        new ItemRepository(database).Insert(item);
        new BacklogRepository(database).SaveCurrentOrdering([item.Id]);

        var viewModel = new BacklogPageViewModel(new BacklogRepository(database));

        Assert.IsFalse(viewModel.IsEmpty);
        Assert.IsTrue(viewModel.HasItems);
        Assert.AreEqual("Only one", viewModel.Items.Single().Title);
    }
}
