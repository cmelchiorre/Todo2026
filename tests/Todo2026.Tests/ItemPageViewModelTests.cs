using Todo2026.App.ViewModels.Dialogs;
using Todo2026.Core.Backlog;
using Todo2026.Core.Domain;
using Todo2026.Core.Storage;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

[TestClass]
public sealed class ItemPageViewModelTests
{
    private static readonly DateOnly Today = new(2026, 11, 10);

    private static readonly string[] ExpectedOrder = ["one", "second", "three"];

    [TestMethod, TestCategory("Unit")]
    public void OpensWithThePersistedValues_AndNoChanges()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed(Item.Create("Pay rent", "Before the 5th", Today))[0];

        using var page = fixture.NewItemPage(item.Id);

        Assert.AreEqual(item.Id, page.Id);
        Assert.AreEqual("Pay rent", page.Title);
        Assert.AreEqual("Before the 5th", page.Description);
        Assert.IsFalse(page.HasChanges);
        Assert.IsFalse(page.SaveCommand.CanExecute(null), "Save is disabled while nothing changed");
    }

    [TestMethod, TestCategory("Unit")]
    public void EditingTheTitle_EnablesSave()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed("Pay rent")[0];
        using var page = fixture.NewItemPage(item.Id);
        var changes = 0;
        page.SaveCommand.CanExecuteChanged += (_, _) => changes++;

        page.Title = "Pay the rent";

        Assert.IsTrue(page.HasChanges);
        Assert.IsTrue(page.SaveCommand.CanExecute(null));
        Assert.IsTrue(changes >= 1, "CanExecuteChanged is raised when the draft changes");
        Assert.AreEqual("Pay rent", fixture.Items.FindById(item.Id)!.Title, "nothing is written while the USER types");
    }

    [TestMethod, TestCategory("Unit")]
    public void Save_WritesTheDraft_AndTheDraftBecomesTheBaseline()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed("Pay rent")[0];
        using var page = fixture.NewItemPage(item.Id);
        var saves = 0;
        page.Saved += (_, _) => saves++;
        page.Title = "Pay the rent";
        page.Description = "By the 5th";

        Assert.IsTrue(page.TrySave());

        var stored = fixture.Items.FindById(item.Id)!;
        Assert.AreEqual("Pay the rent", stored.Title);
        Assert.AreEqual("By the 5th", stored.Description);
        Assert.AreEqual(1, saves);
        Assert.IsFalse(page.HasChanges);
        Assert.IsFalse(page.SaveCommand.CanExecute(null), "Save is disabled right after a Save");
    }

    [TestMethod, TestCategory("Unit")]
    public void Close_RequestsCloseFromTheNavigator()
    {
        using var fixture = BacklogFixture.Create(Today);
        var closes = 0;
        fixture.Navigator.ItemCloseRequested += (_, _) => closes++;
        using var page = fixture.NewItemPage(Item.Create("Pay rent", "", Today));

        page.CloseCommand.Execute(null);

        Assert.AreEqual(1, closes);
    }

    [TestMethod, TestCategory("Unit")]
    public void BlankTitle_IsAcceptedInTheDraft_DisablesSave_AndShowsTheMessage()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed("Pay rent")[0];
        using var page = fixture.NewItemPage(item.Id);
        Assert.IsFalse(page.IsTitleRequiredVisible, "a valid Title shows no message");
        Assert.AreEqual("Save (Ctrl+S)", page.SaveToolTip);

        foreach (var blank in new[] { "", "   " })
        {
            page.Title = blank;

            Assert.AreEqual(blank, page.Draft.Title, "the blank Title is accepted in the draft");
            Assert.IsFalse(page.SaveCommand.CanExecute(null), $"Save is disabled for '{blank}'");
            Assert.IsTrue(page.IsTitleRequiredVisible);
            Assert.AreEqual("A title is required to save.", page.TitleRequiredMessage);
            Assert.AreEqual("A title is required to save.", page.SaveToolTip);
        }

        page.Title = "x";

        Assert.IsFalse(page.IsTitleRequiredVisible, "the message disappears with a visible character");
        Assert.AreEqual("Save (Ctrl+S)", page.SaveToolTip);
        Assert.IsTrue(page.SaveCommand.CanExecute(null));
    }

    [TestMethod, TestCategory("Unit")]
    public void RetypingThePersistedTitle_DisablesSaveAgain()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed("Pay rent")[0];
        using var page = fixture.NewItemPage(item.Id);

        page.Title = "Pay rents";
        Assert.IsTrue(page.SaveCommand.CanExecute(null));

        page.Title = "Pay rent";

        Assert.IsFalse(page.HasChanges);
        Assert.IsFalse(page.SaveCommand.CanExecute(null));
    }

    [TestMethod, TestCategory("Unit")]
    public void EmptyOrWhitespaceDescription_IsValid_AndEnablesSave()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed(Item.Create("Pay rent", "Before the 5th", Today))[0];
        using var page = fixture.NewItemPage(item.Id);

        page.Description = "";
        Assert.IsTrue(page.HasChanges, "clearing the Description is a change");
        Assert.IsTrue(page.SaveCommand.CanExecute(null));

        page.Description = "  ";
        Assert.IsTrue(page.HasChanges);
        Assert.IsTrue(page.SaveCommand.CanExecute(null));

        Assert.IsTrue(page.TrySave());
        Assert.AreEqual("  ", fixture.Items.FindById(item.Id)!.Description, "a whitespace Description is saved as given");
        Assert.IsFalse(page.HasChanges);
    }

    [TestMethod, TestCategory("Unit")]
    public void FailedSave_ShowsOneNotice_KeepsTheDraft_AndSaveStaysEnabled()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed("Pay rent")[0];
        using var page = fixture.NewItemPage(item.Id);
        page.Title = "Pay the rent";
        page.Description = "By the 5th";
        Assert.IsTrue(fixture.Items.Delete(item.Id), "the ITEM is removed behind the service");

        var saved = page.TrySave();

        Assert.IsFalse(saved);
        var notice = fixture.Notifications.Items.Single();
        Assert.AreEqual("The ITEM could not be saved", notice.Title);
        StringAssert.EndsWith(notice.Detail, "Your data is unchanged.");
        Assert.AreEqual("Pay the rent", page.Title, "the draft is kept");
        Assert.AreEqual("By the 5th", page.Description);
        Assert.IsTrue(page.HasChanges);
        Assert.IsTrue(page.SaveCommand.CanExecute(null), "Save stays enabled to try again");
    }

    [TestMethod, TestCategory("Unit")]
    public void SaveIsDisabled_BehindAnOpenDialog()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed("Pay rent")[0];
        using var page = fixture.NewItemPage(item.Id);
        page.Title = "Pay the rent";
        Assert.IsTrue(page.SaveCommand.CanExecute(null));
        var changes = 0;
        page.SaveCommand.CanExecuteChanged += (_, _) => changes++;

        _ = fixture.Dialogs.ShowAsync(new CaptureItemDialogViewModel());

        Assert.IsFalse(page.SaveCommand.CanExecute(null), "a dialog is open");
        Assert.IsTrue(changes >= 1, "CanExecuteChanged is raised when the dialog opens");

        fixture.Dialogs.Current!.CancelCommand.Execute(null);

        Assert.IsTrue(page.SaveCommand.CanExecute(null), "the dialog closed");
    }

    [TestMethod, TestCategory("Unit")]
    public void Save_NeverReordersTheBacklog()
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = fixture.Seed("one", "two", "three");
        var orderingBefore = StoreHelpers.Snapshot(fixture.Database, StoreCollections.BacklogOrder);
        using var page = fixture.NewItemPage(seeded[1].Id);
        page.Title = "second";

        Assert.IsTrue(page.TrySave());

        Assert.AreEqual(orderingBefore, StoreHelpers.Snapshot(fixture.Database, StoreCollections.BacklogOrder));
        CollectionAssert.AreEqual(
            ExpectedOrder,
            fixture.Backlog.GetOrderedBacklog().Select(item => item.Title).ToArray());
    }

    [TestMethod, TestCategory("Unit")]
    public void LineBreaksInAPastedTitle_BecomeSpacesAtSave()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed("Pay rent")[0];
        using var page = fixture.NewItemPage(item.Id);
        page.Title = "a\r\nb";

        Assert.IsTrue(page.TrySave());

        Assert.AreEqual("a b", page.Title, "the page shows the saved, normalized Title");
        Assert.AreEqual("a b", fixture.Items.FindById(item.Id)!.Title);
        Assert.IsFalse(page.HasChanges);
    }
}
