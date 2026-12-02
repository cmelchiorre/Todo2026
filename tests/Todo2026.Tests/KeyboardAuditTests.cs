using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.Extensions.DependencyInjection;
using Todo2026.App;
using Todo2026.App.Services;
using Todo2026.App.ViewModels;
using Todo2026.App.ViewModels.Dialogs;
using Todo2026.App.Views;
using Todo2026.Core.Actions;
using Todo2026.Core.Domain;
using Todo2026.Core.Settings;
using Todo2026.Core.Startup;
using Todo2026.Core.Storage;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

// D-29, UI-07, ROADMAP Phase 6 success criterion 5: every action of the registry has a recorded keyboard path (KeyboardAuditChecklist),
// and the paths are proven in real windows: each Tab-stop entry is reached by one Tab cycle of its page state, each shortcut entry is
// bound once in its scope through ActionKeyBindings, no cycle visits a disabled or non-interactive element, and every dialog opens
// with its specified focus, confirms with Enter where its rule says so and closes with Esc (the busy dialogs ignore it).
// The real-input run of the same checklist is the KeyboardAudit scenario of plan 06-25.
[TestClass]
public sealed class KeyboardAuditTests
{
    private static readonly string[] ViewingReadableFields = ["ItemPage.Title", "ItemPage.Description", "ItemPage.Contents"];

    private static readonly string[] TagNames = ["work", "errands"];

    private static readonly string[] RecoveryStops = ["Settings.DataPath", "Settings.Browse"];

    private static readonly string[] UnavailableNonStops = ["Nav.Backlog", "Nav.Archive", "Settings.NewTag", "Settings.EditTag", "Settings.DeleteTag"];

    [TestMethod, TestCategory("Unit")]
    public void EveryRegistryAction_HasExactlyOneAuditEntry()
    {
        var registryIds = ActionRegistry.All.Select(action => action.Id).ToList();
        var checklistIds = KeyboardAuditChecklist.Entries.Select(entry => entry.ActionId).ToList();

        var duplicated = checklistIds.GroupBy(id => id, StringComparer.Ordinal).Where(group => group.Count() > 1).Select(group => group.Key).ToList();
        Assert.AreEqual(0, duplicated.Count, "actions with two checklist entries: " + string.Join(", ", duplicated));
        var missing = registryIds.Except(checklistIds, StringComparer.Ordinal).ToList();
        Assert.AreEqual(0, missing.Count, "actions without a checklist entry: " + string.Join(", ", missing));
        var unknown = checklistIds.Except(registryIds, StringComparer.Ordinal).ToList();
        Assert.AreEqual(0, unknown.Count, "checklist entries of no registry action: " + string.Join(", ", unknown));
        Assert.IsTrue(registryIds.Count >= 59, "the registry holds the 59 actions of section 2");
    }

    [TestMethod, TestCategory("Unit")]
    public void EveryAuditEntry_IsCompleteForItsPath()
    {
        var byId = ActionRegistry.All.ToDictionary(action => action.Id, StringComparer.Ordinal);
        foreach (var entry in KeyboardAuditChecklist.Entries)
        {
            Assert.IsFalse(string.IsNullOrWhiteSpace(entry.PageOrDialog), $"{entry.ActionId}: no page or dialog");
            var action = byId[entry.ActionId];
            switch (entry.Path)
            {
                case AuditPath.TabStop:
                    Assert.IsFalse(string.IsNullOrWhiteSpace(entry.AutomationId), $"{entry.ActionId}: a Tab stop names its automation id");
                    break;
                case AuditPath.Shortcut:
                case AuditPath.DialogKey:
                    Assert.AreNotEqual(0, action.Shortcuts.Count, $"{entry.ActionId}: the registry has no shortcut");
                    CollectionAssert.AreEquivalent(
                        action.Shortcuts.ToArray(),
                        entry.Key!.Split(", ", StringSplitOptions.RemoveEmptyEntries),
                        $"{entry.ActionId}: the checklist key is the registry shortcut");
                    break;
                case AuditPath.NotPractical:
                    Assert.IsFalse(string.IsNullOrWhiteSpace(entry.Reason), $"{entry.ActionId}: a 'not practical' entry needs a reason");
                    break;
            }

            if (entry.Path != AuditPath.NotPractical)
            {
                Assert.IsNull(entry.Reason, $"{entry.ActionId}: only a 'not practical' entry has a reason");
            }
        }

        // The drag-only operations are the only ones without a keyboard path (USER decision requested in the SUMMARY).
        var notPractical = KeyboardAuditChecklist.Entries.Where(entry => entry.Path == AuditPath.NotPractical).Select(entry => entry.ActionId).ToList();
        CollectionAssert.AreEquivalent(
            new[] { ActionRegistry.BacklogMoveItem.Id, ActionRegistry.EditItemReorderTags.Id, ActionRegistry.EditItemMoveLink.Id },
            notPractical);

        // Window-level keys are exactly the registry's WindowLevel set, each once.
        var windowKeys = KeyboardAuditChecklist.Entries
            .Where(entry => entry.Path == AuditPath.Shortcut && entry.AutomationId is null)
            .Select(entry => entry.ActionId)
            .ToList();
        CollectionAssert.AreEquivalent(ActionRegistry.WindowLevel.Select(action => action.Id).ToArray(), windowKeys);
    }

    [TestMethod, TestCategory("Wpf")]
    public void WindowLevelShortcuts_AreBoundOnceInTheMainWindow()
    {
        MainWindowHost.Run(window =>
        {
            var dashboard = (DashboardViewModel)window.DataContext;
            foreach (var entry in KeyboardAuditChecklist.Entries.Where(entry => entry.Path == AuditPath.Shortcut && entry.AutomationId is null))
            {
                AssertWindowBound(window, dashboard, entry);
            }
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void Backlog_EveryChecklistStop_IsReachedByOneTabCycle_AndEveryKeyIsBound()
    {
        MainWindowHost.Run(window =>
        {
            CreateItem(window, "First");
            WpfTestHost.PressKey(window, Key.Escape);
            CreateItem(window, "Second");
            WpfTestHost.PressKey(window, Key.Escape);
            Assert.IsTrue(WpfTestHost.Exists(window, "Page.Backlog"), "back on the BACKLOG");

            AssertCycle(window, WpfTestHost.Find<RadioButton>(window, "Nav.Backlog"), KeyboardAuditChecklist.Backlog);
            AssertKeysBound(window, KeyboardAuditChecklist.Backlog);
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void ItemPage_EveryChecklistStop_IsReachedByOneTabCycle_AndEveryKeyIsBound()
    {
        MainWindowHost.Run(window =>
        {
            var dashboard = (DashboardViewModel)window.DataContext;
            CreateItem(window, "Editable");
            WpfTestHost.DoIdle();
            var page = (ItemPageViewModel)dashboard.ActivePage!;

            // One TAG, two LINKs, a Deadline and an expired recurring Reminder: every control of the page is present.
            page.TagEntryText = "errands";
            page.CommitTagEntry();
            WpfTestHost.DoEvents();
            AddTwoLinks(dashboard, page);
            page.SetDeadlineCommand.Execute(new DateOnly(2026, 11, 20));
            WpfTestHost.DoEvents();
            page.EditReminderCommand.Execute(null);
            var editor = (ReminderEditorDialogViewModel)dashboard.Dialogs.Current!;
            editor.SelectedDate = page.TodayDisplayDate.AddDays(-10);
            editor.IntervalText = "7";
            editor.ConfirmCommand.Execute(null);
            WpfTestHost.DoIdle();

            AssertCycle(window, WpfTestHost.Find<Button>(window, "ItemPage.Close"), KeyboardAuditChecklist.ItemPage);

            // The Esc of the tag entry is bound only while there is something to cancel (P4-02).
            page.TagEntryText = "x";
            WpfTestHost.DoEvents();
            AssertKeysBound(window, KeyboardAuditChecklist.ItemPage);
            page.TagEntryText = "";
            WpfTestHost.DoEvents();

            // The "Clear" of the open date selector lives in a popup: it is a Tab stop of that state.
            WpfTestHost.Click(WpfTestHost.Find<Button>(window, "ItemPage.Deadline"));
            WpfTestHost.DoIdle();
            var stops = TabCycle.Ids(TabCycle.StopsIn(window));
            foreach (var entry in KeyboardAuditChecklist.Entries.Where(entry => entry.PageOrDialog == KeyboardAuditChecklist.DeadlineSelector))
            {
                CollectionAssert.Contains(stops, entry.AutomationId, $"{entry.ActionId}: {entry.AutomationId} is a Tab stop of the open date selector");
            }

            WpfTestHost.PressKey(Keyboard.FocusedElement, Key.Escape);
            WpfTestHost.DoIdle();
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void ViewedItemPage_VisitsOnlyEnabledControls_AndTheViewingActionsAreReached()
    {
        MainWindowHost.Run((window, provider) =>
        {
            var today = DateOnly.FromDateTime(provider.GetRequiredService<TimeProvider>().GetLocalNow().DateTime);
            var item = Item.Create("Viewed", "About it", today.AddDays(-10));
            item.Status = ItemStatus.Archived;
            item.ArchivedDate = today.AddDays(-1);
            item.Priority = Priority.High;
            item.Deadline = today.AddDays(2);
            item.Reminder = new Reminder { Date = today.AddDays(-10), IntervalDays = 7 };
            item.Tags = ["work"];
            item.Links = [new Link { Caption = "Docs", Target = @"C:\docs" }, new Link { Caption = "Web", Target = "https://example.com" }];
            provider.GetRequiredService<Todo2026.Core.Storage.ItemRepository>().Insert(item);
            var dashboard = (DashboardViewModel)window.DataContext;
            dashboard.ShowItemPage(item.Id, ItemPageMode.Viewing);
            WpfTestHost.DoIdle();
            Assert.IsTrue(((ItemPageViewModel)dashboard.ActivePage!).IsReadOnly, "the page is open for viewing");

            var start = WpfTestHost.Find<Button>(window, "ItemPage.Close");
            var visited = TabCycle.Walk(window, start);

            TabCycle.AssertOnlyInteractive(visited, "viewed ITEM PAGE");
            AssertAllEnabled(visited, "viewed ITEM PAGE");
            var ids = TabCycle.Ids(visited);
            ids.Add(AutomationProperties.GetAutomationId(start));

            foreach (var id in ViewingReadableFields)
            {
                CollectionAssert.Contains(ids, id, $"{id} is a Tab stop of the viewed page");
            }

            var viewingEntries = KeyboardAuditChecklist.Entries
                .Where(entry => KeyboardAuditChecklist.ViewingPageActionIds.Contains(entry.ActionId))
                .ToList();
            Assert.AreEqual(KeyboardAuditChecklist.ViewingPageActionIds.Count, viewingEntries.Count);
            foreach (var entry in viewingEntries)
            {
                CollectionAssert.Contains(ids, entry.AutomationId, $"{entry.ActionId}: {entry.AutomationId} is reached on the viewed page");
            }

            // The editing actions are not Tab stops of a viewed page (D-10).
            foreach (var entry in KeyboardAuditChecklist.Entries.Where(entry =>
                         entry.PageOrDialog == KeyboardAuditChecklist.ItemPage
                         && entry.AutomationId is not null
                         && !KeyboardAuditChecklist.ViewingPageActionIds.Contains(entry.ActionId)
                         && !ViewingReadableFields.Contains(entry.AutomationId)))
            {
                CollectionAssert.DoesNotContain(ids, entry.AutomationId, $"{entry.ActionId}: {entry.AutomationId} is not a Tab stop of a viewed page");
            }
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void Archive_EveryChecklistStop_IsReachedByOneTabCycle_AndEveryKeyIsBound()
    {
        MainWindowHost.Run((window, provider) =>
        {
            var today = DateOnly.FromDateTime(provider.GetRequiredService<TimeProvider>().GetLocalNow().DateTime);
            foreach (var (title, daysAgo) in new[] { ("Filed taxes", 1), ("Renewed passport", 2) })
            {
                var item = Item.Create(title, "", today.AddDays(-30));
                item.Status = ItemStatus.Archived;
                item.ArchivedDate = today.AddDays(-daysAgo);
                provider.GetRequiredService<Todo2026.Core.Storage.ItemRepository>().Insert(item);
            }

            var dashboard = (DashboardViewModel)window.DataContext;
            dashboard.CommandsByActionId[ActionRegistry.DashboardShowArchive.Id].Execute(null);
            WpfTestHost.DoIdle();
            Assert.AreEqual(2, ((ArchivePageViewModel)dashboard.ActivePage!).Items.Count, "two cards on the ARCHIVE");

            AssertCycle(window, WpfTestHost.Find<RadioButton>(window, "Nav.Archive"), KeyboardAuditChecklist.Archive);
            AssertKeysBound(window, KeyboardAuditChecklist.Archive);
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void Settings_WithTheDataPathAvailable_EveryChecklistStop_IsReachedByOneTabCycle_AndEveryKeyIsBound()
    {
        MainWindowHost.Run(window =>
        {
            var dashboard = (DashboardViewModel)window.DataContext;
            dashboard.CommandsByActionId[ActionRegistry.DashboardShowSetting.Id].Execute(null);
            WpfTestHost.DoEvents();
            Assert.IsTrue(WpfTestHost.Exists(window, "Page.Settings"));
            foreach (var name in TagNames)
            {
                var page = (SettingsPageViewModel)dashboard.ActivePage!;
                _ = page.NewTagCommand.ExecuteAsync(null);
                var dialog = (TagEditorDialogViewModel)dashboard.Dialogs.Current!;
                dialog.Name = name;
                dialog.ConfirmCommand.Execute(null);
                WpfTestHost.DoIdle();
            }

            var visited = AssertCycle(window, WpfTestHost.Find<RadioButton>(window, "Nav.Settings"), KeyboardAuditChecklist.Settings);
            var ids = TabCycle.Ids(visited);
            Assert.AreEqual(2, ids.Count(id => id == "Settings.EditTag"), "the pencil of each TAG badge is a Tab stop");
            Assert.AreEqual(2, ids.Count(id => id == "Settings.DeleteTag"), "the cross of each TAG badge is a Tab stop");
            AssertKeysBound(window, KeyboardAuditChecklist.Settings);
        });
    }

    // D-24: with the Data Path unavailable the field and Change are the recovery path, so they stay reachable by Tab and Enter in
    // the field stays bound; the TAG list and the BACKLOG and ARCHIVE entries are absent or disabled and never visited.
    [TestMethod, TestCategory("Wpf")]
    public void Settings_WithTheDataPathUnavailable_TheRecoveryPathIsReachedByTab_AndEnterInTheFieldIsBound()
    {
        RunUnavailable(window =>
        {
            var dashboard = (DashboardViewModel)window.DataContext;
            Assert.IsTrue(WpfTestHost.Exists(window, "Page.Settings"), "the SETTINGS page is shown");
            Assert.IsTrue(((SettingsPageViewModel)dashboard.ActivePage!).IsDataPathUnavailable);

            var start = WpfTestHost.Find<RadioButton>(window, "Nav.Settings");
            var visited = TabCycle.Walk(window, start);

            TabCycle.AssertOnlyInteractive(visited, "SETTINGS, Data Path unavailable");
            AssertAllEnabled(visited, "SETTINGS, Data Path unavailable");
            var ids = TabCycle.Ids(visited);
            ids.Add(AutomationProperties.GetAutomationId(start));
            foreach (var id in RecoveryStops)
            {
                CollectionAssert.Contains(ids, id, $"{id} is reached: {string.Join(", ", ids)}");
            }

            foreach (var id in UnavailableNonStops)
            {
                CollectionAssert.DoesNotContain(ids, id, $"{id} is not a Tab stop while the Data Path is unavailable");
            }

            var change = KeyboardAuditChecklist.Entries.Single(entry => entry.ActionId == ActionRegistry.SettingsChangeDataPath.Id);
            AssertFieldBound(window, change);
        });
    }

    // Runs the shared Tab cycle from start and checks the page state: only interactive, enabled controls; every TabStop entry of
    // the page, and every field that binds a key of the page, is among the stops (start included).
    private static List<DependencyObject?> AssertCycle(Window window, UIElement start, string page)
    {
        var visited = TabCycle.Walk(window, start);

        TabCycle.AssertOnlyInteractive(visited, page);
        AssertAllEnabled(visited, page);
        var ids = TabCycle.Ids(visited);
        ids.Add(AutomationProperties.GetAutomationId((DependencyObject)start));

        var expected = KeyboardAuditChecklist.Entries
            .Where(entry => entry.PageOrDialog == page && entry.AutomationId is not null && entry.Path is AuditPath.TabStop or AuditPath.Shortcut)
            .ToList();
        Assert.IsTrue(expected.Count > 0, $"{page}: the checklist has stops for this page");
        foreach (var entry in expected)
        {
            CollectionAssert.Contains(
                ids,
                entry.AutomationId,
                $"{page}: {entry.ActionId} is not reached ({entry.AutomationId}). Cycle: {string.Join(" > ", visited.Select(TabCycle.Describe))}");
        }

        return visited;
    }

    // A Tab cycle never lands on a disabled or invisible element (it skips them); checked from what was visited.
    private static void AssertAllEnabled(IEnumerable<DependencyObject?> visited, string where)
    {
        var bad = visited.OfType<UIElement>().Where(element => !element.IsEnabled || !element.IsVisible).Select(TabCycle.Describe).ToList();
        Assert.AreEqual(0, bad.Count, $"{where}: disabled or hidden Tab stops: {string.Join(", ", bad)}");
    }

    private static void AssertKeysBound(Window window, string page)
    {
        var dashboard = (DashboardViewModel)window.DataContext;
        foreach (var entry in KeyboardAuditChecklist.Entries.Where(entry => entry.PageOrDialog == page && entry.Path == AuditPath.Shortcut))
        {
            if (entry.AutomationId is null)
            {
                AssertWindowBound(window, dashboard, entry);
            }
            else
            {
                AssertFieldBound(window, entry);
            }
        }
    }

    // A window-level key is one KeyBinding of the MainWindow per registry shortcut, running the command of the action.
    private static void AssertWindowBound(Window window, DashboardViewModel dashboard, AuditEntry entry)
    {
        Assert.IsTrue(ActionRegistry.WindowLevel.Any(action => action.Id == entry.ActionId), $"{entry.ActionId} is a window-level action");
        foreach (var gesture in Gestures(entry))
        {
            var bindings = Matching(window, gesture);
            Assert.AreEqual(1, bindings.Count, $"{entry.ActionId}: {entry.Key} is bound once in the MainWindow");
            Assert.AreSame(dashboard.CommandsByActionId[entry.ActionId], bindings[0].Command, $"{entry.ActionId}: the binding runs the command of the action");
        }
    }

    // A field key is bound once on the field or on the view that owns it (never on the window): the key works while the field has focus.
    private static void AssertFieldBound(Window window, AuditEntry entry)
    {
        var field = WpfTestHost.Find<DependencyObject>(window, entry.AutomationId!);
        foreach (var gesture in Gestures(entry))
        {
            var bound = false;
            for (var current = field; current is not null; current = ParentOf(current))
            {
                var bindings = Matching(current, gesture);
                if (bindings.Count == 0)
                {
                    continue;
                }

                Assert.AreNotSame(window, current, $"{entry.ActionId}: {entry.Key} is bound on the field's own scope, not on the window");
                Assert.AreEqual(1, bindings.Count, $"{entry.ActionId}: {entry.Key} is bound once in its scope");
                Assert.IsNotNull(bindings[0].Command, $"{entry.ActionId}: the binding has a command");
                bound = true;
                break;
            }

            Assert.IsTrue(bound, $"{entry.ActionId}: {entry.Key} is not bound on {entry.AutomationId} or the view that owns it");
        }
    }

    private static IEnumerable<KeyGesture> Gestures(AuditEntry entry) =>
        entry.Key!.Split(", ", StringSplitOptions.RemoveEmptyEntries).Select(ActionKeyBindings.ParseGesture);

    private static List<KeyBinding> Matching(DependencyObject element, KeyGesture gesture) =>
        element is UIElement ui
            ? ui.InputBindings.OfType<KeyBinding>().Where(binding => binding.Key == gesture.Key && binding.Modifiers == gesture.Modifiers).ToList()
            : [];

    private static DependencyObject? ParentOf(DependencyObject node) =>
        (node is Visual or System.Windows.Media.Media3D.Visual3D ? VisualTreeHelper.GetParent(node) : null)
        ?? LogicalTreeHelper.GetParent(node);

    // The ITEM PAGE of a new ITEM through the real Create flow (the Title and Enter of the capture dialog).
    private static void CreateItem(MainWindow window, string title)
    {
        var dashboard = (DashboardViewModel)window.DataContext;
        dashboard.CommandsByActionId[ActionRegistry.BacklogCreateItem.Id].Execute(null);
        WpfTestHost.DoEvents();

        var box = WpfTestHost.Find<TextBox>(window, "Capture.Title");
        box.Text = title;
        WpfTestHost.PressKey(box, Key.Enter);
        Assert.IsTrue(WpfTestHost.Exists(window, "Page.Item"), $"the ITEM PAGE of '{title}' is open");
    }

    // Two LINKs through the real "Add link" dialog of the page.
    private static void AddTwoLinks(DashboardViewModel dashboard, ItemPageViewModel page)
    {
        foreach (var (caption, target) in new[] { ("Docs", @"C:\docs"), ("Web", "https://example.com") })
        {
            page.AddLinkCommand.Execute(null);
            var dialog = (LinkDialogViewModel)dashboard.Dialogs.Current!;
            dialog.Caption = caption;
            dialog.Target = target;
            dialog.ConfirmCommand.Execute(null);
            WpfTestHost.DoIdle();
        }

        Assert.AreEqual(2, page.LinkRows.Count, "two LINKs on the page");
    }

    // The real composition over a Data Path that does not exist: SETTINGS is the active page and BACKLOG and ARCHIVE are disabled.
    private static void RunUnavailable(Action<MainWindow> body)
    {
        using var appData = new TempFolder();
        using var baseDirectory = new TempFolder();
        var locator = new SettingsLocator(appData.Path);
        Assert.AreEqual(SettingsWriteOutcome.Created, SettingsFile.CreateNew(locator.SettingsFilePath, baseDirectory.Combine("gone")).Outcome);
        var startup = new StartupCoordinator(locator, baseDirectory.Path).Run();
        Assert.AreEqual(StoreStatus.Unavailable, startup.Status);

        WpfTestHost.Run(() =>
        {
            using var provider = CompositionRoot.Build(startup);
            var window = provider.GetRequiredService<MainWindow>();
            window.Show();
            try
            {
                WpfTestHost.DoEvents();
                Foreground.Ensure(window, required: false);
                body(window);
            }
            finally
            {
                if (PresentationSource.FromVisual(window) is not null)
                {
                    window.Close();
                }
            }
        });
    }
}
