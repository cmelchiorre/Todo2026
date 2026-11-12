using CommunityToolkit.Mvvm.ComponentModel;
using Todo2026.App.Services;
using Todo2026.App.ViewModels;
using Todo2026.Core.Actions;
using Todo2026.Core.Domain;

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
        var commands = ActionRegistry.All.Select(a => viewModel.CommandsByActionId[a.Id]).ToArray();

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
    private sealed class ItemPageRig
    {
        public ItemPageRig(bool backlogEnabled = true, bool archiveEnabled = true)
        {
            Navigator = new PageNavigator();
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
                new NotificationCenter(),
                new DialogHost(),
                Navigator,
                _ => new ItemPageViewModel(Item.Create("Pay rent", "Monthly", Today), Navigator));
        }

        public PageNavigator Navigator { get; }

        public List<NavigationEntry> Entries { get; }

        public DashboardViewModel Dashboard { get; }

        public int BacklogCreated { get; private set; }
    }

    [TestMethod, TestCategory("Unit")]
    public void ShowItemPage_HidesTheMenu_AndDisablesCtrlDigitCommands()
    {
        var rig = new ItemPageRig();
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
        var rig = new ItemPageRig(archiveEnabled: false);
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
        var rig = new ItemPageRig();
        var pageBefore = rig.Dashboard.ActivePage;

        rig.Dashboard.CloseItemPage();

        Assert.AreSame(pageBefore, rig.Dashboard.ActivePage);
        Assert.AreEqual(1, rig.BacklogCreated);
        Assert.IsTrue(rig.Dashboard.IsMenuVisible);
    }

    [TestMethod, TestCategory("Unit")]
    public void NavigatorRequests_OpenAndCloseTheItemPage()
    {
        var rig = new ItemPageRig();

        rig.Navigator.OpenItem(Guid.NewGuid());
        Assert.IsTrue(rig.Dashboard.IsItemPageOpen);

        rig.Navigator.CloseItem();
        Assert.IsFalse(rig.Dashboard.IsItemPageOpen);
        Assert.IsTrue(rig.Dashboard.IsMenuVisible);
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
