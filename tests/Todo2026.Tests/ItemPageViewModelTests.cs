using Todo2026.Core.Domain;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

[TestClass]
public sealed class ItemPageViewModelTests
{
    private static readonly DateOnly Today = new(2026, 11, 10);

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
}
