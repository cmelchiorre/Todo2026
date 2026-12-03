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

    private static readonly int[] IndexOneTwice = [1, 1];

    private static readonly string[] PayRentThenOlder = ["Pay rent", "older"];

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

    // ARCH-03, D-13: the Reopen button asks first; the text names the TAGs the Reopen creates again. Cancel changes nothing.
    [TestMethod, TestCategory("Unit")]
    public void Reopen_AsksWithTheReopenText_AndCancelChangesNothing()
    {
        using var fixture = BacklogFixture.Create(Today);
        fixture.SeedTag("work", "#C9D6F5");
        var item = Archived("Pay rent", new(2026, 11, 20), new(2026, 11, 1), "work", "home");
        fixture.Items.Insert(item);
        using var page = fixture.NewArchivePage();
        var before = fixture.StoreSnapshot();

        page.Items.Single().ReopenCommand.Execute(null);

        var dialog = fixture.ConfirmationDialog;
        Assert.IsNotNull(dialog, "Reopen asks first");
        Assert.AreEqual("Reopen ITEM?", dialog.Heading);
        Assert.AreEqual("'Pay rent' will go back to the top of the BACKLOG as open. The TAG(s) 'home' will be created again.", dialog.Message);
        Assert.AreEqual("Reopen", dialog.ConfirmLabel);
        Assert.AreEqual(before, fixture.StoreSnapshot(), "nothing changes while the dialog is open");

        fixture.AnswerConfirmation(false);

        Assert.AreEqual(before, fixture.StoreSnapshot(), "Cancel changes nothing");
        Assert.AreEqual(item.Id, page.Items.Single().Id, "the ITEM stays on the ARCHIVE PAGE");
        Assert.IsFalse(fixture.History.CanUndo);
    }

    // D-13: several TAGs are named in carried order; an ITEM whose TAGs all exist has no TAG sentence.
    [TestMethod, TestCategory("Unit")]
    public void ReopenText_NamesSeveralTags_AndHasNoTagSentenceWhenNoneIsMissing()
    {
        using var fixture = BacklogFixture.Create(Today);
        fixture.SeedTag("work", "#C9D6F5");
        fixture.Items.Insert(Archived("two missing", new(2026, 11, 25), new(2026, 11, 1), "zeta", "work", "alpha"));
        fixture.Items.Insert(Archived("none missing", new(2026, 11, 20), new(2026, 11, 1), "Work"));
        using var page = fixture.NewArchivePage();

        page.Items[0].ReopenCommand.Execute(null);
        Assert.AreEqual(
            "'two missing' will go back to the top of the BACKLOG as open. The TAG(s) 'zeta', 'alpha' will be created again.",
            fixture.ConfirmationDialog!.Message);
        fixture.AnswerConfirmation(false);

        page.Items[1].ReopenCommand.Execute(null);
        Assert.AreEqual("'none missing' will go back to the top of the BACKLOG as open.", fixture.ConfirmationDialog!.Message);
        fixture.AnswerConfirmation(false);
    }

    // D-14, ordering edge: Confirm removes the card; the other cards keep their order, nothing is re-sorted.
    [TestMethod, TestCategory("Unit")]
    public void Reopen_Confirmed_RemovesTheCard_AndKeepsTheOtherCardsInTheirOrder()
    {
        using var fixture = BacklogFixture.Create(Today);
        var backlog = fixture.Seed("on the backlog");
        fixture.Items.Insert(Archived("oldest", new(2026, 11, 20), new(2026, 11, 1)));
        fixture.Items.Insert(Archived("middle", new(2026, 11, 25), new(2026, 11, 2)));
        fixture.Items.Insert(Archived("newest", new(2026, 11, 25), new(2026, 11, 10)));
        using var page = fixture.NewArchivePage();
        var newest = page.Items[0];
        var middle = page.Items[1];
        var oldest = page.Items[2];

        middle.ReopenCommand.Execute(null);
        fixture.AnswerConfirmation(true);

        CollectionAssert.AreEqual(new[] { newest, oldest }, page.Items.ToArray(), "the same cards, in the same order");
        Assert.AreEqual(2, page.TotalCount);
        Assert.IsFalse(page.IsEmpty);
        CollectionAssert.AreEqual(
            new[] { middle.Id, backlog[0].Id },
            fixture.Backlog.GetOrderedBacklog().Select(item => item.Id).ToArray(),
            "the reopened ITEM is first on the BACKLOG");
        Assert.AreEqual(0, fixture.Notifications.Items.Count);
    }

    // WR-03 (Edit TAG: an archived badge has the color of the TAG with that name): a Reopen that creates a TAG again colors the
    // badges of the remaining cards at once, without moving a card.
    [TestMethod, TestCategory("Unit")]
    public void Reopen_ThatCreatesATagAgain_ColorsTheOtherCardsThatCarryIt()
    {
        using var fixture = BacklogFixture.Create(Today);
        fixture.Items.Insert(Archived("reopened", new(2026, 11, 25), new(2026, 11, 2), "gone"));
        fixture.Items.Insert(Archived("other", new(2026, 11, 20), new(2026, 11, 1), "Gone"));
        fixture.Items.Insert(Archived("plain", new(2026, 11, 19), new(2026, 11, 1)));
        using var page = fixture.NewArchivePage();
        var other = page.Items[1];
        var plain = page.Items[2];
        Assert.IsNull(other.Badges.Single().Color);

        page.Items[0].ReopenCommand.Execute(null);
        fixture.AnswerConfirmation(true);

        var color = fixture.Tags.GetAll().Single().Color;
        Assert.AreEqual(color, other.Badges.Single().Color);
        Assert.AreEqual("Gone", other.Badges.Single().Name, "the ITEM keeps its own spelling");
        CollectionAssert.AreEqual(new[] { other, plain }, page.Items.ToArray(), "the same cards, in the same order");
        Assert.AreEqual(0, fixture.Notifications.Items.Count);
    }

    // WR-03: a card built later, after a change of the sort choice, uses the colors read after the Reopen, and the "#"
    // suggestions spell the name as the TAG that was created again.
    [TestMethod, TestCategory("Unit")]
    public void Reopen_ThatCreatesATagAgain_AlsoRefreshesTheColorsOfASortAndTheSuggestions()
    {
        using var fixture = BacklogFixture.Create(Today);
        fixture.Items.Insert(Archived("report one", new(2026, 11, 25), new(2026, 11, 2), "gone"));
        fixture.Items.Insert(Archived("report two", new(2026, 11, 20), new(2026, 11, 1), "Gone"));
        using var page = fixture.NewArchivePage();
        page.FilterText = "report";
        page.ApplyFilterCommand.Execute(null);

        page.Items.Single(card => card.Title == "report one").ReopenCommand.Execute(null);
        fixture.AnswerConfirmation(true);
        page.SortChoice = Todo2026.Core.Archive.ArchiveSort.Relevance;
        page.SortChoice = Todo2026.Core.Archive.ArchiveSort.ArchiveDate;

        Assert.AreEqual(fixture.Tags.GetAll().Single().Color, page.Items.Single().Badges.Single().Color);
        page.FilterText = "#g";
        page.UpdateSuggestions(2);
        Assert.AreEqual("gone", page.Suggestions.Items.Single().Name);
    }

    // Empty edge: reopening the only ARCHIVED ITEM leaves the empty-ARCHIVE state.
    [TestMethod, TestCategory("Unit")]
    public void Reopen_OfTheOnlyArchivedItem_LeavesTheEmptyState()
    {
        using var fixture = BacklogFixture.Create(Today);
        fixture.Items.Insert(Archived("only", new(2026, 11, 20), new(2026, 11, 1)));
        using var page = fixture.NewArchivePage();

        page.Items.Single().ReopenCommand.Execute(null);
        fixture.AnswerConfirmation(true);

        Assert.AreEqual(0, page.Items.Count);
        Assert.AreEqual(0, page.TotalCount);
        Assert.IsTrue(page.IsEmpty);
    }

    // A Reopen the store refuses (the ITEM was reopened elsewhere meanwhile) gives one calm notice; the data is unchanged.
    [TestMethod, TestCategory("Unit")]
    public void Reopen_Refused_ShowsOneNotice_AndChangesNothing()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = Archived("Pay rent", new(2026, 11, 20), new(2026, 11, 1));
        fixture.Items.Insert(item);
        using var page = fixture.NewArchivePage();

        page.Items.Single().ReopenCommand.Execute(null);
        var reopenedElsewhere = fixture.Items.FindById(item.Id)!;
        reopenedElsewhere.Status = ItemStatus.Open;
        reopenedElsewhere.ArchivedDate = null;
        fixture.Items.Update(reopenedElsewhere);
        var before = fixture.StoreSnapshot();
        fixture.AnswerConfirmation(true);

        var notice = fixture.Notifications.Items.Single();
        Assert.AreEqual("The ITEM could not be reopened", notice.Title);
        Assert.IsTrue(notice.Detail.EndsWith("Your data is unchanged.", StringComparison.Ordinal), notice.Detail);
        Assert.AreEqual(before, fixture.StoreSnapshot());
        Assert.IsFalse(fixture.History.CanUndo);
    }

    // While a dialog is open a second Reopen does nothing.
    [TestMethod, TestCategory("Unit")]
    public void Reopen_WhileADialogIsOpen_DoesNothing()
    {
        using var fixture = BacklogFixture.Create(Today);
        fixture.Items.Insert(Archived("first", new(2026, 11, 25), new(2026, 11, 1)));
        fixture.Items.Insert(Archived("second", new(2026, 11, 20), new(2026, 11, 1)));
        using var page = fixture.NewArchivePage();

        page.Items[0].ReopenCommand.Execute(null);
        var first = fixture.ConfirmationDialog;
        page.Items[1].ReopenCommand.Execute(null);

        Assert.AreSame(first, fixture.ConfirmationDialog, "the open dialog is not replaced");
        fixture.AnswerConfirmation(false);
        Assert.IsFalse(fixture.Dialogs.IsOpen);
    }

    // D-14: after the card left, the view is asked to focus the Reopen button of the card now at the index the reopened card had
    // (the next one), and the view falls back to the previous card or the page. The index is the one the card had in the list.
    [TestMethod, TestCategory("Unit")]
    public void Reopen_AsksTheViewToFocus_AtTheIndexTheCardLeft()
    {
        using var fixture = BacklogFixture.Create(Today);
        fixture.Items.Insert(Archived("oldest", new(2026, 11, 20), new(2026, 11, 1)));
        fixture.Items.Insert(Archived("middle", new(2026, 11, 25), new(2026, 11, 2)));
        fixture.Items.Insert(Archived("newest", new(2026, 11, 25), new(2026, 11, 10)));
        using var page = fixture.NewArchivePage();
        var requests = new List<int>();
        page.ReopenFocusRequested += (_, index) => requests.Add(index);

        page.Items[1].ReopenCommand.Execute(null);
        fixture.AnswerConfirmation(false);
        Assert.AreEqual(0, requests.Count, "Cancel moves nothing");

        page.Items[1].ReopenCommand.Execute(null);
        fixture.AnswerConfirmation(true);
        page.Items[1].ReopenCommand.Execute(null);
        fixture.AnswerConfirmation(true);

        CollectionAssert.AreEqual(IndexOneTwice, requests, "the middle card, then the last one, left at index 1");
        Assert.AreEqual("newest", page.Items.Single().Title);
    }

    // Through the real ChangeHistory: Undo of the Reopen on the ARCHIVE PAGE re-reads the list, and the card is back in place.
    [TestMethod, TestCategory("Unit")]
    public void UndoOfAReopen_BringsTheCardBack()
    {
        using var fixture = BacklogFixture.Create(Today);
        fixture.Items.Insert(Archived("older", new(2026, 11, 20), new(2026, 11, 1)));
        fixture.Items.Insert(Archived("Pay rent", new(2026, 11, 25), new(2026, 11, 2)));
        using var page = fixture.NewArchivePage();
        page.Items[0].ReopenCommand.Execute(null);
        fixture.AnswerConfirmation(true);
        Assert.AreEqual("Reopen 'Pay rent'", fixture.History.NextUndo!.Description);

        fixture.SessionHistory.UndoCommand.Execute(null);

        CollectionAssert.AreEqual(PayRentThenOlder, page.Items.Select(card => card.Title).ToArray());
        Assert.AreEqual(2, page.TotalCount);
        Assert.AreEqual(0, fixture.Notifications.Items.Count);
    }
}
