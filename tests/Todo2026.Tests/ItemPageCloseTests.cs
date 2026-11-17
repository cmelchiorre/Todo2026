using Todo2026.App.ViewModels.Dialogs;
using Todo2026.Core.Domain;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

// Close ITEM PAGE on the page view model: the Save / Discard / Cancel flow of the unsaved-changes dialog (ITEM-20, D-05).
[TestClass]
public sealed class ItemPageCloseTests
{
    private static readonly DateOnly Today = new(2026, 11, 10);

    [TestMethod, TestCategory("Unit")]
    public void Discard_ClosesAndWritesNothing()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed("Pay rent")[0];
        var closes = 0;
        fixture.Navigator.ItemCloseRequested += (_, _) => closes++;
        using var page = fixture.NewItemPage(item.Id);
        page.Title = "Pay the rent";
        var storeBefore = fixture.StoreSnapshot();
        var undoBefore = fixture.History.UndoCount;
        fixture.Time.SetDate(Today.AddDays(2));

        page.CloseCommand.Execute(null);

        Assert.IsNotNull(fixture.UnsavedChangesDialog, "the unsaved-changes dialog is open");
        Assert.IsTrue(fixture.UnsavedChangesDialog.IsSaveAvailable);
        Assert.AreEqual(0, closes, "nothing closes before the USER decides");

        fixture.AnswerUnsavedChanges(UnsavedChangesChoice.Discard);

        Assert.AreEqual(1, closes);
        Assert.IsFalse(fixture.Dialogs.IsOpen);
        Assert.AreEqual(storeBefore, fixture.StoreSnapshot(), "Discard writes nothing");
        Assert.AreEqual("Pay rent", fixture.Items.FindById(item.Id)!.Title);
        Assert.AreEqual(Today, fixture.Items.FindById(item.Id)!.LastModifiedDate);
        Assert.AreEqual(undoBefore, fixture.History.UndoCount, "the session history is untouched");
    }
}
