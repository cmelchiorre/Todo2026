using System.IO;
using LiteDB;
using Todo2026.App.ViewModels;
using Todo2026.App.ViewModels.Dialogs;
using Todo2026.Core.Actions;
using Todo2026.Core.Domain;
using Todo2026.Core.Storage;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

[TestClass]
public sealed class BacklogPageViewModelTests
{
    private static readonly DateOnly Today = new(2026, 11, 10);
    private static readonly string[] ExpectedTitles = ["C", "A", "B"];
    private static readonly string[] ExpectedMovedTitles = ["two", "three", "one"];
    private static readonly string[] ExpectedAbc = ["A", "B", "C"];
    private static readonly string[] ExpectedFailedTitles = ["one", "two"];
    private static readonly string[] ExistingOnly = ["existing"];
    private static readonly string[] PayRentThenExisting = ["Pay rent", "existing"];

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
            id => fixture.NewItemPage(id));

        fixture.Navigator.OpenItem(itemId);
        Assert.IsTrue(dashboard.IsItemPageOpen);
        fixture.Navigator.CloseItem();

        Assert.IsInstanceOfType<BacklogPageViewModel>(dashboard.ActivePage);
        Assert.AreEqual(before, fixture.StoreSnapshot());
    }

    [TestMethod, TestCategory("Unit")]
    public void UndoOfCreate_RemovesTheCard_RedoBringsItBack()
    {
        using var fixture = BacklogFixture.Create(Today);
        fixture.Seed("existing");
        var viewModel = fixture.NewPage();
        viewModel.NewItemCommand.Execute(null);
        var dialog = (CaptureItemDialogViewModel)fixture.Dialogs.Current!;
        dialog.Title = "Pay rent";
        dialog.CreateCommand.Execute(null);
        var createdId = viewModel.Items[0].Id;

        viewModel.History.UndoCommand.Execute(null);
        fixture.AnswerConfirmation(true);
        CollectionAssert.AreEqual(ExistingOnly, viewModel.Items.Select(card => card.Title).ToArray());
        Assert.IsNull(fixture.Items.FindById(createdId));

        viewModel.History.RedoCommand.Execute(null);
        CollectionAssert.AreEqual(PayRentThenExisting, viewModel.Items.Select(card => card.Title).ToArray());
        Assert.AreEqual(createdId, viewModel.Items[0].Id);
        Assert.AreEqual(0, fixture.Notifications.Items.Count, "success shows no notice (D-17)");
    }

    [TestMethod, TestCategory("Unit")]
    public void RedoOfCreate_RequestsRevealOfThatCard()
    {
        using var fixture = BacklogFixture.Create(Today);
        fixture.Seed("existing");
        var viewModel = fixture.NewPage();
        var created = fixture.Service.Create("Pay rent", "");
        viewModel.Refresh();
        fixture.History.Undo();
        var revealed = new List<Guid>();
        viewModel.RevealRequested += (_, id) => revealed.Add(id);

        fixture.SessionHistory.RedoCommand.Execute(null);

        Assert.AreEqual(created.Id, revealed.Single(), "raised once, with the id of the restored card");
        Assert.AreEqual(created.Id, viewModel.Items[0].Id);
    }

    [TestMethod, TestCategory("Unit")]
    public void UndoOfCreate_RequestsNoReveal()
    {
        using var fixture = BacklogFixture.Create(Today);
        var viewModel = fixture.NewPage();
        fixture.Service.Create("Pay rent", "");
        viewModel.Refresh();
        var revealed = new List<Guid>();
        viewModel.RevealRequested += (_, id) => revealed.Add(id);

        fixture.SessionHistory.UndoCommand.Execute(null);
        fixture.AnswerConfirmation(true);

        Assert.AreEqual(0, revealed.Count, "the removed card is not listed, so nothing is revealed");
        Assert.AreEqual(0, viewModel.Items.Count);
    }

    [TestMethod, TestCategory("Unit")]
    public void Reveal_OfAnUnlistedItem_RaisesNothing()
    {
        using var fixture = BacklogFixture.Create(Today);
        fixture.Seed("one");
        var viewModel = fixture.NewPage();
        var revealed = 0;
        viewModel.RevealRequested += (_, _) => revealed++;

        viewModel.Reveal(Guid.NewGuid());
        viewModel.Reveal(viewModel.Items[0].Id);

        Assert.AreEqual(1, revealed);
    }

    [TestMethod, TestCategory("Unit")]
    public void DisposedPage_DoesNotReactToUndo()
    {
        using var fixture = BacklogFixture.Create(Today);
        var viewModel = fixture.NewPage();
        var other = fixture.NewPage();
        fixture.Service.Create("created behind the pages", "");
        viewModel.Refresh();
        other.Refresh();
        Assert.AreEqual(1, viewModel.Items.Count);

        viewModel.Dispose();
        fixture.SessionHistory.UndoCommand.Execute(null);
        fixture.AnswerConfirmation(true);

        Assert.AreEqual(1, viewModel.Items.Count, "a disposed page is not refreshed");
        Assert.AreEqual(0, other.Items.Count, "a live page is refreshed");
    }

    [TestMethod, TestCategory("Unit")]
    public void ToggleStatus_UpdatesTheSameCardInPlace()
    {
        using var fixture = BacklogFixture.Create(Today);
        fixture.Seed("one", "two", "three");
        var viewModel = fixture.NewPage();
        var cards = viewModel.Items.ToArray();
        var openTip = cards[1].StatusToolTip;

        cards[1].ToggleStatusCommand.Execute(null);

        CollectionAssert.AreEqual(cards, viewModel.Items.ToArray(), "no card is re-created or moved");
        Assert.IsTrue(cards[1].IsScheduled);
        Assert.IsFalse(cards[0].IsScheduled);
        Assert.IsFalse(cards[2].IsScheduled);
        Assert.AreNotEqual(openTip, cards[1].StatusToolTip);
        Assert.AreEqual(0, fixture.Notifications.Items.Count);

        cards[1].ToggleStatusCommand.Execute(null);
        Assert.IsFalse(cards[1].IsScheduled);
        Assert.AreEqual(openTip, cards[1].StatusToolTip);
    }

    [TestMethod, TestCategory("Unit")]
    public void FailedToggle_ShowsACalmNotice()
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = fixture.Seed("one", "two");
        var viewModel = fixture.NewPage();
        fixture.Items.Delete(seeded[1].Id);
        var before = fixture.StoreSnapshot();

        viewModel.Items[1].ToggleStatusCommand.Execute(null);

        var notice = fixture.Notifications.Items.Single();
        Assert.AreEqual("The status could not be changed", notice.Title);
        Assert.IsTrue(notice.Detail.EndsWith("Your data is unchanged.", StringComparison.Ordinal), notice.Detail);
        Assert.IsFalse(notice.Detail.Contains("Exception", StringComparison.Ordinal), notice.Detail);
        Assert.AreEqual(before, fixture.StoreSnapshot());
        Assert.AreEqual(0, fixture.History.UndoCount);
    }

    [TestMethod, TestCategory("Unit")]
    public void ArchiveChoice_RemovesTheCard_OthersKeepTheirOrder()
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = fixture.Seed("one", "two", "three");
        var viewModel = fixture.NewPage();
        var cards = viewModel.Items.ToArray();

        viewModel.Items[1].ArchiveOrDeleteCommand.Execute(null);
        var dialog = (ArchiveDeleteDialogViewModel)fixture.Dialogs.Current!;
        Assert.AreEqual("two", dialog.ItemTitle);
        dialog.ArchiveCommand.Execute(null);

        Assert.IsFalse(fixture.Dialogs.IsOpen);
        CollectionAssert.AreEqual(new[] { cards[0], cards[2] }, viewModel.Items.ToArray(), "the others are the same cards, in order");
        Assert.AreEqual(ItemStatus.Archived, fixture.Items.FindById(seeded[1].Id)!.Status);
        Assert.AreEqual(0, fixture.Notifications.Items.Count, "no toast after Archive (D-17)");
        Assert.AreEqual(1, fixture.History.UndoCount);
    }

    [TestMethod, TestCategory("Unit")]
    public void CancelChoice_ChangesNothing()
    {
        using var fixture = BacklogFixture.Create(Today);
        fixture.Seed("one", "two");
        var viewModel = fixture.NewPage();
        var before = fixture.StoreSnapshot();
        var cards = viewModel.Items.ToArray();

        viewModel.Items[0].ArchiveOrDeleteCommand.Execute(null);
        ((ArchiveDeleteDialogViewModel)fixture.Dialogs.Current!).CancelCommand.Execute(null);

        Assert.IsFalse(fixture.Dialogs.IsOpen);
        Assert.AreEqual(before, fixture.StoreSnapshot());
        CollectionAssert.AreEqual(cards, viewModel.Items.ToArray());
        Assert.AreEqual(0, fixture.History.UndoCount);
        Assert.AreEqual(0, fixture.Notifications.Items.Count);
    }

    [TestMethod, TestCategory("Unit")]
    public void WhileTheDialogIsOpen_TheStoreIsUnchanged()
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = fixture.Seed("one", "two");
        var viewModel = fixture.NewPage();
        var before = fixture.StoreSnapshot();

        var pending = viewModel.ArchiveOrDeleteAsync(seeded[0].Id);

        Assert.IsTrue(fixture.Dialogs.IsOpen);
        Assert.IsFalse(pending.IsCompleted);
        Assert.AreEqual(before, fixture.StoreSnapshot(), "nothing is written before the USER chooses");

        ((ArchiveDeleteDialogViewModel)fixture.Dialogs.Current!).ArchiveCommand.Execute(null);

        Assert.IsTrue(pending.IsCompleted);
        Assert.AreNotEqual(before, fixture.StoreSnapshot());
        Assert.AreEqual(ItemStatus.Archived, fixture.Items.FindById(seeded[0].Id)!.Status);
    }

    [TestMethod, TestCategory("Unit")]
    public void ArchiveThenUndo_PutsTheCardBackAtItsIndex()
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = fixture.Seed("one", "two", "three");
        var viewModel = fixture.NewPage();

        viewModel.Items[1].ArchiveOrDeleteCommand.Execute(null);
        ((ArchiveDeleteDialogViewModel)fixture.Dialogs.Current!).ArchiveCommand.Execute(null);
        Assert.AreEqual(2, viewModel.Items.Count);

        fixture.SessionHistory.UndoCommand.Execute(null);

        CollectionAssert.AreEqual(
            new[] { seeded[0].Id, seeded[1].Id, seeded[2].Id },
            viewModel.Items.Select(card => card.Id).ToArray());
        Assert.AreEqual(ItemStatus.Open, fixture.Items.FindById(seeded[1].Id)!.Status);
    }

    [TestMethod, TestCategory("Unit")]
    public void FailedArchive_ShowsACalmNotice_AndChangesNothing()
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = fixture.Seed("one", "two");
        var viewModel = fixture.NewPage();
        fixture.Items.Delete(seeded[1].Id);
        var before = fixture.StoreSnapshot();

        viewModel.Items[1].ArchiveOrDeleteCommand.Execute(null);
        ((ArchiveDeleteDialogViewModel)fixture.Dialogs.Current!).ArchiveCommand.Execute(null);

        var notice = fixture.Notifications.Items.Single();
        Assert.AreEqual("The ITEM could not be archived", notice.Title);
        Assert.IsTrue(notice.Detail.EndsWith("Your data is unchanged.", StringComparison.Ordinal), notice.Detail);
        Assert.IsFalse(notice.Detail.Contains("Exception", StringComparison.Ordinal), notice.Detail);
        Assert.AreEqual(before, fixture.StoreSnapshot());
        Assert.AreEqual(0, fixture.History.UndoCount);
    }

    [TestMethod, TestCategory("Unit")]
    public void DeleteChoice_RemovesTheCard_AndEmptiesTheHistory()
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = fixture.Seed("one", "two", "three");
        var viewModel = fixture.NewPage();
        fixture.Service.ToggleStatus(seeded[0].Id);
        viewModel.Refresh();
        Assert.AreEqual(1, fixture.History.UndoCount);
        var cards = viewModel.Items.ToArray();

        viewModel.Items[1].ArchiveOrDeleteCommand.Execute(null);
        ((ArchiveDeleteDialogViewModel)fixture.Dialogs.Current!).DeleteCommand.Execute(null);

        Assert.IsFalse(fixture.Dialogs.IsOpen, "no further confirmation");
        CollectionAssert.AreEqual(new[] { cards[0], cards[2] }, viewModel.Items.ToArray());
        Assert.IsNull(fixture.Items.FindById(seeded[1].Id));
        Assert.AreEqual(0, fixture.History.UndoCount);
        Assert.AreEqual(0, fixture.History.RedoCount);
        Assert.IsFalse(fixture.SessionHistory.UndoCommand.CanExecute(null), "Undo is disabled after a Delete");
        Assert.AreEqual(0, fixture.Notifications.Items.Count);
    }

    [TestMethod, TestCategory("Unit")]
    public void DefaultChoice_DeletesNothing()
    {
        using var fixture = BacklogFixture.Create(Today);
        fixture.Seed("one", "two");
        var viewModel = fixture.NewPage();
        var before = fixture.StoreSnapshot();

        // A dismissal is the default choice; the dialog completes with Cancel.
        viewModel.Items[0].ArchiveOrDeleteCommand.Execute(null);
        ((ArchiveDeleteDialogViewModel)fixture.Dialogs.Current!).CancelCommand.Execute(null);

        Assert.AreEqual(before, fixture.StoreSnapshot());
        Assert.AreEqual(2, viewModel.Items.Count);
        Assert.AreEqual(2, fixture.Items.GetAll().Count);
    }

    [TestMethod, TestCategory("Unit")]
    public void FailedDelete_ShowsACalmNotice()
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
        fixture.History.Push(new Todo2026.Core.History.HistoryStep("earlier step", () => { }, () => { }));
        var before = fixture.StoreSnapshot();

        viewModel.Items[0].ArchiveOrDeleteCommand.Execute(null);
        ((ArchiveDeleteDialogViewModel)fixture.Dialogs.Current!).DeleteCommand.Execute(null);

        var notice = fixture.Notifications.Items.Single();
        Assert.AreEqual("The ITEM could not be deleted", notice.Title);
        Assert.IsTrue(notice.Detail.EndsWith("Your data is unchanged.", StringComparison.Ordinal), notice.Detail);
        Assert.IsFalse(notice.Detail.Contains("Exception", StringComparison.Ordinal), notice.Detail);
        Assert.AreEqual(before, fixture.StoreSnapshot());
        Assert.AreEqual(1, fixture.History.UndoCount, "a failed Delete keeps every history step");
        CollectionAssert.AreEqual(ExpectedFailedTitles, viewModel.Items.Select(card => card.Title).ToArray());
    }

    private static Item[] AbcWithScheduledC()
    {
        var a = Item.Create("A", "", Today);
        var b = Item.Create("B", "", Today);
        var c = Item.Create("C", "", Today);
        c.Status = ItemStatus.Scheduled;
        return [a, b, c];
    }

    [TestMethod, TestCategory("Unit")]
    public void ApplyDefaultOrderCommand_MovesTheExistingCards()
    {
        using var fixture = BacklogFixture.Create(Today);
        fixture.Seed(AbcWithScheduledC());
        var viewModel = fixture.NewPage();
        var cards = viewModel.Items.ToArray();

        viewModel.ApplyDefaultOrderCommand.Execute(null);

        CollectionAssert.AreEqual(ExpectedTitles, viewModel.Items.Select(card => card.Title).ToArray());
        CollectionAssert.AreEquivalent(cards, viewModel.Items.ToArray(), "the same card view models, moved and not rebuilt");
        Assert.AreEqual(1, fixture.History.UndoCount);
        Assert.AreEqual(0, fixture.Notifications.Items.Count);
    }

    [TestMethod, TestCategory("Unit")]
    public void DefaultOrderCommand_StaysEnabled_WhenAlreadySorted()
    {
        using var fixture = BacklogFixture.Create(Today);
        fixture.Seed("one", "two");
        var viewModel = fixture.NewPage();
        var before = fixture.StoreSnapshot();

        Assert.IsTrue(viewModel.ApplyDefaultOrderCommand.CanExecute(null));
        viewModel.ApplyDefaultOrderCommand.Execute(null);

        Assert.IsTrue(viewModel.ApplyDefaultOrderCommand.CanExecute(null), "the button stays enabled (D-21)");
        Assert.AreEqual(before, fixture.StoreSnapshot());
        Assert.AreEqual(0, fixture.History.UndoCount);
        Assert.AreEqual(0, fixture.Notifications.Items.Count);
    }

    [TestMethod, TestCategory("Unit")]
    public void FailedDefaultOrder_ShowsACalmNotice()
    {
        using var folder = new TempFolder();
        using (var store = StoreFile.OpenOrCreate(folder.Path, mayCreateFolder: false))
        {
            using var seed = BacklogFixture.Over(store.Database!, Today);
            seed.Seed(AbcWithScheduledC());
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

        viewModel.ApplyDefaultOrderCommand.Execute(null);

        var notice = fixture.Notifications.Items.Single();
        Assert.AreEqual("The order could not be changed", notice.Title);
        Assert.IsTrue(notice.Detail.EndsWith("Your data is unchanged.", StringComparison.Ordinal), notice.Detail);
        Assert.IsFalse(notice.Detail.Contains("Exception", StringComparison.Ordinal), notice.Detail);
        Assert.AreEqual(before, fixture.StoreSnapshot());
        Assert.AreEqual(0, fixture.History.UndoCount);
        CollectionAssert.AreEqual(ExpectedAbc, viewModel.Items.Select(card => card.Title).ToArray(), "the ordering is unchanged");
    }

    [TestMethod, TestCategory("Unit")]
    public void OpenItem_RequestsTheItemPage_AndChangesNothing()
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = fixture.Seed("one", "two", "three");
        var viewModel = fixture.NewPage();
        var opened = new List<Guid>();
        fixture.Navigator.ItemOpenRequested += (_, id) => opened.Add(id);
        var before = fixture.StoreSnapshot();
        var cards = viewModel.Items.ToArray();

        viewModel.Items[1].OpenCommand.Execute(null);
        viewModel.OpenItem(seeded[2].Id);

        CollectionAssert.AreEqual(new[] { seeded[1].Id, seeded[2].Id }, opened);
        Assert.AreEqual(before, fixture.StoreSnapshot(), "a navigation is not a modification");
        CollectionAssert.AreEqual(cards, viewModel.Items.ToArray(), "the order is as it was");
        Assert.AreEqual(0, fixture.History.UndoCount);
    }

    // D-30, Phase 2 review IN-06: a card click whose ITEM PAGE cannot be built (the ITEM vanished, a damaged record) gives one calm
    // notice; nothing escapes to the global handler and the BACKLOG stays the active page.
    [TestMethod, TestCategory("Unit")]
    public void OpenItem_FailingItemPage_ShowsOneNotice_AndTheBacklogStaysActive()
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = fixture.Seed("one", "two");
        var entries = new List<NavigationEntry>
        {
            new(ActionRegistry.DashboardShowBacklog, "Icon.Backlog", "Nav.Backlog", true, () => fixture.NewPage()),
        };
        var dashboard = new DashboardViewModel(
            entries,
            ActionRegistry.DashboardShowBacklog.Id,
            fixture.Notifications,
            fixture.Dialogs,
            fixture.Navigator,
            _ => throw new InvalidOperationException("The ITEM no longer exists."));
        var backlog = (BacklogPageViewModel)dashboard.ActivePage!;
        var before = fixture.StoreSnapshot();
        var cards = backlog.Items.ToArray();

        backlog.Items[0].OpenCommand.Execute(null);
        backlog.OpenItem(seeded[1].Id);

        Assert.AreSame(backlog, dashboard.ActivePage, "the BACKLOG stays active");
        Assert.IsTrue(dashboard.IsMenuVisible);
        Assert.IsTrue(entries[0].IsActive);
        Assert.AreEqual(2, fixture.Notifications.Items.Count, "one notice per failed open");
        var notice = fixture.Notifications.Items[0];
        Assert.AreEqual("The ITEM could not be opened", notice.Title);
        Assert.IsTrue(notice.Detail.StartsWith("The ITEM no longer exists.", StringComparison.Ordinal), notice.Detail);
        Assert.IsTrue(notice.Detail.EndsWith("Your data is unchanged.", StringComparison.Ordinal), notice.Detail);
        AssertPlainNotice(notice);
        Assert.AreEqual(before, fixture.StoreSnapshot());
        CollectionAssert.AreEqual(cards, backlog.Items.ToArray());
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

    // A page over `fixture`'s service and history but reading through `other`'s repository: once `other`'s database is
    // disposed the page can still write (through the fixture) but its list refresh throws.
    private static BacklogPageViewModel PageWithFailingReads(BacklogFixture fixture, BacklogFixture other) =>
        new(fixture.Service, other.Backlog, fixture.Dialogs, fixture.Navigator, fixture.SessionHistory, fixture.Notifications, fixture.TagService, fixture.FileStore);

    private static void AssertPlainNotice(Todo2026.App.Services.Notification notice)
    {
        foreach (var forbidden in new[] { "Exception", "   at " })
        {
            Assert.IsFalse(notice.Detail.Contains(forbidden, StringComparison.Ordinal), $"'{forbidden}' in: {notice.Detail}");
        }
    }

    [TestMethod, TestCategory("Unit")]
    public void FailingRefreshAfterACommittedUndo_ShowsTheRefreshNotice_NotUndoFailed()
    {
        using var fixture = BacklogFixture.Create(Today);
        using var other = BacklogFixture.Create(Today);
        var seeded = fixture.Seed("one", "two");
        fixture.Service.ToggleStatus(seeded[0].Id);
        _ = PageWithFailingReads(fixture, other);
        other.Database.Dispose();

        fixture.SessionHistory.UndoCommand.Execute(null);

        var notice = fixture.Notifications.Items.Single();
        Assert.AreEqual("The list could not be refreshed", notice.Title);
        Assert.IsTrue(notice.Detail.EndsWith("Reopen the page to reload it.", StringComparison.Ordinal), notice.Detail);
        Assert.IsFalse(notice.Detail.Contains("Your data is unchanged", StringComparison.Ordinal), notice.Detail);
        AssertPlainNotice(notice);
        Assert.AreEqual(0, fixture.History.UndoCount);
        Assert.AreEqual(1, fixture.History.RedoCount, "the committed step moved to the other stack");
        Assert.AreEqual(ItemStatus.Open, fixture.Items.FindById(seeded[0].Id)!.Status);
    }

    [TestMethod, TestCategory("Unit")]
    [DataRow("toggle", "The status could not be changed")]
    [DataRow("defaultOrder", "The order could not be changed")]
    [DataRow("move", "The ITEM could not be moved")]
    [DataRow("archive", "The ITEM could not be archived")]
    [DataRow("delete", "The ITEM could not be deleted")]
    [DataRow("create", "The ITEM could not be created")]
    public async Task FailedWriteWithAFailingRefresh_ShowsOnlyTheWriteNotice(string command, string expectedTitle)
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = fixture.Seed(AbcWithScheduledC());
        var page = fixture.NewPage();
        fixture.Database.Dispose();

        Task running = Task.CompletedTask;
        switch (command)
        {
            case "toggle":
                page.ToggleStatus(seeded[0].Id);
                break;
            case "defaultOrder":
                page.ApplyDefaultOrderCommand.Execute(null);
                break;
            case "move":
                page.MoveItemCommand.Execute(new MoveRequest(seeded[0].Id, 2));
                break;
            case "archive":
                running = page.ArchiveOrDeleteAsync(seeded[0].Id);
                ((ArchiveDeleteDialogViewModel)fixture.Dialogs.Current!).ArchiveCommand.Execute(null);
                break;
            case "delete":
                running = page.ArchiveOrDeleteAsync(seeded[0].Id);
                ((ArchiveDeleteDialogViewModel)fixture.Dialogs.Current!).DeleteCommand.Execute(null);
                break;
            case "create":
                running = page.NewItemCommand.ExecuteAsync(null);
                var dialog = (CaptureItemDialogViewModel)fixture.Dialogs.Current!;
                dialog.Title = "Will fail";
                dialog.CreateCommand.Execute(null);
                break;
            default:
                Assert.Fail("unknown command " + command);
                break;
        }

        await running;

        var notice = fixture.Notifications.Items.Single();
        Assert.AreEqual(expectedTitle, notice.Title);
        Assert.IsTrue(notice.Detail.EndsWith("Your data is unchanged.", StringComparison.Ordinal), notice.Detail);
        AssertPlainNotice(notice);
    }

    [TestMethod, TestCategory("Unit")]
    public void SuccessfulWriteWithAFailingRefresh_ShowsTheRefreshNotice()
    {
        using var fixture = BacklogFixture.Create(Today);
        using var other = BacklogFixture.Create(Today);
        var seeded = fixture.Seed("one", "two");
        var page = PageWithFailingReads(fixture, other);
        other.Database.Dispose();

        page.ToggleStatus(seeded[0].Id);

        Assert.AreEqual(ItemStatus.Scheduled, fixture.Items.FindById(seeded[0].Id)!.Status);
        var notice = fixture.Notifications.Items.Single();
        Assert.AreEqual("The list could not be refreshed", notice.Title);
        Assert.IsTrue(notice.Detail.EndsWith("Reopen the page to reload it.", StringComparison.Ordinal), notice.Detail);
        AssertPlainNotice(notice);
    }

    [TestMethod, TestCategory("Unit")]
    public async Task FailingItemPageAfterCreate_KeepsTheItemFirst_AndShowsOneNotice()
    {
        using var fixture = BacklogFixture.Create(Today);
        fixture.Seed("existing");
        var page = fixture.NewPage();
        fixture.Navigator.ItemOpenRequested += (_, _) => throw new InvalidOperationException("the page could not open");

        var running = page.NewItemCommand.ExecuteAsync(null);
        var dialog = (CaptureItemDialogViewModel)fixture.Dialogs.Current!;
        dialog.Title = "Pay rent";
        dialog.CreateCommand.Execute(null);
        await running;

        var notice = fixture.Notifications.Items.Single();
        Assert.AreEqual("The ITEM could not be opened", notice.Title);
        Assert.IsTrue(notice.Detail.EndsWith("The new ITEM is first on the BACKLOG.", StringComparison.Ordinal), notice.Detail);
        AssertPlainNotice(notice);
        Assert.AreEqual("Pay rent", fixture.Backlog.GetOrderedBacklog()[0].Title);
        Assert.AreEqual("Pay rent", page.Items[0].Title);
    }

    [TestMethod, TestCategory("Unit")]
    public void ConstructorFailure_LeavesNoSubscriberOnTheSessionHistory()
    {
        using var fixture = BacklogFixture.Create(Today);
        using var other = BacklogFixture.Create(Today);
        var seeded = fixture.Seed("one");
        other.Database.Dispose();

        Assert.ThrowsExactly<ObjectDisposedException>(() => PageWithFailingReads(fixture, other));
        fixture.Service.ToggleStatus(seeded[0].Id);
        fixture.SessionHistory.UndoCommand.Execute(null);

        Assert.AreEqual(0, fixture.Notifications.Items.Count, "no ghost page reacted to the Undo");
    }

    [TestMethod, TestCategory("Unit")]
    public void MoveItemCommand_MovesTheExistingCard()
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = fixture.Seed("one", "two", "three");
        var viewModel = fixture.NewPage();
        var cards = viewModel.Items.ToArray();

        viewModel.MoveItemCommand.Execute(new MoveRequest(seeded[0].Id, 2));

        CollectionAssert.AreEqual(ExpectedMovedTitles, viewModel.Items.Select(card => card.Title).ToArray());
        CollectionAssert.AreEquivalent(cards, viewModel.Items.ToArray(), "the same card view models, moved and not rebuilt");
        Assert.AreEqual(1, fixture.History.UndoCount);
        Assert.AreEqual(0, fixture.Notifications.Items.Count);
    }

    [TestMethod, TestCategory("Unit")]
    public void MoveItemCommand_OutOfRange_ShowsACalmNotice_AndChangesNothing()
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = fixture.Seed("one", "two");
        var viewModel = fixture.NewPage();
        var before = fixture.StoreSnapshot();

        viewModel.MoveItemCommand.Execute(new MoveRequest(seeded[0].Id, 5));

        var notice = fixture.Notifications.Items.Single();
        Assert.AreEqual("The ITEM could not be moved", notice.Title);
        Assert.IsTrue(notice.Detail.EndsWith("Your data is unchanged.", StringComparison.Ordinal), notice.Detail);
        Assert.AreEqual(before, fixture.StoreSnapshot());
        Assert.AreEqual(0, fixture.History.UndoCount);
    }
}
