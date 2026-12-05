using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using CommunityToolkit.Mvvm.ComponentModel;
using Todo2026.App.Services;
using Todo2026.App.ViewModels;
using Todo2026.App.ViewModels.Dialogs;
using Todo2026.App.Views;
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

    // D-30, Phase 2 review WR-06. A BACKLOG entry and an ARCHIVE entry whose page factory throws (a failing store) and counts its
    // attempts.
    private sealed class FailingArchiveRig
    {
        public FailingArchiveRig()
        {
            Entries =
            [
                new(ActionRegistry.DashboardShowBacklog, "Icon.Backlog", "Nav.Backlog", true,
                    () => new TestPage(ActionRegistry.DashboardShowBacklog.Id)),
                new(ActionRegistry.DashboardShowArchive, "Icon.Backlog", "Nav.Archive", true, () =>
                {
                    ArchiveAttempts++;
                    throw new InvalidOperationException("The data file could not be read.");
                }),
            ];
            Dashboard = new DashboardViewModel(Entries, ActionRegistry.DashboardShowBacklog.Id, Notifications);
        }

        public NotificationCenter Notifications { get; } = new();

        public List<NavigationEntry> Entries { get; }

        public DashboardViewModel Dashboard { get; }

        public int ArchiveAttempts { get; private set; }

        public void AssertStillOnTheBacklog(ObservableObject? pageBefore)
        {
            Assert.IsTrue(Entries[0].IsActive, "the highlight goes back to the BACKLOG entry");
            Assert.IsFalse(Entries[1].IsActive, "the ARCHIVE entry is not highlighted");
            Assert.AreSame(pageBefore, Dashboard.ActivePage, "the active page is unchanged");
        }
    }

    private static void AssertPageNotOpenedNotice(Notification notice, string expectedEnding)
    {
        Assert.AreEqual("The page could not be opened", notice.Title);
        Assert.IsTrue(notice.Detail.Contains("The data file could not be read.", StringComparison.Ordinal), notice.Detail);
        Assert.IsTrue(notice.Detail.EndsWith(expectedEnding, StringComparison.Ordinal), notice.Detail);
        Assert.IsFalse(notice.Detail.Contains("Exception", StringComparison.Ordinal), notice.Detail);
    }

    [TestMethod, TestCategory("Unit")]
    public void MenuSelectionThroughIsActive_PageFactoryThrows_RestoresTheHighlight_AndShowsOneNotice()
    {
        var rig = new FailingArchiveRig();
        var pageBefore = rig.Dashboard.ActivePage;

        // The binding path: the RadioButton's TwoWay IsChecked binding sets IsActive before anything else runs.
        rig.Entries[1].IsActive = true;

        rig.AssertStillOnTheBacklog(pageBefore);
        AssertPageNotOpenedNotice(rig.Notifications.Items.Single(), "Your data is unchanged.");
        Assert.AreEqual(1, rig.ArchiveAttempts);

        // A second selection of the same entry tries again.
        rig.Entries[1].IsActive = true;

        Assert.AreEqual(2, rig.ArchiveAttempts, "the second selection tried the page again");
        rig.AssertStillOnTheBacklog(pageBefore);
        Assert.AreEqual(2, rig.Notifications.Items.Count, "one notice per failed attempt");
    }

    [TestMethod, TestCategory("Unit")]
    public void MenuCommand_PageFactoryThrows_ShowsOneNotice_AndChangesNothing()
    {
        var rig = new FailingArchiveRig();
        var pageBefore = rig.Dashboard.ActivePage;
        var command = rig.Dashboard.CommandsByActionId[ActionRegistry.DashboardShowArchive.Id];

        // Ctrl+2 runs the window command: the failure is a notice, not an exception for the global handler.
        command.Execute(null);

        rig.AssertStillOnTheBacklog(pageBefore);
        AssertPageNotOpenedNotice(rig.Notifications.Items.Single(), "Your data is unchanged.");
        Assert.IsTrue(command.CanExecute(null), "the entry can be tried again");

        command.Execute(null);
        Assert.AreEqual(2, rig.ArchiveAttempts);
    }

    [TestMethod, TestCategory("Wpf")]
    public void MenuSelectionInTheView_PageFactoryThrows_MovesTheHighlightBack_AndShowsOneNotice()
    {
        WpfTestHost.Run(() =>
        {
            var rig = new FailingArchiveRig();
            var pageBefore = rig.Dashboard.ActivePage;
            var window = WpfTestHost.Show(new DashboardView { DataContext = rig.Dashboard });
            try
            {
                var backlog = WpfTestHost.Find<RadioButton>(window, "Nav.Backlog");
                var archive = WpfTestHost.Find<RadioButton>(window, "Nav.Archive");

                SelectThroughUiAutomation(archive);

                Assert.IsTrue(backlog.IsChecked == true, "the BACKLOG entry is highlighted again");
                Assert.IsFalse(archive.IsChecked == true, "the ARCHIVE entry is not highlighted");
                rig.AssertStillOnTheBacklog(pageBefore);
                AssertPageNotOpenedNotice(rig.Notifications.Items.Single(), "Your data is unchanged.");

                SelectThroughUiAutomation(archive);

                Assert.AreEqual(2, rig.ArchiveAttempts, "a second click on the same entry tries again");
                Assert.IsTrue(backlog.IsChecked == true);
                Assert.IsFalse(archive.IsChecked == true);
            }
            finally
            {
                window.Close();
            }
        });
    }

    private static void SelectThroughUiAutomation(RadioButton button)
    {
        var peer = UIElementAutomationPeer.CreatePeerForElement(button);
        var select = (ISelectionItemProvider)peer.GetPattern(PatternInterface.SelectionItem);
        select.Select();
        WpfTestHost.DoEvents();
    }

    [TestMethod, TestCategory("Unit")]
    public void CloseItemPage_ReturnPageFactoryThrows_KeepsTheItemPageOpen_AndShowsOneNotice()
    {
        using var fixture = BacklogFixture.Create(Today);
        var failBacklog = false;
        var backlogPages = 0;
        var entries = new List<NavigationEntry>
        {
            new(ActionRegistry.DashboardShowBacklog, "Icon.Backlog", "Nav.Backlog", true, () =>
            {
                if (failBacklog)
                {
                    throw new InvalidOperationException("The data file could not be read.");
                }

                backlogPages++;
                return new TestPage(ActionRegistry.DashboardShowBacklog.Id);
            }),
            Entry(ActionRegistry.DashboardShowArchive),
        };
        var dashboard = new DashboardViewModel(
            entries,
            ActionRegistry.DashboardShowBacklog.Id,
            fixture.Notifications,
            fixture.Dialogs,
            fixture.Navigator,
            _ => fixture.NewItemPage(Item.Create("Pay rent", "Monthly", Today)));
        dashboard.ShowItemPage(Guid.NewGuid());
        var itemPage = (ItemPageViewModel)dashboard.ActivePage!;
        failBacklog = true;

        dashboard.CloseItemPage();

        Assert.AreSame(itemPage, dashboard.ActivePage, "the ITEM PAGE stays open");
        Assert.IsFalse(dashboard.IsMenuVisible, "the menu stays hidden");
        Assert.IsFalse(IsDisposed(itemPage), "the open ITEM PAGE is not disposed");
        AssertPageNotOpenedNotice(
            fixture.Notifications.Items.Single(), "The ITEM PAGE stays open; close it again to try once more.");

        // Closing again once the store answers returns to a fresh BACKLOG page and disposes the ITEM PAGE once.
        failBacklog = false;
        dashboard.CloseItemPage();

        Assert.IsTrue(dashboard.IsMenuVisible);
        Assert.AreEqual(2, backlogPages, "a fresh BACKLOG page was built");
        Assert.AreEqual(ActionRegistry.DashboardShowBacklog.Id, ((TestPage)dashboard.ActivePage!).ActionId);
        Assert.IsTrue(entries[0].IsActive);
        Assert.IsTrue(IsDisposed(itemPage), "the closed ITEM PAGE is disposed");
        Assert.AreEqual(1, fixture.Notifications.Items.Count, "no further notice");
    }

    private static bool IsDisposed(ItemPageViewModel page) =>
        (bool)typeof(ItemPageViewModel)
            .GetField("_disposed", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
            .GetValue(page)!;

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
            new PageNavigator(),
            null);
        var proxy = dashboard.CommandsByActionId.GetValueOrDefault("Backlog.CreateItem");
        Assert.IsNotNull(proxy, "the DASHBOARD provides a Backlog.CreateItem command");
        var changes = 0;
        proxy.CanExecuteChanged += (_, _) => changes++;

        Assert.IsTrue(proxy.CanExecute(null), "BACKLOG page, no dialog");

        var requests = 0;
        fixture.Navigator.NewItemRequested += (_, _) => requests++;
        proxy.Execute(null);
        Assert.AreEqual(1, requests, "the proxy runs the New item command");

        _ = fixture.Dialogs.ShowAsync(new ArchiveDeleteDialogViewModel("Stand-in"));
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

        var dialog = new ArchiveDeleteDialogViewModel("Stand-in");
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

        _ = fixture.Dialogs.ShowAsync(new ArchiveDeleteDialogViewModel("Stand-in"));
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

        _ = fixture.Dialogs.ShowAsync(new ArchiveDeleteDialogViewModel("Stand-in"));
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

    // D-04 and D-15: the window shortcuts are routers, no longer the session command objects themselves, because on the
    // ITEM PAGE they must reach the focused field's native undo or the page history. On the session pages they run the very
    // commands of the header buttons, so shortcut and button can never disagree.
    [TestMethod, TestCategory("Unit")]
    public void UndoAndRedo_OnSessionPages_RunTheSessionHistory()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed("Pay rent")[0];
        var dashboard = new PageRig(fixture).Dashboard;
        var undo = dashboard.CommandsByActionId["Undo"];
        var redo = dashboard.CommandsByActionId["Redo"];
        var session = fixture.SessionHistory;

        Assert.AreEqual(session.UndoCommand.CanExecute(null), undo.CanExecute(null), "empty history: Undo");
        Assert.AreEqual(session.RedoCommand.CanExecute(null), redo.CanExecute(null), "empty history: Redo");
        Assert.IsFalse(undo.CanExecute(null));

        fixture.Service.ToggleStatus(item.Id);

        Assert.AreEqual(session.UndoCommand.CanExecute(null), undo.CanExecute(null), "after a session step: Undo");
        Assert.AreEqual(session.RedoCommand.CanExecute(null), redo.CanExecute(null), "after a session step: Redo");
        Assert.IsTrue(undo.CanExecute(null));
        Assert.IsFalse(redo.CanExecute(null));

        undo.Execute(null);

        Assert.AreEqual(0, fixture.History.UndoCount, "the shortcut ran the session Undo");
        Assert.AreEqual(1, fixture.History.RedoCount);
        Assert.IsTrue(redo.CanExecute(null));
        Assert.IsFalse(undo.CanExecute(null));

        redo.Execute(null);

        Assert.AreEqual(1, fixture.History.UndoCount, "the shortcut ran the session Redo");
        Assert.AreEqual(0, fixture.History.RedoCount);
    }

    [TestMethod, TestCategory("Unit")]
    public void UndoAndRedo_OnTheItemPage_RunThePageHistory()
    {
        using var fixture = BacklogFixture.Create(Today);
        var items = fixture.Seed("Pay rent", "Call mum");
        fixture.Service.ToggleStatus(items[1].Id);
        var dashboard = new PageRig(fixture).Dashboard;
        var undo = dashboard.CommandsByActionId["Undo"];
        var redo = dashboard.CommandsByActionId["Redo"];
        dashboard.ShowItemPage(items[0].Id);
        var page = (ItemPageViewModel)dashboard.ActivePage!;
        page.BeginTextEdit(ItemTextField.Title);
        page.Title = "Pay the rent";
        page.EndTextEdit();
        Assert.IsTrue(undo.CanExecute(null));

        undo.Execute(null);

        Assert.AreEqual("Pay rent", page.Title, "the shortcut undid the page step");
        Assert.AreEqual(1, fixture.History.UndoCount, "the session history is untouched");
        Assert.AreEqual(0, fixture.History.RedoCount);

        redo.Execute(null);

        Assert.AreEqual("Pay the rent", page.Title, "the shortcut redid the page step");
        Assert.AreEqual(1, fixture.History.UndoCount);

        _ = fixture.Dialogs.ShowAsync(new ArchiveDeleteDialogViewModel("Stand-in"));
        Assert.IsFalse(undo.CanExecute(null), "nothing behind a dialog");
        Assert.IsFalse(redo.CanExecute(null));
        undo.Execute(null);
        Assert.AreEqual("Pay the rent", page.Title, "Execute behind a dialog changes nothing");
        fixture.Dialogs.Current!.CancelCommand.Execute(null);
    }

    [TestMethod, TestCategory("Unit")]
    public void UndoOnTheItemPage_WithATextFieldFocused_AsksForNativeUndo()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed("Pay rent")[0];
        var dashboard = new PageRig(fixture).Dashboard;
        var undo = dashboard.CommandsByActionId["Undo"];
        var redo = dashboard.CommandsByActionId["Redo"];
        dashboard.ShowItemPage(item.Id);
        var page = (ItemPageViewModel)dashboard.ActivePage!;
        var nativeUndos = 0;
        var nativeRedos = 0;
        page.NativeUndoRequested += (_, _) => nativeUndos++;
        page.NativeRedoRequested += (_, _) => nativeRedos++;

        page.BeginTextEdit(ItemTextField.Title);
        page.Title = "Pay the rent";
        Assert.IsTrue(undo.CanExecute(null), "enabled so that Ctrl+Shift+Z still reaches the native redo");
        Assert.IsTrue(redo.CanExecute(null));

        undo.Execute(null);
        Assert.AreEqual(1, nativeUndos, "the shortcut asked for the field's native undo");
        Assert.AreEqual(0, nativeRedos);
        Assert.AreEqual(0, page.PageUndoCount, "no page step was recorded or undone");
        Assert.AreEqual("Pay the rent", page.Title, "the view model changed nothing itself");

        redo.Execute(null);
        Assert.AreEqual(1, nativeRedos, "Redo asked for the field's native redo");
        Assert.AreEqual(0, page.PageRedoCount);

        page.EndTextEdit();
        undo.Execute(null);
        Assert.AreEqual(1, nativeUndos, "with no text field focused the page history answers");
        Assert.AreEqual("Pay rent", page.Title);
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
                new(ActionRegistry.DashboardShowArchive, "Icon.Archive", "Nav.Archive", true, () => fixture.NewArchivePage()),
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
                    fixture.SessionHistory,
                    fixture.Dialogs,
                    fixture.Notifications,
                    fixture.TagService)),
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

    // Settings.CreateNewTag and Backlog.CreateItem share Ctrl+N on different pages: the one window command routes to the page.
    [TestMethod, TestCategory("Unit")]
    public void CreateItemShortcut_RoutesToTheActivePage_AndNeverBehindADialog()
    {
        using var fixture = BacklogFixture.Create(Today);
        var rig = new PageRig(fixture);
        var createItem = rig.Dashboard.CommandsByActionId[ActionRegistry.BacklogCreateItem.Id];

        _ = fixture.Dialogs.ShowAsync(new ArchiveDeleteDialogViewModel("Stand-in"));
        Assert.IsFalse(createItem.CanExecute(null));
        fixture.Dialogs.Current!.CancelCommand.Execute(null);

        rig.Dashboard.Activate(rig.Entries[1]);
        Assert.IsFalse(createItem.CanExecute(null), "ARCHIVE PAGE: Ctrl+N does nothing");

        rig.Dashboard.Activate(rig.Entries[2]);
        Assert.IsTrue(createItem.CanExecute(null), "SETTINGS PAGE: the TAG dialog is available");
        createItem.Execute(null);
        Assert.IsInstanceOfType<TagEditorDialogViewModel>(fixture.Dialogs.Current, "SETTINGS PAGE: the TAG dialog");
        Assert.IsFalse(createItem.CanExecute(null));
        fixture.Dialogs.Current!.CancelCommand.Execute(null);
        Assert.IsTrue(createItem.CanExecute(null));
    }

    [TestMethod, TestCategory("Unit")]
    public void CreateItemShortcut_OnTheSettingsPage_DoesNothingWithoutAStore()
    {
        var notifications = new NotificationCenter();
        var dialogs = new DialogHost();
        var history = new SessionHistoryCommands(new ChangeHistory(), dialogs, notifications);
        var settings = new SettingsPageViewModel(
            new StartupResult
            {
                SettingsFilePath = "settings.json",
                StoredDataPath = "gone",
                DataPath = "gone",
                IsFirstRun = false,
                Status = StoreStatus.Unavailable,
                Notices = [],
            },
            history,
            dialogs,
            notifications);
        var entries = new List<NavigationEntry>
        {
            new(ActionRegistry.DashboardShowSetting, "Icon.Settings", "Nav.Settings", true, () => settings),
        };
        var dashboard = new DashboardViewModel(entries, ActionRegistry.DashboardShowSetting.Id, notifications, dialogs, new PageNavigator(), null, history);

        var createItem = dashboard.CommandsByActionId[ActionRegistry.BacklogCreateItem.Id];

        Assert.IsFalse(createItem.CanExecute(null));
        createItem.Execute(null);
        Assert.IsFalse(dialogs.IsOpen);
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

    // Open ITEM for Viewing (ARCH-02, D-09, Pitfall 8): one DASHBOARD with both ITEM PAGE factories. Each factory records the ids it
    // was asked for and returns a real page, so the test sees which factory a request reached.
    private sealed class ViewRig : IDisposable
    {
        public ViewRig(bool withViewFactory = true)
        {
            Fixture = BacklogFixture.Create(Today);
            Item = Fixture.Seed("Pay rent")[0];
            Entries =
            [
                Entry(ActionRegistry.DashboardShowBacklog),
                new(ActionRegistry.DashboardShowArchive, "Icon.Archive", "Nav.Archive", true, () =>
                {
                    ArchiveCreated++;
                    return new TestPage(ActionRegistry.DashboardShowArchive.Id);
                }),
                Entry(ActionRegistry.DashboardShowSetting),
            ];
            Dashboard = new DashboardViewModel(
                Entries,
                ActionRegistry.DashboardShowArchive.Id,
                Fixture.Notifications,
                Fixture.Dialogs,
                Fixture.Navigator,
                id =>
                {
                    Edited.Add(id);
                    return Fixture.NewItemPage(id);
                },
                new SessionHistoryCommands(new ChangeHistory(), Fixture.Dialogs, Fixture.Notifications),
                withViewFactory
                    ? id =>
                    {
                        Viewed.Add(id);
                        return Fixture.NewViewPage(id);
                    }
                    : null);
        }

        public BacklogFixture Fixture { get; }

        public Item Item { get; }

        public List<NavigationEntry> Entries { get; }

        public DashboardViewModel Dashboard { get; }

        public List<Guid> Edited { get; } = [];

        public List<Guid> Viewed { get; } = [];

        public int ArchiveCreated { get; private set; }

        public void Dispose() => Fixture.Dispose();
    }

    [TestMethod, TestCategory("Unit")]
    public void ViewItem_ReachesTheViewPageFactory_HidesTheMenu_AndCloseReturnsToAFreshArchive()
    {
        using var rig = new ViewRig();
        var archiveBefore = rig.Dashboard.ActivePage;

        rig.Fixture.Navigator.ViewItem(rig.Item.Id);

        CollectionAssert.AreEqual(new[] { rig.Item.Id }, rig.Viewed, "the view-page factory built the page");
        Assert.AreEqual(0, rig.Edited.Count, "the editable factory was not asked");
        var page = rig.Dashboard.ActivePage as ItemPageViewModel;
        Assert.IsNotNull(page);
        Assert.IsTrue(page.IsReadOnly);
        Assert.IsFalse(rig.Dashboard.IsMenuVisible, "the DASHBOARD menu is hidden");

        rig.Dashboard.CloseItemPage();

        Assert.IsTrue(rig.Dashboard.IsMenuVisible);
        Assert.AreEqual(2, rig.ArchiveCreated, "a fresh ARCHIVE page was built");
        Assert.AreNotSame(archiveBefore, rig.Dashboard.ActivePage);
        Assert.AreEqual(ActionRegistry.DashboardShowArchive.Id, ((TestPage)rig.Dashboard.ActivePage!).ActionId);
        Assert.IsTrue(rig.Entries[1].IsActive);
    }

    [TestMethod, TestCategory("Unit")]
    public void OpenItem_StillReachesTheEditableFactory_WhenAViewFactoryExists()
    {
        using var rig = new ViewRig();

        rig.Fixture.Navigator.OpenItem(rig.Item.Id);

        CollectionAssert.AreEqual(new[] { rig.Item.Id }, rig.Edited);
        Assert.AreEqual(0, rig.Viewed.Count);
        Assert.IsFalse(((ItemPageViewModel)rig.Dashboard.ActivePage!).IsReadOnly, "the BACKLOG path stays editable");
    }

    [TestMethod, TestCategory("Unit")]
    public void ShowItemPage_Viewing_WithoutAViewFactory_Throws_AndChangesNothing()
    {
        using var rig = new ViewRig(withViewFactory: false);
        var pageBefore = rig.Dashboard.ActivePage;

        Assert.ThrowsExactly<InvalidOperationException>(() => rig.Dashboard.ShowItemPage(rig.Item.Id, ItemPageMode.Viewing));

        Assert.AreEqual(0, rig.Edited.Count, "Viewing never falls back to the editable factory");
        Assert.IsTrue(rig.Dashboard.IsMenuVisible);
        Assert.AreSame(pageBefore, rig.Dashboard.ActivePage);
    }
}
