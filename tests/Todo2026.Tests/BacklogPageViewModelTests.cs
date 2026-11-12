using System.IO;
using LiteDB;
using Todo2026.App.ViewModels;
using Todo2026.App.ViewModels.Dialogs;
using Todo2026.Core.Actions;
using Todo2026.Core.Storage;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

[TestClass]
public sealed class BacklogPageViewModelTests
{
    private static readonly DateOnly Today = new(2026, 11, 10);
    private static readonly string[] ExpectedTitles = ["C", "A", "B"];
    private static readonly string[] ExpectedFailedTitles = ["one", "two"];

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

    [TestMethod, TestCategory("Unit")]
    public void ConfirmedCreate_RequestsTheItemPageForTheNewItem()
    {
        using var fixture = BacklogFixture.Create(Today);
        fixture.Seed("existing");
        var viewModel = fixture.NewPage();
        var opened = new List<Guid>();
        fixture.Navigator.ItemOpenRequested += (_, id) => opened.Add(id);

        viewModel.NewItemCommand.Execute(null);
        var dialog = (CaptureItemDialogViewModel)fixture.Dialogs.Current!;
        dialog.Title = "Pay rent";
        dialog.CreateCommand.Execute(null);

        Assert.AreEqual(viewModel.Items[0].Id, opened.Single());
        Assert.AreEqual("Pay rent", viewModel.Items[0].Title);
    }

    [TestMethod, TestCategory("Unit")]
    public void FailedOrCancelledCreate_DoesNotRequestTheItemPage()
    {
        using var fixture = BacklogFixture.Create(Today);
        var viewModel = fixture.NewPage();
        var requests = 0;
        fixture.Navigator.ItemOpenRequested += (_, _) => requests++;

        viewModel.NewItemCommand.Execute(null);
        ((CaptureItemDialogViewModel)fixture.Dialogs.Current!).CancelCommand.Execute(null);

        Assert.AreEqual(0, requests);
    }

    [TestMethod, TestCategory("Unit")]
    public void OpeningAndClosingTheItemPage_ChangesNothingInTheStore()
    {
        using var fixture = BacklogFixture.Create(Today);
        fixture.Seed("one", "two");
        var before = fixture.StoreSnapshot();
        var itemId = fixture.Items.GetAll()[0].Id;
        var dashboardEntries = new List<NavigationEntry>
        {
            new(ActionRegistry.DashboardShowBacklog, "Icon.Backlog", "Nav.Backlog", true, () => fixture.NewPage()),
        };
        var dashboard = new DashboardViewModel(
            dashboardEntries,
            ActionRegistry.DashboardShowBacklog.Id,
            fixture.Notifications,
            fixture.Dialogs,
            fixture.Navigator,
            id => new ItemPageViewModel(fixture.Items.FindById(id)!, fixture.Navigator));

        fixture.Navigator.OpenItem(itemId);
        Assert.IsTrue(dashboard.IsItemPageOpen);
        fixture.Navigator.CloseItem();

        Assert.IsInstanceOfType<BacklogPageViewModel>(dashboard.ActivePage);
        Assert.AreEqual(before, fixture.StoreSnapshot());
    }

    [TestMethod, TestCategory("Unit")]
    public void CancelledDialog_LeavesTheStoreUnchanged()
    {
        using var fixture = BacklogFixture.Create(Today);
        fixture.Seed("one", "two");
        var viewModel = fixture.NewPage();
        var before = fixture.StoreSnapshot();
        var cards = viewModel.Items.ToArray();

        viewModel.NewItemCommand.Execute(null);
        var dialog = (CaptureItemDialogViewModel)fixture.Dialogs.Current!;
        dialog.Title = "Typed but cancelled";
        dialog.Description = "Never stored";
        dialog.CancelCommand.Execute(null);
        dialog.CancelCommand.Execute(null);

        Assert.IsFalse(fixture.Dialogs.IsOpen);
        Assert.AreEqual(before, fixture.StoreSnapshot());
        CollectionAssert.AreEqual(cards, viewModel.Items.ToArray());
        Assert.AreEqual(0, fixture.Notifications.Items.Count);
    }

    [TestMethod, TestCategory("Unit")]
    public void FailedCreate_ShowsNotice_AndChangesNothing()
    {
        using var folder = new TempFolder();
        using (var store = StoreFile.OpenOrCreate(folder.Path, mayCreateFolder: false))
        {
            using var seed = BacklogFixture.Over(store.Database!, Today);
            seed.Seed("one", "two");
        }

        var readOnly = new ConnectionString
        {
            Filename = Path.Combine(folder.Path, StoreFile.FileName),
            Connection = ConnectionType.Direct,
            ReadOnly = true,
        };
        using var database = new LiteDatabase(readOnly, StoreMapper.Create());
        using var fixture = BacklogFixture.Over(database, Today);
        var viewModel = fixture.NewPage();
        var before = fixture.StoreSnapshot();

        viewModel.NewItemCommand.Execute(null);
        var dialog = (CaptureItemDialogViewModel)fixture.Dialogs.Current!;
        dialog.Title = "Will fail";
        dialog.CreateCommand.Execute(null);

        var notice = fixture.Notifications.Items.Single();
        Assert.AreEqual("The ITEM could not be created", notice.Title);
        Assert.IsTrue(notice.Detail.EndsWith("Your data is unchanged.", StringComparison.Ordinal), notice.Detail);
        Assert.IsFalse(notice.Detail.Contains("Exception", StringComparison.Ordinal), notice.Detail);
        Assert.AreEqual(before, fixture.StoreSnapshot());
        CollectionAssert.AreEqual(ExpectedFailedTitles, viewModel.Items.Select(card => card.Title).ToArray());
    }
}
