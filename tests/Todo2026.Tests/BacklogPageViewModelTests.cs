using Todo2026.App.ViewModels.Dialogs;
using Todo2026.Core.Storage;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

[TestClass]
public sealed class BacklogPageViewModelTests
{
    private static readonly DateOnly Today = new(2026, 11, 10);
    private static readonly string[] ExpectedTitles = ["C", "A", "B"];

    [TestMethod, TestCategory("Unit")]
    public void EmptyStore_ShowsEmptyState_AndCreatesNoOrderingDocument()
    {
        using var fixture = BacklogFixture.Create(Today);

        var viewModel = fixture.NewPage();

        Assert.IsTrue(viewModel.IsEmpty);
        Assert.IsFalse(viewModel.HasItems);
        Assert.AreEqual(0, fixture.Database.GetCollection(StoreCollections.BacklogOrder).Count());
    }

    [TestMethod, TestCategory("Unit")]
    public void SingleItem_HidesEmptyState_AndListsItsTitle()
    {
        using var fixture = BacklogFixture.Create(Today);
        fixture.Seed("Only one");

        var viewModel = fixture.NewPage();

        Assert.IsFalse(viewModel.IsEmpty);
        Assert.IsTrue(viewModel.HasItems);
        Assert.AreEqual("Only one", viewModel.Items.Single().Title);
    }

    [TestMethod, TestCategory("Unit")]
    public void Cards_FollowThePersistedOrdering()
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = fixture.Seed("C", "A", "B");

        var viewModel = fixture.NewPage();

        CollectionAssert.AreEqual(ExpectedTitles, viewModel.Items.Select(card => card.Title).ToArray());
        CollectionAssert.AreEqual(seeded.Select(item => item.Id).ToArray(), viewModel.Items.Select(card => card.Id).ToArray());
    }

    [TestMethod, TestCategory("Unit")]
    public void Refresh_Twice_KeepsTheSameCardInstances_AndWritesNothing()
    {
        using var fixture = BacklogFixture.Create(Today);
        fixture.Seed("one", "two", "three");
        var viewModel = fixture.NewPage();
        var before = fixture.StoreSnapshot();
        var cards = viewModel.Items.ToArray();

        viewModel.Refresh();
        viewModel.Refresh();

        CollectionAssert.AreEqual(cards, viewModel.Items.ToArray());
        Assert.AreEqual(before, fixture.StoreSnapshot());
    }

    [TestMethod, TestCategory("Unit")]
    public void Refresh_OnEmptyStore_StillWritesNoOrderingDocument()
    {
        using var fixture = BacklogFixture.Create(Today);
        var viewModel = fixture.NewPage();

        viewModel.Refresh();
        viewModel.Refresh();

        Assert.AreEqual(0, fixture.Database.GetCollection(StoreCollections.BacklogOrder).Count());
    }

    [TestMethod, TestCategory("Unit")]
    public void NewItem_ConfirmedDialog_PutsTheItemFirst()
    {
        using var fixture = BacklogFixture.Create(Today);
        fixture.Seed("existing");
        var viewModel = fixture.NewPage();

        viewModel.NewItemCommand.Execute(null);
        var dialog = (CaptureItemDialogViewModel)fixture.Dialogs.Current!;
        dialog.Title = "Pay rent";
        dialog.CreateCommand.Execute(null);

        Assert.IsFalse(fixture.Dialogs.IsOpen);
        Assert.AreEqual("Pay rent", viewModel.Items[0].Title);
        Assert.AreEqual("existing", viewModel.Items[1].Title);
        Assert.IsFalse(viewModel.IsEmpty);
    }
}
