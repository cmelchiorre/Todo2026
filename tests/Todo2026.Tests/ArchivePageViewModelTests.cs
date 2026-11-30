using Todo2026.App.Services;
using Todo2026.App.ViewModels;
using Todo2026.Core.Domain;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

// ARCH-01, ARCH-08 (Show ARCHIVE PAGE, D-03, D-04, D-06): one card per ARCHIVED ITEM in ARCHIVE order, "Archived <short date>",
// the TAG badges with a neutral color for a name whose TAG no longer exists, and a re-read after every Undo or Redo.
[TestClass]
public sealed class ArchivePageViewModelTests
{
    private static readonly DateOnly Today = new(2026, 11, 30);

    private static readonly string[] ExpectedOrder = ["newest", "middle", "oldest"];

    private static readonly string[] CarriedTags = ["Work", "gone", "home"];

    private static Item Archived(string title, DateOnly archivedDate, DateOnly createdDate, params string[] tags)
    {
        var item = Item.Create(title, "", createdDate);
        item.Status = ItemStatus.Archived;
        item.ArchivedDate = archivedDate;
        item.Tags = [.. tags];
        return item;
    }

    [TestMethod, TestCategory("Unit")]
    public void Cards_FollowTheArchiveOrder_AndShowTheArchivedDate()
    {
        using var fixture = BacklogFixture.Create(Today);
        fixture.Items.Insert(Archived("oldest", new(2026, 11, 20), new(2026, 11, 1)));
        fixture.Items.Insert(Archived("middle", new(2026, 11, 25), new(2026, 11, 2)));
        fixture.Items.Insert(Archived("newest", new(2026, 11, 25), new(2026, 11, 10)));

        using var page = fixture.NewArchivePage();

        CollectionAssert.AreEqual(ExpectedOrder, page.Items.Select(card => card.Title).ToArray());
        Assert.AreEqual("Archived " + DateText.Format(new(2026, 11, 25)), page.Items[0].ArchivedText);
        Assert.AreEqual("Archived " + DateText.Format(new(2026, 11, 20)), page.Items[2].ArchivedText);
        Assert.AreEqual(3, page.TotalCount);
        Assert.IsFalse(page.IsEmpty);
    }

    [TestMethod, TestCategory("Unit")]
    public void NoArchivedItem_IsEmpty_AndOpenItemsNeverShow()
    {
        using var fixture = BacklogFixture.Create(Today);
        fixture.Seed("open one", "open two");

        using var page = fixture.NewArchivePage();

        Assert.IsTrue(page.IsEmpty);
        Assert.AreEqual(0, page.Items.Count);
    }

    [TestMethod, TestCategory("Unit")]
    public void Card_ShowsTitleAndDescription_ExactlyAsStored()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = Archived(" Pay  rent ", new(2026, 11, 20), new(2026, 11, 1));
        item.Description = "monthly  ";
        fixture.Items.Insert(item);

        using var page = fixture.NewArchivePage();

        var card = page.Items.Single();
        Assert.AreEqual(item.Id, card.Id);
        Assert.AreEqual(" Pay  rent ", card.Title);
        Assert.AreEqual("monthly  ", card.Description);
        Assert.IsTrue(card.HasDescription);
        Assert.AreEqual("monthly  ", card.DescriptionToolTip);
    }

    // ARCH-08, D-04: badges in the ITEM's order, spelled as carried; a case-different existing TAG gives its color (Tag.KeyOf),
    // a name with no TAG gives no color, which renders the neutral badge.
    [TestMethod, TestCategory("Unit")]
    public void Badges_KeepTheItemOrder_MatchTagsIgnoringCase_AndAreNeutralForAMissingTag()
    {
        using var fixture = BacklogFixture.Create(Today);
        fixture.SeedTag("work", "#2E3A6E");
        fixture.SeedTag("home", "#E1F3E6");
        fixture.Items.Insert(Archived("tagged", new(2026, 11, 20), new(2026, 11, 1), CarriedTags));

        using var page = fixture.NewArchivePage();

        var badges = page.Items.Single().Badges;
        CollectionAssert.AreEqual(CarriedTags, badges.Select(badge => badge.Name).ToArray());
        Assert.AreEqual("#2E3A6E", badges[0].Color, "Work takes the color of the TAG work");
        Assert.IsNull(badges[1].Color, "no TAG named gone: neutral");
        Assert.AreEqual("neutral", badges[1].AutomationStatus);
        Assert.AreEqual("#E1F3E6", badges[2].Color);
        Assert.IsTrue(page.Items.Single().HasTags);
    }

    [TestMethod, TestCategory("Unit")]
    public void ItemWithoutTags_HasNoBadge()
    {
        using var fixture = BacklogFixture.Create(Today);
        fixture.Items.Insert(Archived("plain", new(2026, 11, 20), new(2026, 11, 1)));

        using var page = fixture.NewArchivePage();

        Assert.IsFalse(page.Items.Single().HasTags);
        Assert.AreEqual(0, page.Items.Single().Badges.Count);
    }

    [TestMethod, TestCategory("Unit")]
    public void Refresh_Twice_KeepsTheSameCards_AndWritesNothing()
    {
        using var fixture = BacklogFixture.Create(Today);
        fixture.Items.Insert(Archived("one", new(2026, 11, 20), new(2026, 11, 1)));
        fixture.Items.Insert(Archived("two", new(2026, 11, 21), new(2026, 11, 1)));
        using var page = fixture.NewArchivePage();
        var cards = page.Items.ToArray();
        var before = fixture.StoreSnapshot();

        page.Refresh();
        page.Refresh();

        CollectionAssert.AreEqual(cards, page.Items.ToArray());
        Assert.AreEqual(before, fixture.StoreSnapshot());
    }

    // Through the real ChangeHistory: archiving on the BACKLOG, then Undo and Redo, re-read the ARCHIVE each time.
    [TestMethod, TestCategory("Unit")]
    public void UndoAndRedo_ReReadTheArchive()
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = fixture.Seed("Pay rent", "other");
        fixture.Service.Archive(seeded[0].Id);
        using var page = fixture.NewArchivePage();
        Assert.AreEqual("Pay rent", page.Items.Single().Title);
        Assert.AreEqual("Archived " + DateText.Format(Today), page.Items.Single().ArchivedText);

        fixture.SessionHistory.UndoCommand.Execute(null);
        Assert.IsTrue(page.IsEmpty, "the Undo brought the ITEM back to the BACKLOG");
        Assert.AreEqual(0, page.Items.Count);

        fixture.SessionHistory.RedoCommand.Execute(null);
        Assert.AreEqual(seeded[0].Id, page.Items.Single().Id);
        Assert.AreEqual(0, fixture.Notifications.Items.Count);
    }

    [TestMethod, TestCategory("Unit")]
    public void Dispose_StopsTheReReadAfterUndo()
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = fixture.Seed("Pay rent");
        fixture.Service.Archive(seeded[0].Id);
        var page = fixture.NewArchivePage();
        page.Dispose();

        fixture.SessionHistory.UndoCommand.Execute(null);

        Assert.AreEqual(1, page.Items.Count, "a disposed page no longer reacts to Undo");
    }

    // Pitfall 7, failure notices: the store changed (the Undo committed) but the list cannot be re-read.
    [TestMethod, TestCategory("Unit")]
    public void FailingReReadAfterUndo_ShowsTheRefreshNotice()
    {
        using var fixture = BacklogFixture.Create(Today);
        using var other = BacklogFixture.Create(Today);
        var seeded = fixture.Seed("Pay rent");
        fixture.Service.Archive(seeded[0].Id);
        using var page = new ArchivePageViewModel(
            other.ArchiveService, fixture.TagService, fixture.SessionHistory, fixture.Notifications, fixture.Dialogs, fixture.Navigator);
        other.Database.Dispose();

        fixture.SessionHistory.UndoCommand.Execute(null);

        var notice = fixture.Notifications.Items.Single();
        Assert.AreEqual("The list could not be refreshed", notice.Title);
        Assert.IsTrue(notice.Detail.EndsWith("Reopen the page to reload it.", StringComparison.Ordinal), notice.Detail);
        Assert.AreEqual(ItemStatus.Open, fixture.Items.FindById(seeded[0].Id)!.Status, "the Undo itself committed");
    }
}
