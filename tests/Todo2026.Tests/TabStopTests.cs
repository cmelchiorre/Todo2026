using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.Extensions.DependencyInjection;
using Todo2026.App.Services;
using Todo2026.App.ViewModels;
using Todo2026.App.ViewModels.Dialogs;
using Todo2026.App.Views;
using Todo2026.Core.Actions;
using Todo2026.Core.Backlog;
using Todo2026.Core.Domain;
using Todo2026.Core.Storage;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

// Keyboard focus of the main window (ui-ux-specs §1.7, §1.10, UI-07, BKLG-17): Tab visits only interactive controls, and no
// focusable element draws the Windows default dotted focus rectangle. The tests walk the real Tab order (MoveFocus(Next) runs
// the same KeyboardNavigation logic as the Tab key) and audit every element of the live visual tree, so a container that
// becomes a Tab stop, or a control that keeps the framework default focus visual, is found by what it is, not by XAML text.
[TestClass]
public sealed class TabStopTests
{
    private const int MaxTabSteps = 80;

    private static readonly string[] LinksNonStops =
        ["ItemPage.Links", "ItemPage.LinkScroller", "ItemPage.LinkRows", "ItemPage.Link.Icon", "ItemPage.Link.Caption", "ItemPage.Link.Grip"];

    // Each row has three Tab stops: the caption button (EditItem.OpenLink, plan 05-04), the pencil and the "x" (EditItem.RemoveLink,
    // plan 05-08). Under the list: "Add link" and "New document" (plan 05-12).
    private static readonly string[] LinksStopsWithTwoRows =
        [
            "ItemPage.Link.Open", "ItemPage.Link.Edit", "ItemPage.Link.Remove",
            "ItemPage.Link.Open", "ItemPage.Link.Edit", "ItemPage.Link.Remove",
            "ItemPage.AddLink", "ItemPage.NewDocument",
        ];

    // C-2, UI-07: the own Tab stops that follow a focused BACKLOG card, in visual order.
    private static readonly string[] BacklogCardOwnStops = ["Card.Toggle", "Card.ArchiveDelete"];

    [TestMethod, TestCategory("Wpf")]
    public void TabCycle_OnTheBacklogWithCards_VisitsOnlyInteractiveControls()
    {
        MainWindowHost.Run(window =>
        {
            CreateCards(window, "First", "Second", "Third");
            var start = WpfTestHost.Find<RadioButton>(window, "Nav.Backlog");

            var visited = WalkOneTabCycle(window, start);

            AssertOnlyInteractive(visited, "BACKLOG with three cards");

            // A cycle that never reached the page or the cards would prove nothing: the walk really covers them.
            var ids = visited.Select(AutomationProperties.GetAutomationId).ToList();
            Assert.AreEqual(3, ids.Count(id => id == "Card.Toggle"), $"every card's Status button is a Tab stop: {string.Join(", ", ids)}");
            Assert.AreEqual(3, ids.Count(id => id == "Card.ArchiveDelete"), $"every card's Archive/Delete button is a Tab stop: {string.Join(", ", ids)}");
            CollectionAssert.Contains(ids, "Backlog.NewItem");
            CollectionAssert.Contains(ids, "Backlog.DefaultOrder");

            // UI-07 ordering edge, C-2: the header controls and the filter area, then for each card in list order the card, its
            // Status button and its Archive/Delete button. The grip is never a Tab stop.
            CollectionAssert.DoesNotContain(ids, "Card.Grip", "the grip is not a Tab stop");
            var cards = visited.OfType<BacklogCardView>().ToList();
            Assert.AreEqual(3, cards.Count, $"each card is a Tab stop once: {string.Join(" > ", visited.Select(Describe))}");
            var backlog = (BacklogPageViewModel)((DashboardViewModel)window.DataContext).ActivePage!;
            var firstCard = visited.IndexOf(cards[0]);
            var pageControlsAfterTheCards = visited
                .Select((element, index) => (Id: AutomationProperties.GetAutomationId(element), Index: index))
                .Where(entry => entry.Index > firstCard && entry.Id.StartsWith("Backlog.", StringComparison.Ordinal) && entry.Id != "Backlog.Card")
                .ToList();
            Assert.AreEqual(0, pageControlsAfterTheCards.Count, $"header and filter controls come before the cards: {string.Join(" > ", visited.Select(Describe))}");
            for (var i = 0; i < cards.Count; i++)
            {
                Assert.AreSame(backlog.Items[i], cards[i].DataContext, $"card {i} in list order");
                var at = visited.IndexOf(cards[i]);
                var own = visited.Skip(at + 1).Take(2).Cast<FrameworkElement>().ToList();
                CollectionAssert.AreEqual(
                    BacklogCardOwnStops,
                    own.Select(element => AutomationProperties.GetAutomationId(element)).ToList(),
                    $"card {i} is followed by its Status button, then its Archive/Delete button");
                Assert.IsTrue(own.All(element => ReferenceEquals(element.DataContext, cards[i].DataContext)), $"the buttons after card {i} are that card's");
            }
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void TabCycle_OnTheArchiveAndSettingsPages_VisitsOnlyInteractiveControls()
    {
        MainWindowHost.Run(window =>
        {
            var dashboard = (DashboardViewModel)window.DataContext;
            foreach (var (action, pageId, entryId) in new[]
            {
                (ActionRegistry.DashboardShowArchive, "Page.Archive", "Nav.Archive"),
                (ActionRegistry.DashboardShowSetting, "Page.Settings", "Nav.Settings"),
            })
            {
                dashboard.CommandsByActionId[action.Id].Execute(null);
                WpfTestHost.DoEvents();
                Assert.IsTrue(WpfTestHost.Exists(window, pageId), $"{pageId} is shown");

                var visited = WalkOneTabCycle(window, WpfTestHost.Find<RadioButton>(window, entryId));

                AssertOnlyInteractive(visited, pageId);

                // UI-07 empty edge: no card on the page, so no card Tab stop; the cycle holds only the page controls.
                Assert.IsFalse(visited.Any(IsAdmittedCard), $"{pageId}: no card Tab stop without cards");
            }
        });
    }

    // UI-07, C-2 option a (USER 2026-11-27), D-08: on the ARCHIVE with two cards the Tab cycle visits each card, then its own
    // Reopen button, then the next card, in list order. The card is a Tab stop because it is the keyboard path to its open action.
    [TestMethod, TestCategory("Wpf")]
    public void TabCycle_OnTheArchiveWithCards_VisitsEachCardThenItsReopenButton_InListOrder()
    {
        MainWindowHost.Run((window, provider) =>
        {
            var today = DateOnly.FromDateTime(provider.GetRequiredService<TimeProvider>().GetLocalNow().DateTime);
            foreach (var (title, daysAgo) in new[] { ("Filed taxes", 1), ("Renewed passport", 2) })
            {
                var item = Item.Create(title, "", today.AddDays(-30));
                item.Status = ItemStatus.Archived;
                item.ArchivedDate = today.AddDays(-daysAgo);
                provider.GetRequiredService<ItemRepository>().Insert(item);
            }

            var dashboard = (DashboardViewModel)window.DataContext;
            dashboard.CommandsByActionId[ActionRegistry.DashboardShowArchive.Id].Execute(null);
            WpfTestHost.DoIdle();
            var archive = (ArchivePageViewModel)dashboard.ActivePage!;
            Assert.AreEqual(2, archive.Items.Count, "two cards on the ARCHIVE");

            var visited = WalkOneTabCycle(window, WpfTestHost.Find<RadioButton>(window, "Nav.Archive"));

            AssertOnlyInteractive(visited, "ARCHIVE with two cards");
            var cards = visited.OfType<ArchiveCardView>().ToList();
            Assert.AreEqual(2, cards.Count, $"each card is a Tab stop once: {string.Join(" > ", visited.Select(Describe))}");
            var previous = -1;
            for (var i = 0; i < cards.Count; i++)
            {
                Assert.AreSame(archive.Items[i], cards[i].DataContext, $"card {i} in list order");
                var at = visited.IndexOf(cards[i]);
                Assert.IsTrue(at > previous, "the cards come in list order");
                var next = visited.ElementAtOrDefault(at + 1) as FrameworkElement;
                Assert.AreEqual("Archive.Card.Reopen", next is null ? null : AutomationProperties.GetAutomationId(next), $"card {i} is followed by its own Reopen button");
                Assert.AreSame(cards[i].DataContext, next!.DataContext, $"the Reopen button after card {i} is that card's");
                previous = at + 1;
            }
        });
    }

    // ui-ux-specs 1.10, D-05: on an ITEM PAGE with two LINKs the Tab cycle visits the caption, the pencil and the "x" of each row and "Add link"; the Links
    // control, its scroll viewer, its rows and their icons are never Tab stops.
    [TestMethod, TestCategory("Wpf")]
    public void TabCycle_OnAnItemPageWithTwoLinks_VisitsOnlyInteractiveControls()
    {
        MainWindowHost.Run(window =>
        {
            var dashboard = (DashboardViewModel)window.DataContext;
            CreateItem(window, "Linked");
            WpfTestHost.DoIdle();
            var page = (ItemPageViewModel)dashboard.ActivePage!;
            AddTwoLinks(dashboard, page);

            var visited = WalkOneTabCycle(window, WpfTestHost.Find<Button>(window, "ItemPage.AddLink"));

            AssertOnlyInteractive(visited, "ITEM PAGE with two LINKs");
            var ids = visited.Select(AutomationProperties.GetAutomationId).ToList();
            Assert.AreEqual(2, ids.Count(id => id == "ItemPage.Link.Edit"), $"the pencil of each row is a Tab stop: {string.Join(", ", ids)}");
            Assert.AreEqual(2, ids.Count(id => id == "ItemPage.Link.Open"), $"the caption of each row is a Tab stop: {string.Join(", ", ids)}");
            Assert.AreEqual(2, ids.Count(id => id == "ItemPage.Link.Remove"), $"the x of each row is a Tab stop: {string.Join(", ", ids)}");
            foreach (var id in LinksNonStops)
            {
                CollectionAssert.DoesNotContain(ids, id, $"{id} is not a Tab stop");
            }

            var stops = TabStopsIn(WpfTestHost.Find<LinksView>(window, "ItemPage.Links"))
                .Select(stop => AutomationProperties.GetAutomationId(stop))
                .ToList();
            CollectionAssert.AreEquivalent(LinksStopsWithTwoRows, stops);
        });
    }

    // The controls a viewed ITEM PAGE keeps in place but disabled (D-10): none of them may be a Tab stop.
    private static readonly string[] ViewedPageNonStops =
    [
        "ItemPage.Priority", "ItemPage.Deadline", "ItemPage.Deadline.Clear", "ItemPage.Reminder", "ItemPage.Reminder.Refresh",
        "ItemPage.Reminder.Clear", "History.Undo", "History.Redo", "ItemPage.Save", "ItemPage.TagEntry", "ItemPage.RemoveTag",
        "ItemPage.Link.Edit", "ItemPage.Link.Remove", "ItemPage.AddLink", "ItemPage.NewDocument",
        "ItemPage.Contents.TextColor", "ItemPage.Contents.Background",
    ];

    // The fields of a viewed ITEM PAGE that stay focusable for reading and copying (D-10).
    private static readonly string[] ViewedPageReadableStops = ["ItemPage.Title", "ItemPage.Description", "ItemPage.Contents"];

    // UI-07, ui-ux-specs 1.10, D-10: on a viewed ITEM PAGE with every property, two TAGs and two LINKs the Tab cycle visits only
    // enabled interactive controls: Close, the read-only Title and Description, the Contents editor and the LINK captions.
    [TestMethod, TestCategory("Wpf")]
    public void TabCycle_OnAViewedItemPage_VisitsOnlyInteractiveControls()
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
            item.Tags = ["work", "gone"];
            item.Links = [new Link { Caption = "Docs", Target = @"C:\docs" }, new Link { Caption = "Web", Target = "https://example.com" }];
            provider.GetRequiredService<ItemRepository>().Insert(item);
            var dashboard = (DashboardViewModel)window.DataContext;
            dashboard.ShowItemPage(item.Id, ItemPageMode.Viewing);
            WpfTestHost.DoIdle();
            Assert.IsTrue(((ItemPageViewModel)dashboard.ActivePage!).IsReadOnly, "the page is open for viewing");

            var visited = WalkOneTabCycle(window, WpfTestHost.Find<Button>(window, "ItemPage.Close"));

            AssertOnlyInteractive(visited, "viewed ITEM PAGE");
            var disabled = visited.OfType<UIElement>().Where(element => !element.IsEnabled).Select(Describe).ToList();
            Assert.AreEqual(0, disabled.Count, $"disabled Tab stops: {string.Join(", ", disabled)}");
            var ids = visited.Select(AutomationProperties.GetAutomationId).ToList();
            foreach (var id in ViewedPageReadableStops)
            {
                CollectionAssert.Contains(ids, id, $"{id} is a Tab stop: {string.Join(", ", ids)}");
            }

            Assert.AreEqual(2, ids.Count(id => id == "ItemPage.Link.Open"), $"the caption of each LINK is a Tab stop: {string.Join(", ", ids)}");
            foreach (var id in ViewedPageNonStops)
            {
                CollectionAssert.DoesNotContain(ids, id, $"{id} is not a Tab stop on a viewed page");
            }
        });
    }

    private static readonly string[] EditablePageToolbarStops = ["ItemPage.Contents.TextColor", "ItemPage.Contents.Background", "ItemPage.Contents"];

    private static readonly string[] ShortcutToolbarButtons = ["Bold", "Italic", "Underline", "Link"];

    // D-29, UI-07, ui-ux-specs 1.11: on an editable ITEM PAGE the two Contents color buttons are the only toolbar Tab stops, placed
    // after the tag entry and before the editor; bold, italic, underline and link are never Tab stops.
    [TestMethod, TestCategory("Wpf")]
    public void TabCycle_OnAnEditableItemPage_VisitsTheTagEntry_TheTwoColorButtons_ThenTheContentsEditor()
    {
        MainWindowHost.Run(window =>
        {
            CreateItem(window, "Editable");
            WpfTestHost.DoIdle();

            var visited = WalkOneTabCycle(window, WpfTestHost.Find<TextBox>(window, "ItemPage.TagEntry"));

            AssertOnlyInteractive(visited, "editable ITEM PAGE");
            var ids = visited.Select(AutomationProperties.GetAutomationId).ToList();
            CollectionAssert.AreEqual(
                EditablePageToolbarStops,
                ids.Take(3).ToList(),
                $"after the tag entry: the two color buttons, then the editor: {string.Join(", ", ids)}");
            foreach (var id in ShortcutToolbarButtons)
            {
                CollectionAssert.DoesNotContain(ids, "ItemPage.Contents." + id, $"{id} is not a Tab stop");
            }
        });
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

    [TestMethod, TestCategory("Wpf")]
    public void NoFocusableElement_KeepsTheDefaultFocusVisual()
    {
        MainWindowHost.Run(window =>
        {
            var offenders = new List<string>();
            foreach (var (state, stops) in AuditEveryState(window))
            {
                foreach (var stop in stops.Where(HasTheDefaultFocusVisual))
                {
                    offenders.Add($"{state}: {Describe(stop)}");
                }
            }

            Assert.AreEqual(
                0,
                offenders.Count,
                "Tab stops that keep the framework default (dotted) focus visual:\n" + string.Join("\n", offenders.Distinct()));
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void EveryTabStop_StillShowsAnIndicator()
    {
        MainWindowHost.Run(window =>
        {
            var problems = new List<string>();
            foreach (var (state, stops) in AuditEveryState(window))
            {
                foreach (var stop in stops)
                {
                    // Exactly one indicator: the project focus-visual style OR the template's own focus trigger. None leaves the
                    // keyboard user blind; both draws two marks on one control.
                    var indicators = (stop.FocusVisualStyle is not null ? 1 : 0) + (TemplateShowsFocus(stop) ? 1 : 0);
                    if (indicators != 1)
                    {
                        problems.Add($"{state}: {Describe(stop)} has {indicators} focus indicators (focus-visual style {(stop.FocusVisualStyle is null ? "null" : "set")}, template trigger {TemplateShowsFocus(stop)})");
                    }
                }
            }

            Assert.AreEqual(
                0,
                problems.Count,
                "Tab stops without exactly one focus indicator:\n" + string.Join("\n", problems.Distinct()));
        });
    }

    // Creates ITEMs through the real Create flow (Ctrl+N command, Title, Enter) and returns to the BACKLOG with Esc.
    private static void CreateCards(MainWindow window, params string[] titles)
    {
        foreach (var title in titles)
        {
            CreateItem(window, title);
            WpfTestHost.PressKey(window, Key.Escape);
            Assert.IsTrue(WpfTestHost.Exists(window, "Page.Backlog"), $"back on the BACKLOG after creating '{title}'");
        }
    }

    // Leaves the window on the ITEM PAGE of the new ITEM.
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

    // Focuses the start element and presses Tab (MoveFocus Next) until focus is back on it; returns every element visited on the way.
    private static List<DependencyObject?> WalkOneTabCycle(MainWindow window, UIElement start)
    {
        start.Focus();
        WpfTestHost.DoEvents();
        Assert.AreSame(start, FocusManager.GetFocusedElement(window), "the cycle starts on the given element");

        var visited = new List<DependencyObject?>();
        for (var step = 0; step < MaxTabSteps; step++)
        {
            var focused = (UIElement)FocusManager.GetFocusedElement(window);
            focused.MoveFocus(new TraversalRequest(FocusNavigationDirection.Next));
            var now = FocusManager.GetFocusedElement(window) as DependencyObject;
            if (ReferenceEquals(now, start))
            {
                return visited;
            }

            visited.Add(now);
        }

        Assert.Fail($"Tab never came back to the start element within {MaxTabSteps} steps: {string.Join(" > ", visited.Select(Describe))}");
        return visited;
    }

    private static void AssertOnlyInteractive(IReadOnlyList<DependencyObject?> visited, string where)
    {
        var offenders = visited.Where(element => !IsInteractiveControl(element)).Select(Describe).ToList();
        Assert.AreEqual(
            0,
            offenders.Count,
            $"{where}: Tab stops that are not interactive controls: {string.Join(", ", offenders)}. Full order: {string.Join(" > ", visited.Select(Describe))}");
    }

    // Real interactive controls only; never a page, host, ScrollViewer, ItemsControl, panel or border. TextBoxBase covers the
    // text fields and the RichTextBox of the Contents editor (the first ITEM PAGE cycle walked, plan 05-15). The one admitted
    // non-control is a card that is the keyboard path to its open action (C-2 option a, USER 2026-11-27; ui-ux-specs 1.10 write-back).
    private static bool IsInteractiveControl(DependencyObject? element) =>
        element is Button or RadioButton or ToggleButton or CheckBox or TextBoxBase || IsAdmittedCard(element);

    // C-2: Enter on the focused card opens its ITEM (Backlog.OpenEditItem for editing, Archive.OpenItem for viewing).
    private static bool IsAdmittedCard(DependencyObject? element) => element is BacklogCardView or ArchiveCardView;

    // Every Tab stop of the live window in each state the USER can reach: BACKLOG with cards, the ITEM PAGE, the dialogs (capture,
    // Archive/Delete, confirmation, unsaved changes with a valid and a blank Title, Reminder editor), ARCHIVE and SETTINGS.
    private static List<(string State, List<FrameworkElement> Stops)> AuditEveryState(MainWindow window)
    {
        var dashboard = (DashboardViewModel)window.DataContext;
        var states = new List<(string, List<FrameworkElement>)>();

        CreateCards(window, "First", "Second");
        states.Add(("BACKLOG with cards", TabStopsIn(window)));

        CreateItem(window, "Third");
        states.Add(("ITEM PAGE", TabStopsIn(window)));

        // D-11: the page with a Deadline set (the "x" appears), and with the date selector open in its popup.
        WpfTestHost.DoIdle();
        var page = (ItemPageViewModel)dashboard.ActivePage!;

        // ITEM-04: a TAG on the page brings its "x", a Tab stop that is a real button.
        page.TagEntryText = "errands";
        page.CommitTagEntry();
        WpfTestHost.DoEvents();
        states.Add(("ITEM PAGE, TAG added", TabStopsIn(window)));

        // ITEM-11, D-05: two LINKs bring a pencil per row; the list, its scroll viewer and the icons are not Tab stops.
        AddTwoLinks(dashboard, page);
        states.Add(("ITEM PAGE, two LINKs", TabStopsIn(window)));

        page.SetDeadlineCommand.Execute(new DateOnly(2026, 11, 20));
        WpfTestHost.DoEvents();
        states.Add(("ITEM PAGE, Deadline set", TabStopsIn(window)));

        WpfTestHost.Click(WpfTestHost.Find<Button>(window, "ItemPage.Deadline"));
        WpfTestHost.DoIdle();
        states.Add(("DEADLINE selector open", TabStopsIn(window)));
        WpfTestHost.PressKey(Keyboard.FocusedElement, Key.Escape);
        WpfTestHost.DoIdle();

        WpfTestHost.Click(WpfTestHost.Find<Button>(window, "ItemPage.Priority"));
        WpfTestHost.DoIdle();
        states.Add(("PRIORITY popup open", TabStopsIn(window)));
        WpfTestHost.PressKey(Keyboard.FocusedElement, Key.Escape);
        WpfTestHost.DoIdle();

        // D-11: an expired recurring Reminder, set through the editor: the refresh icon and the Reminder "x" both appear.
        page.EditReminderCommand.Execute(null);
        var editor = (ReminderEditorDialogViewModel)dashboard.Dialogs.Current!;
        editor.SelectedDate = page.TodayDisplayDate.AddDays(-10);
        editor.IntervalText = "7";
        editor.ConfirmCommand.Execute(null);
        WpfTestHost.DoIdle();
        states.Add(("ITEM PAGE, Reminder expired and recurring", TabStopsIn(window)));

        // The page now has unsaved changes: Esc asks first, and Discard leaves for the BACKLOG.
        WpfTestHost.PressKey(window, Key.Escape);
        WpfTestHost.Click(WpfTestHost.Find<Button>(window, "UnsavedDialog.Discard"));
        WpfTestHost.DoIdle();
        Assert.IsTrue(WpfTestHost.Exists(window, "Page.Backlog"), "back on the BACKLOG after discarding");

        _ = dashboard.Dialogs.ShowAsync(new CaptureItemDialogViewModel());
        WpfTestHost.DoEvents();
        states.Add(("CAPTURE dialog", TabStopsIn(window)));
        dashboard.Dialogs.Current!.CancelCommand.Execute(null);
        WpfTestHost.DoIdle();

        _ = dashboard.Dialogs.ShowAsync(new ArchiveDeleteDialogViewModel("First"));
        WpfTestHost.DoEvents();
        states.Add(("ARCHIVE-DELETE dialog", TabStopsIn(window)));
        dashboard.Dialogs.Current!.CancelCommand.Execute(null);
        WpfTestHost.DoIdle();

        _ = dashboard.Dialogs.ShowAsync(new ConfirmationDialogViewModel("Undo?", "Undo it?", "Undo"));
        WpfTestHost.DoEvents();
        states.Add(("CONFIRMATION dialog", TabStopsIn(window)));
        dashboard.Dialogs.Current!.CancelCommand.Execute(null);
        WpfTestHost.DoIdle();

        _ = dashboard.Dialogs.ShowAsync(new UnsavedChangesDialogViewModel(true));
        WpfTestHost.DoEvents();
        states.Add(("UNSAVED-CHANGES dialog", TabStopsIn(window)));
        dashboard.Dialogs.Current!.CancelCommand.Execute(null);
        WpfTestHost.DoIdle();

        _ = dashboard.Dialogs.ShowAsync(new UnsavedChangesDialogViewModel(false));
        WpfTestHost.DoEvents();
        states.Add(("UNSAVED-CHANGES dialog, Title blank", TabStopsIn(window)));
        dashboard.Dialogs.Current!.CancelCommand.Execute(null);
        WpfTestHost.DoIdle();

        _ = dashboard.Dialogs.ShowAsync(new ReminderEditorDialogViewModel(new ReminderDraft(new DateOnly(2026, 11, 20), 7), new DateOnly(2026, 11, 15)));
        WpfTestHost.DoEvents();
        states.Add(("REMINDER dialog", TabStopsIn(window)));
        dashboard.Dialogs.Current!.CancelCommand.Execute(null);
        WpfTestHost.DoIdle();

        dashboard.CommandsByActionId[ActionRegistry.DashboardShowArchive.Id].Execute(null);
        WpfTestHost.DoEvents();
        states.Add(("ARCHIVE", TabStopsIn(window)));

        dashboard.CommandsByActionId[ActionRegistry.DashboardShowSetting.Id].Execute(null);
        WpfTestHost.DoEvents();
        states.Add(("SETTINGS", TabStopsIn(window)));

        Assert.IsTrue(states.All(state => state.Item2.Count > 0), "every audited state has Tab stops");

        // A dialog state that never rendered its view would still list the stops of the window behind it; the audit must
        // prove the dialog's own controls were in it.
        foreach (var (state, prefix) in new[] { ("UNSAVED-CHANGES dialog", "UnsavedDialog."), ("UNSAVED-CHANGES dialog, Title blank", "UnsavedDialog."), ("REMINDER dialog", "ReminderDialog.") })
        {
            var stops = states.Single(entry => entry.Item1 == state).Item2;
            Assert.IsTrue(
                stops.Any(stop => AutomationProperties.GetAutomationId(stop).StartsWith(prefix, StringComparison.Ordinal)),
                $"{state}: the dialog's own controls ('{prefix}*') are among the audited Tab stops");
        }

        // A popup state that never rendered the selector would list the stops of the page behind it; the audit must prove the
        // selector's own controls were in it.
        Assert.IsTrue(
            states.Single(entry => entry.Item1 == "DEADLINE selector open").Item2.Any(stop => stop is CalendarDayButton),
            "DEADLINE selector open: the calendar's day buttons are among the audited Tab stops");
        Assert.IsTrue(
            states.Single(entry => entry.Item1 == "PRIORITY popup open").Item2.Count(stop => AutomationProperties.GetAutomationId(stop).StartsWith("ItemPage.Priority.", StringComparison.Ordinal)) == 4,
            "PRIORITY popup open: the four choices are among the audited Tab stops");
        Assert.IsTrue(
            states.Single(entry => entry.Item1 == "ITEM PAGE, TAG added").Item2.Any(stop => AutomationProperties.GetAutomationId(stop) == "ItemPage.RemoveTag"),
            "ITEM PAGE, TAG added: the badge's x is among the audited Tab stops");
        Assert.IsTrue(
            states.Single(entry => entry.Item1 == "ITEM PAGE, Deadline set").Item2.Any(stop => AutomationProperties.GetAutomationId(stop) == "ItemPage.Deadline.Clear"),
            "ITEM PAGE, Deadline set: the small x is among the audited Tab stops");
        Assert.AreEqual(
            2,
            states.Single(entry => entry.Item1 == "ITEM PAGE, two LINKs").Item2.Count(stop => AutomationProperties.GetAutomationId(stop) == "ItemPage.Link.Edit"),
            "ITEM PAGE, two LINKs: the pencil of each row is among the audited Tab stops");
        Assert.AreEqual(
            2,
            states.Single(entry => entry.Item1 == "ITEM PAGE, two LINKs").Item2.Count(stop => AutomationProperties.GetAutomationId(stop) == "ItemPage.Link.Open"),
            "ITEM PAGE, two LINKs: the caption button of each row is among the audited Tab stops");
        var expiredReminderStops = states.Single(entry => entry.Item1 == "ITEM PAGE, Reminder expired and recurring").Item2
            .Select(stop => AutomationProperties.GetAutomationId(stop))
            .ToList();
        foreach (var id in new[] { "ItemPage.Reminder", "ItemPage.Reminder.Refresh", "ItemPage.Reminder.Clear" })
        {
            CollectionAssert.Contains(expiredReminderStops, id, $"ITEM PAGE, Reminder expired and recurring: {id} is among the audited Tab stops");
        }

        return states;
    }

    // Every visible element that can take keyboard focus by Tab.
    private static List<FrameworkElement> TabStopsIn(DependencyObject root)
    {
        var stops = new List<FrameworkElement>();
        Collect(root, stops);
        return stops;
    }

    private static void Collect(DependencyObject node, List<FrameworkElement> stops)
    {
        if (node is FrameworkElement { IsVisible: true, Focusable: true } element && KeyboardNavigation.GetIsTabStop(element))
        {
            stops.Add(element);
        }

        if (node is not Visual and not System.Windows.Media.Media3D.Visual3D)
        {
            return;
        }

        var count = VisualTreeHelper.GetChildrenCount(node);
        for (var i = 0; i < count; i++)
        {
            Collect(VisualTreeHelper.GetChild(node, i), stops);
        }

        // The content of an open Popup lives in its own window, not under the Popup in the visual tree (the rule of WpfTestHost).
        if (node is Popup { IsOpen: true, Child: { } popupContent })
        {
            Collect(popupContent, stops);
        }
    }

    // True when the element would draw the framework's own (dotted) focus rectangle on keyboard focus: its FocusVisualStyle
    // is set, and it is not one of the project's focus-visual styles. The framework default is not a single object: the
    // property default and the Windows theme styles of Button, RadioButton and the like each carry their own dotted style.
    private static bool HasTheDefaultFocusVisual(FrameworkElement element) =>
        element.FocusVisualStyle is { } style && !ProjectFocusVisualStyles.Value.Contains(style);

    // The styles the project names as its own focus visuals: keyed "Style.FocusVisual.*" anywhere in the application resources.
    private static readonly Lazy<HashSet<Style>> ProjectFocusVisualStyles = new(() =>
    {
        var found = new HashSet<Style>();
        CollectFocusVisualStyles(Application.Current.Resources, found);
        return found;
    });

    private static void CollectFocusVisualStyles(ResourceDictionary dictionary, HashSet<Style> found)
    {
        foreach (var merged in dictionary.MergedDictionaries)
        {
            CollectFocusVisualStyles(merged, found);
        }

        foreach (System.Collections.DictionaryEntry entry in dictionary)
        {
            if (entry is { Key: string key, Value: Style style } && key.StartsWith("Style.FocusVisual.", StringComparison.Ordinal))
            {
                found.Add(style);
            }
        }
    }

    // The control's own template reacts to keyboard focus (the Ring of the buttons, the accent border of the inputs).
    private static bool TemplateShowsFocus(FrameworkElement element) =>
        element is Control { Template: { } template }
        && template.Triggers.OfType<Trigger>().Any(trigger =>
            trigger.Property == UIElement.IsKeyboardFocusedProperty
            || trigger.Property == UIElement.IsFocusedProperty
            || trigger.Property == UIElement.IsKeyboardFocusWithinProperty);

    private static string Describe(DependencyObject? element)
    {
        if (element is null)
        {
            return "<nothing>";
        }

        var id = AutomationProperties.GetAutomationId(element);
        var focusVisual = element is FrameworkElement frameworkElement
            ? (frameworkElement.FocusVisualStyle is null ? "null" : HasTheDefaultFocusVisual(frameworkElement) ? "DEFAULT" : "project")
            : "n/a";
        return $"{element.GetType().Name}[id='{id}', focusVisual={focusVisual}]";
    }
}
