using Todo2026.App.ViewModels;
using Todo2026.App.ViewModels.Dialogs;
using Todo2026.Core.Domain;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

// Create New ITEM on the ITEM PAGE: nothing is stored until the first Save.
[TestClass]
public sealed class NewItemPageTests
{
    private static readonly DateOnly Today = new(2026, 12, 5);
    private static readonly string[] PayRentThenExisting = ["Pay rent", "existing"];

    [TestMethod, TestCategory("Unit")]
    public void NewItemCommand_AsksForTheNewItemPage_AndWritesNothing()
    {
        using var fixture = BacklogFixture.Create(Today);
        var page = fixture.NewPage();
        var before = fixture.StoreSnapshot();
        var requests = 0;
        fixture.Navigator.NewItemRequested += (_, _) => requests++;

        page.NewItemCommand.Execute(null);

        Assert.AreEqual(1, requests);
        Assert.AreEqual(before, fixture.StoreSnapshot());
    }

    [TestMethod, TestCategory("Unit")]
    public async Task UntouchedNewItem_ClosesWithoutAQuestion_AndStoresNothing()
    {
        using var fixture = BacklogFixture.Create(Today);
        using var page = NewDraft(fixture);
        var before = fixture.StoreSnapshot();

        Assert.IsFalse(page.SaveCommand.CanExecute(null));
        Assert.IsTrue(await page.ConfirmLeaveAsync());
        Assert.IsFalse(fixture.Dialogs.IsOpen);
        Assert.AreEqual(before, fixture.StoreSnapshot());
    }

    [TestMethod, TestCategory("Unit")]
    public async Task Discard_StoresNothing()
    {
        using var fixture = BacklogFixture.Create(Today);
        using var page = NewDraft(fixture);
        var before = fixture.StoreSnapshot();
        page.Title = "Pay rent";

        var leaving = page.ConfirmLeaveAsync();
        fixture.AnswerUnsavedChanges(UnsavedChangesChoice.Discard);

        Assert.IsTrue(await leaving);
        Assert.AreEqual(before, fixture.StoreSnapshot());
        Assert.AreEqual(0, fixture.History.UndoCount);
    }

    [TestMethod, TestCategory("Unit")]
    public void FirstSave_CreatesTheItemFirst_AsOneUndoableStep()
    {
        using var fixture = BacklogFixture.Create(Today);
        fixture.Seed("existing");
        using var page = NewDraft(fixture);
        page.Title = "Pay rent";

        page.SaveCommand.Execute(null);

        Assert.IsFalse(page.IsNew);
        Assert.IsFalse(page.HasChanges);
        CollectionAssert.AreEqual(PayRentThenExisting, fixture.Backlog.GetOrderedBacklog().Select(item => item.Title).ToArray());
        var stored = fixture.Items.FindById(page.Id)!;
        Assert.AreEqual(Today, stored.CreatedDate);
        Assert.AreEqual(ItemStatus.Open, stored.Status);
        Assert.AreEqual(1, fixture.History.UndoCount);

        // A later Save updates the same ITEM and, as for any ITEM, empties the session history.
        page.Title = "Pay the rent";
        page.SaveCommand.Execute(null);
        Assert.AreEqual("Pay the rent", fixture.Items.FindById(page.Id)!.Title);
        Assert.AreEqual(2, fixture.Items.GetAll().Count);
        Assert.AreEqual(0, fixture.History.UndoCount);
    }

    private static ItemPageViewModel NewDraft(BacklogFixture fixture) =>
        new(Item.Create("", "", fixture.Service.Today()), fixture.EditService, fixture.Dialogs, fixture.Notifications,
            fixture.Navigator, fixture.TagService, fixture.Opener, fixture.FileStore, fixture.EmailConverter)
        {
            Create = fixture.Service.Create,
        };
}
