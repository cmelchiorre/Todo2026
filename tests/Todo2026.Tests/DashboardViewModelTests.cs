using CommunityToolkit.Mvvm.ComponentModel;
using Todo2026.App.Services;
using Todo2026.App.ViewModels;
using Todo2026.App.ViewModels.Dialogs;
using Todo2026.Core.Actions;
using Todo2026.Core.Domain;
using Todo2026.Core.History;
using Todo2026.Core.Startup;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

[TestClass]
public sealed class DashboardViewModelTests
{
    private sealed class TestPage(string actionId) : ObservableObject
    {
        public string ActionId { get; } = actionId;
    }

    private static NavigationEntry Entry(ActionDefinition action, bool enabled = true) =>
        new(action, "Icon.Backlog", "Nav." + action.Id, enabled, () => new TestPage(action.Id));

    private static List<NavigationEntry> ThreeEntries() =>
    [
        Entry(ActionRegistry.DashboardShowBacklog),
        Entry(ActionRegistry.DashboardShowArchive),
        Entry(ActionRegistry.DashboardShowSetting),
    ];

    [TestMethod, TestCategory("Unit")]
    public void StartsOnInitialEntry_AndOnlyItIsActive()
    {
        var entries = ThreeEntries();
        var viewModel = new DashboardViewModel(entries, ActionRegistry.DashboardShowBacklog.Id);

        Assert.IsTrue(entries[0].IsActive);
        Assert.IsFalse(entries[1].IsActive);
        Assert.IsFalse(entries[2].IsActive);
        Assert.AreEqual(ActionRegistry.DashboardShowBacklog.Id, ((TestPage)viewModel.ActivePage!).ActionId);
    }

    [TestMethod, TestCategory("Unit")]
    public void ShowArchiveCommand_ActivatesArchiveOnly()
    {
        var entries = ThreeEntries();
        var viewModel = new DashboardViewModel(entries, ActionRegistry.DashboardShowBacklog.Id);

        viewModel.CommandsByActionId[ActionRegistry.DashboardShowArchive.Id].Execute(null);

        Assert.IsFalse(entries[0].IsActive);
        Assert.IsTrue(entries[1].IsActive);
        Assert.IsFalse(entries[2].IsActive);
        Assert.AreEqual(ActionRegistry.DashboardShowArchive.Id, ((TestPage)viewModel.ActivePage!).ActionId);
    }

    [TestMethod, TestCategory("Unit")]
    public void SelectingAnEntryThroughIsActive_NavigatesLikeAClick()
    {
        var entries = ThreeEntries();
        var viewModel = new DashboardViewModel(entries, ActionRegistry.DashboardShowBacklog.Id);

        entries[2].IsActive = true;

        Assert.IsFalse(entries[0].IsActive);
        Assert.IsTrue(entries[2].IsActive);
        Assert.AreEqual(ActionRegistry.DashboardShowSetting.Id, ((TestPage)viewModel.ActivePage!).ActionId);
    }

    [TestMethod, TestCategory("Unit")]
    public void ExactlyOneEntryIsActive_AfterMixedSequence()
    {
        var entries = ThreeEntries();
        var viewModel = new DashboardViewModel(entries, ActionRegistry.DashboardShowBacklog.Id);
        var random = new Random(20261110);
        var commands = ActionRegistry.Dashboard.Select(a => viewModel.CommandsByActionId[a.Id]).ToArray();

        for (var step = 0; step < 300; step++)
        {
            var index = random.Next(entries.Count);
            if (random.Next(2) == 0)
            {
                commands[index].Execute(null);
            }
            else
            {
                entries[index].IsActive = true;
            }

            Assert.AreEqual(1, entries.Count(e => e.IsActive), $"after step {step}");
            var active = entries.Single(e => e.IsActive);
            Assert.AreEqual(active.ActionId, ((TestPage)viewModel.ActivePage!).ActionId, $"page after step {step}");
        }
    }

    [TestMethod, TestCategory("Unit")]
    public void PageFactoryThrows_LeavesTheMenuAndThePageAsTheyWere()
    {
        var entries = new List<NavigationEntry>
        {
            Entry(ActionRegistry.DashboardShowBacklog),
            new(ActionRegistry.DashboardShowArchive, "Icon.Archive", "Nav.Archive", true, () => throw new InvalidOperationException("broken page")),
        };
        var viewModel = new DashboardViewModel(entries, ActionRegistry.DashboardShowBacklog.Id);

        Assert.ThrowsExactly<InvalidOperationException>(() => viewModel.Activate(entries[1]));

        Assert.IsTrue(entries[0].IsActive);
        Assert.IsFalse(entries[1].IsActive);
        Assert.AreEqual(ActionRegistry.DashboardShowBacklog.Id, ((TestPage)viewModel.ActivePage!).ActionId);
    }

    [TestMethod, TestCategory("Unit")]
    public void DismissNotificationCommand_RemovesTheNotification()
    {
        var notifications = new NotificationCenter();
        notifications.ShowError("Settings could not be read", "detail");
        var viewModel = new DashboardViewModel(ThreeEntries(), ActionRegistry.DashboardShowBacklog.Id, notifications);
        var notice = viewModel.Notifications.Single();

        viewModel.DismissNotificationCommand.Execute(notice);

        Assert.AreEqual(0, viewModel.Notifications.Count);
    }

    private static readonly DateOnly Today = new(2026, 11, 10);

    private static readonly ActionDefinition[] DashboardActions =
    [
        ActionRegistry.DashboardShowBacklog,
        ActionRegistry.DashboardShowArchive,
        ActionRegistry.DashboardShowSetting,
    ];

    private sealed class DisposablePage : ObservableObject, IDisposable
    {
        public bool IsDisposed { get; private set; }

        public void Dispose() => IsDisposed = true;
    }

    // Three entries whose page factories count their invocations, plus a DASHBOARD that can open ITEM PAGEs.
    private sealed class ItemPageRig : IDisposable
    {
        public ItemPageRig(bool backlogEnabled = true, bool archiveEnabled = true)
        {
            Fixture = BacklogFixture.Create(Today);
            Navigator = Fixture.Navigator;
            Entries =
            [
                new(ActionRegistry.DashboardShowBacklog, "Icon.Backlog", "Nav.Backlog", backlogEnabled, () =>
                {
                    BacklogCreated++;
                    return new TestPage(ActionRegistry.DashboardShowBacklog.Id);
                }),
                Entry(ActionRegistry.DashboardShowArchive, archiveEnabled),
                Entry(ActionRegistry.DashboardShowSetting),
            ];
            Dashboard = new DashboardViewModel(
                Entries,
                backlogEnabled ? ActionRegistry.DashboardShowBacklog.Id : ActionRegistry.DashboardShowSetting.Id,
                Fixture.Notifications,
                Fixture.Dialogs,
                Navigator,
                _ => Fixture.NewItemPage(Item.Create("Pay rent", "Monthly", Today)));
        }

        public BacklogFixture Fixture { get; }

        public PageNavigator Navigator { get; }

        public List<NavigationEntry> Entries { get; }

        public DashboardViewModel Dashboard { get; }

        public int BacklogCreated { get; private set; }

        public void Dispose() => Fixture.Dispose();
    }

    [TestMethod, TestCategory("Unit")]
    public void ShowItemPage_HidesTheMenu_AndDisablesCtrlDigitCommands()
    {
        using var rig = new ItemPageRig();
        Assert.IsTrue(rig.Dashboard.IsMenuVisible);

        rig.Dashboard.ShowItemPage(Guid.NewGuid());

        Assert.IsFalse(rig.Dashboard.IsMenuVisible);
        Assert.IsTrue(rig.Dashboard.IsItemPageOpen);
        Assert.IsInstanceOfType<ItemPageViewModel>(rig.Dashboard.ActivePage);
        foreach (var action in DashboardActions)
        {
            Assert.IsFalse(rig.Dashboard.CommandsByActionId[action.Id].CanExecute(null), action.Id);
        }
    }

    [TestMethod, TestCategory("Unit")]
    public void CloseItemPage_ReturnsToAFreshBacklogPage_WithTheMenuVisible_AndTheSameEntriesEnabled()
    {
        using var rig = new ItemPageRig(archiveEnabled: false);
        var enabledBefore = rig.Entries.Select(entry => entry.IsEnabled).ToArray();
        var backlogBefore = rig.Dashboard.ActivePage;
        Assert.AreEqual(1, rig.BacklogCreated);

        rig.Dashboard.ShowItemPage(Guid.NewGuid());
        rig.Dashboard.CloseItemPage();

        Assert.IsTrue(rig.Dashboard.IsMenuVisible);
        Assert.IsFalse(rig.Dashboard.IsItemPageOpen);
        Assert.AreEqual(2, rig.BacklogCreated, "a new page instance was built");
        Assert.IsInstanceOfType<TestPage>(rig.Dashboard.ActivePage);
        Assert.AreNotSame(backlogBefore, rig.Dashboard.ActivePage);
        Assert.AreEqual(ActionRegistry.DashboardShowBacklog.Id, ((TestPage)rig.Dashboard.ActivePage!).ActionId);
        Assert.IsTrue(rig.Entries[0].IsActive);
        Assert.AreEqual(1, rig.Entries.Count(entry => entry.IsActive));
        CollectionAssert.AreEqual(enabledBefore, rig.Entries.Select(entry => entry.IsEnabled).ToArray());
        Assert.IsTrue(rig.Dashboard.CommandsByActionId[ActionRegistry.DashboardShowSetting.Id].CanExecute(null));
        Assert.IsFalse(rig.Dashboard.CommandsByActionId[ActionRegistry.DashboardShowArchive.Id].CanExecute(null));
    }

    [TestMethod, TestCategory("Unit")]
    public void ShowItemPage_FactoryThrows_LeavesMenuAndPageUnchanged()
    {
        var entries = ThreeEntries();
        var viewModel = new DashboardViewModel(
            entries,
            ActionRegistry.DashboardShowBacklog.Id,
            new NotificationCenter(),
            new DialogHost(),
            new PageNavigator(),
            _ => throw new InvalidOperationException("The ITEM no longer exists."));
        var pageBefore = viewModel.ActivePage;

        Assert.ThrowsExactly<InvalidOperationException>(() => viewModel.ShowItemPage(Guid.NewGuid()));

        Assert.IsTrue(viewModel.IsMenuVisible);
        Assert.IsFalse(viewModel.IsItemPageOpen);
        Assert.AreSame(pageBefore, viewModel.ActivePage);
        Assert.IsTrue(viewModel.CommandsByActionId[ActionRegistry.DashboardShowArchive.Id].CanExecute(null));
    }

    [TestMethod, TestCategory("Unit")]
    public void ShowItemPage_WithoutAFactory_Throws_AndChangesNothing()
    {
        var viewModel = new DashboardViewModel(ThreeEntries(), ActionRegistry.DashboardShowBacklog.Id);
        var pageBefore = viewModel.ActivePage;

        Assert.ThrowsExactly<InvalidOperationException>(() => viewModel.ShowItemPage(Guid.NewGuid()));

        Assert.IsTrue(viewModel.IsMenuVisible);
        Assert.AreSame(pageBefore, viewModel.ActivePage);
    }

    [TestMethod, TestCategory("Unit")]
    public void CloseItemPage_WhenNoItemPageIsOpen_DoesNothing()
    {
        using var rig = new ItemPageRig();
        var pageBefore = rig.Dashboard.ActivePage;

        rig.Dashboard.CloseItemPage();

        Assert.AreSame(pageBefore, rig.Dashboard.ActivePage);
        Assert.AreEqual(1, rig.BacklogCreated);
        Assert.IsTrue(rig.Dashboard.IsMenuVisible);
    }

    [TestMethod, TestCategory("Unit")]
    public void CreateItemProxy_CanExecuteOnlyOnTheBacklogPage_WithNoDialogOpen()
    {
        using var fixture = BacklogFixture.Create(Today);
        var entries = new List<NavigationEntry>
        {
            new(ActionRegistry.DashboardShowBacklog, "Icon.Backlog", "Nav.Backlog", true, () => fixture.NewPage()),
            Entry(ActionRegistry.DashboardShowArchive),
        };
        var dashboard = new DashboardViewModel(
            entries,
            ActionRegistry.DashboardShowBacklog.Id,
            fixture.Notifications,
            fixture.Dialogs,
            fixture.Navigator,
            null);
        var proxy = dashboard.CommandsByActionId.GetValueOrDefault("Backlog.CreateItem");
        Assert.IsNotNull(proxy, "the DASHBOARD provides a Backlog.CreateItem command");
        var changes = 0;
        proxy.CanExecuteChanged += (_, _) => changes++;

        Assert.IsTrue(proxy.CanExecute(null), "BACKLOG page, no dialog");

        proxy.Execute(null);
        Assert.IsTrue(fixture.Dialogs.IsOpen, "the proxy runs the New item command");
        Assert.IsFalse(proxy.CanExecute(null), "a dialog is open");
        Assert.IsTrue(changes >= 1, "CanExecuteChanged is raised when the dialog opens");

        fixture.Dialogs.Current!.CancelCommand.Execute(null);
        Assert.IsTrue(proxy.CanExecute(null), "dialog closed again");

        dashboard.Activate(entries[1]);
        Assert.IsFalse(proxy.CanExecute(null), "ARCHIVE page");

        dashboard.Activate(entries[0]);
        Assert.IsTrue(proxy.CanExecute(null), "back on the BACKLOG page");
    }

    [TestMethod, TestCategory("Unit")]
    public void NavigationCommands_AreDisabled_WhileADialogIsOpen()
    {
        var dialogs = new DialogHost();
        var dashboard = new DashboardViewModel(ThreeEntries(), ActionRegistry.DashboardShowBacklog.Id, new NotificationCenter(), dialogs);
        var commands = DashboardActions.Select(a => dashboard.CommandsByActionId[a.Id]).ToArray();
        foreach (var command in commands)
        {
            Assert.IsTrue(command.CanExecute(null), "before");
        }

        var dialog = new CaptureItemDialogViewModel();
        var pending = dialogs.ShowAsync(dialog);
        foreach (var command in commands)
        {
            Assert.IsFalse(command.CanExecute(null), "dialog open");
        }

        dialog.CancelCommand.Execute(null);
        Assert.IsTrue(pending.IsCompleted);
        foreach (var command in commands)
        {
            Assert.IsTrue(command.CanExecute(null), "dialog closed");
        }
    }

    [TestMethod, TestCategory("Unit")]
    public void EditItemCloseProxy_CanExecuteOnlyOnTheItemPage()
    {
        using var rig = new ItemPageRig();
        var proxy = rig.Dashboard.CommandsByActionId.GetValueOrDefault("EditItem.Close");
        Assert.IsNotNull(proxy, "the DASHBOARD provides an EditItem.Close command");

        Assert.IsFalse(proxy.CanExecute(null), "BACKLOG page");

        rig.Dashboard.ShowItemPage(Guid.NewGuid());
        Assert.IsTrue(proxy.CanExecute(null), "ITEM PAGE");

        proxy.Execute(null);
        Assert.IsFalse(rig.Dashboard.IsItemPageOpen);
        Assert.IsFalse(proxy.CanExecute(null), "BACKLOG page again");
    }

    // A DASHBOARD over a real store, able to open the real ITEM PAGE (the Save proxy writes through ItemEditService).
    private static DashboardViewModel DashboardOverStore(BacklogFixture fixture) =>
        new(
            ThreeEntries(),
            ActionRegistry.DashboardShowBacklog.Id,
            fixture.Notifications,
            fixture.Dialogs,
            fixture.Navigator,
            id => fixture.NewItemPage(id));

    [TestMethod, TestCategory("Unit")]
    public void EditItemSaveProxy_SavesOnTheItemPage_NeverBehindADialogOrElsewhere()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed("Pay rent")[0];
        var dashboard = DashboardOverStore(fixture);
        var save = dashboard.CommandsByActionId.GetValueOrDefault("EditItem.Save");
        Assert.IsNotNull(save, "the DASHBOARD provides an EditItem.Save command");
        Assert.IsFalse(save.CanExecute(null), "off the ITEM PAGE");

        dashboard.ShowItemPage(item.Id);
        var page = (ItemPageViewModel)dashboard.ActivePage!;
        Assert.IsFalse(save.CanExecute(null), "unchanged draft");

        page.Title = "Pay the rent";
        Assert.IsTrue(save.CanExecute(null), "changed draft with a valid Title");

        _ = fixture.Dialogs.ShowAsync(new CaptureItemDialogViewModel());
        Assert.IsFalse(save.CanExecute(null), "a dialog is open");
        save.Execute(null);
        Assert.AreEqual("Pay rent", fixture.Items.FindById(item.Id)!.Title, "Execute behind a dialog writes nothing");

        fixture.Dialogs.Current!.CancelCommand.Execute(null);
        Assert.IsTrue(save.CanExecute(null), "dialog closed again");

        save.Execute(null);
        Assert.AreEqual("Pay the rent", fixture.Items.FindById(item.Id)!.Title);
        Assert.IsFalse(save.CanExecute(null), "saved: nothing left to save");
    }

    [TestMethod, TestCategory("Unit")]
    public void EditItemEditTitleProxy_RequestsTitleFocus()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed("Pay rent")[0];
        var dashboard = DashboardOverStore(fixture);
        var editTitle = dashboard.CommandsByActionId.GetValueOrDefault("EditItem.EditTitle");
        Assert.IsNotNull(editTitle, "the DASHBOARD provides an EditItem.EditTitle command");
        Assert.IsFalse(editTitle.CanExecute(null), "off the ITEM PAGE");

        dashboard.ShowItemPage(item.Id);
        var page = (ItemPageViewModel)dashboard.ActivePage!;
        var requests = 0;
        page.TitleFocusRequested += (_, _) => requests++;
        Assert.IsTrue(editTitle.CanExecute(null), "ITEM PAGE");

        editTitle.Execute(null);
        Assert.AreEqual(1, requests);

        _ = fixture.Dialogs.ShowAsync(new CaptureItemDialogViewModel());
        Assert.IsFalse(editTitle.CanExecute(null), "a dialog is open");
        editTitle.Execute(null);
        Assert.AreEqual(1, requests, "nothing behind a dialog");
    }

    [TestMethod, TestCategory("Unit")]
    public void NavigatorRequests_OpenAndCloseTheItemPage()
    {
        using var rig = new ItemPageRig();

        rig.Navigator.OpenItem(Guid.NewGuid());
        Assert.IsTrue(rig.Dashboard.IsItemPageOpen);

        rig.Navigator.CloseItem();
        Assert.IsFalse(rig.Dashboard.IsItemPageOpen);
        Assert.IsTrue(rig.Dashboard.IsMenuVisible);
    }

    [TestMethod, TestCategory("Unit")]
    public void UndoAndRedo_AreTheSessionHistoryCommandObjects()
    {
        using var rig = new ItemPageRig();

        Assert.AreSame(rig.Dashboard.SessionHistory.UndoCommand, rig.Dashboard.CommandsByActionId["Undo"]);
        Assert.AreSame(rig.Dashboard.SessionHistory.RedoCommand, rig.Dashboard.CommandsByActionId["Redo"]);
    }

    [TestMethod, TestCategory("Unit")]
    public void ShowItemPage_MakesTheSessionHistoryUnavailable_CloseRestoresIt()
    {
        using var rig = new ItemPageRig();
        Assert.IsTrue(rig.Dashboard.SessionHistory.IsAvailable);

        rig.Dashboard.ShowItemPage(Guid.NewGuid());
        Assert.IsFalse(rig.Dashboard.SessionHistory.IsAvailable);

        rig.Dashboard.CloseItemPage();
        Assert.IsTrue(rig.Dashboard.SessionHistory.IsAvailable);
    }

    // The pages of the real composition, as far as the DASHBOARD tells them apart.
    private sealed class PageRig
    {
        public PageRig(BacklogFixture fixture)
        {
            Navigator = fixture.Navigator;
            Entries =
            [
                new(ActionRegistry.DashboardShowBacklog, "Icon.Backlog", "Nav.Backlog", true, () => fixture.NewPage()),
                new(ActionRegistry.DashboardShowArchive, "Icon.Archive", "Nav.Archive", true, () => new ArchivePageViewModel(fixture.SessionHistory)),
                new(ActionRegistry.DashboardShowSetting, "Icon.Settings", "Nav.Settings", true, () => new SettingsPageViewModel(
                    new StartupResult
                    {
                        SettingsFilePath = "settings.json",
                        StoredDataPath = "data",
                        DataPath = "data",
                        IsFirstRun = false,
                        Status = StoreStatus.Ready,
                        Notices = [],
                    },
                    fixture.SessionHistory)),
            ];
            Dashboard = new DashboardViewModel(
                Entries,
                ActionRegistry.DashboardShowBacklog.Id,
                fixture.Notifications,
                fixture.Dialogs,
                fixture.Navigator,
                id => fixture.NewItemPage(id),
                fixture.SessionHistory);
        }

        public PageNavigator Navigator { get; }

        public List<NavigationEntry> Entries { get; }

        public DashboardViewModel Dashboard { get; }
    }

    [TestMethod, TestCategory("Unit")]
    public void SessionHistoryActivePage_FollowsTheActiveView()
    {
        using var fixture = BacklogFixture.Create(Today);
        fixture.Service.Create("Pay rent", "");
        var rig = new PageRig(fixture);
        var history = fixture.SessionHistory;
        Assert.AreEqual(SessionPage.Backlog, history.ActivePage, "the initial entry is the BACKLOG");

        rig.Dashboard.Activate(rig.Entries[1]);
        Assert.AreEqual(SessionPage.Archive, history.ActivePage);

        rig.Dashboard.Activate(rig.Entries[2]);
        Assert.AreEqual(SessionPage.Settings, history.ActivePage);
        Assert.AreEqual(1, fixture.History.UndoCount, "changing page never empties the history");
        Assert.AreEqual("Undo: Create 'Pay rent'", history.UndoToolTip);

        rig.Dashboard.Activate(rig.Entries[0]);
        Assert.AreEqual(SessionPage.Backlog, history.ActivePage);
        Assert.AreEqual("Undo: Create 'Pay rent'", history.UndoToolTip, "the same next step on every page");

        rig.Dashboard.ShowItemPage(fixture.Items.GetAll()[0].Id);
        Assert.IsNull(history.ActivePage, "no page while the ITEM PAGE is active");
        Assert.IsFalse(history.IsAvailable);

        rig.Dashboard.CloseItemPage();
        Assert.AreEqual(SessionPage.Backlog, history.ActivePage, "the ITEM PAGE returns to the page it came from");
        Assert.AreEqual(1, fixture.History.UndoCount);
        Assert.AreEqual("Undo: Create 'Pay rent'", history.UndoToolTip);
    }

    [TestMethod, TestCategory("Unit")]
    public void ReplacedDisposablePage_IsDisposed()
    {
        var pages = new List<DisposablePage>();
        var entries = new List<NavigationEntry>
        {
            new(ActionRegistry.DashboardShowBacklog, "Icon.Backlog", "Nav.Backlog", true, () =>
            {
                var page = new DisposablePage();
                pages.Add(page);
                return page;
            }),
            Entry(ActionRegistry.DashboardShowArchive),
        };
        var viewModel = new DashboardViewModel(entries, ActionRegistry.DashboardShowBacklog.Id);
        var first = pages.Single();
        Assert.IsFalse(first.IsDisposed);

        viewModel.Activate(entries[1]);

        Assert.IsTrue(first.IsDisposed, "navigating away disposes the replaced page");

        viewModel.Activate(entries[0]);
        var second = pages[1];
        Assert.IsFalse(second.IsDisposed);
    }

    [TestMethod, TestCategory("Unit")]
    public void DisabledEntry_CommandCannotExecute_AndActivateIsIgnored()
    {
        var entries = new List<NavigationEntry>
        {
            Entry(ActionRegistry.DashboardShowBacklog, enabled: false),
            Entry(ActionRegistry.DashboardShowSetting),
        };
        var viewModel = new DashboardViewModel(entries, ActionRegistry.DashboardShowSetting.Id);
        var backlogCommand = viewModel.CommandsByActionId[ActionRegistry.DashboardShowBacklog.Id];

        Assert.IsFalse(backlogCommand.CanExecute(null));
        viewModel.Activate(entries[0]);

        Assert.IsFalse(entries[0].IsActive);
        Assert.IsTrue(entries[1].IsActive);
        Assert.AreEqual(ActionRegistry.DashboardShowSetting.Id, ((TestPage)viewModel.ActivePage!).ActionId);
    }
}
