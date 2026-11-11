using CommunityToolkit.Mvvm.ComponentModel;
using Todo2026.App.Services;
using Todo2026.App.ViewModels;
using Todo2026.Core.Actions;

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
