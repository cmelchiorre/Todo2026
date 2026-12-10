using System.ComponentModel;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using LiteDB;
using Microsoft.Extensions.DependencyInjection;
using Todo2026.App.Services;
using Todo2026.App.ViewModels;
using Todo2026.App.Views;
using Todo2026.Core.Actions;
using Todo2026.Core.Archive;
using Todo2026.Core.Backlog;
using Todo2026.Core.Domain;
using Todo2026.Core.History;
using Todo2026.Core.Storage;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

// Open ITEM for Viewing (ARCH-02, D-09..D-12): the ITEM PAGE in Viewing mode, opened from an archive card, in the real window
// and the real composition; and the page-level rules of the mode on the page view model.
[TestClass]
public sealed class ItemPageViewingTests
{
    private static readonly DateOnly Today = new(2026, 11, 30);

    // Creates ITEMs through the real service and archives them; returns them in creation order.
    private static List<Item> CreateArchived(IServiceProvider provider, params string[] titles)
    {
        var backlog = provider.GetRequiredService<BacklogService>();
        var created = new List<Item>();
        foreach (var title in titles)
        {
            var item = backlog.Create(title, "About " + title);
            backlog.Archive(item.Id);
            created.Add(provider.GetRequiredService<ItemRepository>().FindById(item.Id)!);
        }

        return created;
    }

    // Ctrl+2 (Dashboard.ShowArchive) through the window-level command the key binding runs.
    private static ArchivePageViewModel ShowArchive(Window window)
    {
        var dashboard = (DashboardViewModel)window.DataContext;
        dashboard.CommandsByActionId[ActionRegistry.DashboardShowArchive.Id].Execute(null);
        WpfTestHost.DoEvents();
        Assert.IsTrue(WpfTestHost.Exists(window, "Page.Archive"));
        return (ArchivePageViewModel)dashboard.ActivePage!;
    }

    private static ArchiveCardView CardOf(Window window, Guid id) =>
        Descendants<ArchiveCardView>(window).Single(card => ((ArchiveCardViewModel)card.DataContext).Id == id);

    // Raises the mouse-down of a double-click on the element, as the pointer does (the BACKLOG card tests do the same).
    private static void DoubleClick(IInputElement target)
    {
        var args = new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left)
        {
            RoutedEvent = Mouse.MouseDownEvent,
            Source = target,
        };
        typeof(MouseButtonEventArgs).GetProperty(nameof(MouseButtonEventArgs.ClickCount))!.SetValue(args, 2);
        target.RaiseEvent(args);
        WpfTestHost.DoEvents();
    }

    private static string StoreSnapshot(IServiceProvider provider)
    {
        var database = provider.GetRequiredService<LiteDatabase>();
        return StoreHelpers.Snapshot(database, StoreCollections.Items) + "\n--\n"
            + StoreHelpers.Snapshot(database, StoreCollections.BacklogOrder) + "\n--\n"
            + StoreHelpers.Snapshot(database, StoreCollections.Tags);
    }

    // Tracer (ARCH-02, D-09, D-12): archive an ITEM, Ctrl+2, double-click its card: the ITEM PAGE opens for viewing with the menu
    // hidden; Esc returns to a NEW ARCHIVE PAGE without any dialog, and nothing was written (the ITEM keeps its Status and dates,
    // the session history is unchanged).
    [TestMethod, TestCategory("Wpf")]
    public void Tracer_DoubleClickAnArchiveCard_OpensItForViewing_EscReturnsToAFreshArchive_WithoutADialog()
    {
        MainWindowHost.Run((window, provider) =>
        {
            var item = CreateArchived(provider, "Pay rent")[0];
            var dashboard = (DashboardViewModel)window.DataContext;
            var history = provider.GetRequiredService<ChangeHistory>();
            var undoSteps = history.UndoCount;
            var dialogsOpened = 0;
            PropertyChangedEventHandler onDialogs = (_, args) =>
            {
                if (args.PropertyName == nameof(DialogHost.IsOpen) && dashboard.Dialogs.IsOpen)
                {
                    dialogsOpened++;
                }
            };
            dashboard.Dialogs.PropertyChanged += onDialogs;
            var archiveBefore = ShowArchive(window);
            var storeBefore = StoreSnapshot(provider);

            DoubleClick((Border)CardOf(window, item.Id).FindName("CardRoot"));

            var page = dashboard.ActivePage as ItemPageViewModel;
            Assert.IsNotNull(page, "the ITEM PAGE is open");
            Assert.IsTrue(page.IsReadOnly, "in Viewing mode");
            Assert.AreEqual(item.Id, page.Id);
            Assert.IsFalse(dashboard.IsMenuVisible, "the DASHBOARD menu is hidden");
            Assert.IsTrue(WpfTestHost.Exists(window, "Page.Item"));

            WpfTestHost.PressKey(window, Key.Escape);
            WpfTestHost.DoIdle();

            Assert.IsInstanceOfType<ArchivePageViewModel>(dashboard.ActivePage, "Esc returns to the ARCHIVE PAGE");
            Assert.AreNotSame(archiveBefore, dashboard.ActivePage, "a fresh ARCHIVE PAGE");
            Assert.IsTrue(dashboard.IsMenuVisible);
            Assert.AreEqual(0, dialogsOpened, "Close asked nothing");
            dashboard.Dialogs.PropertyChanged -= onDialogs;

            var stored = provider.GetRequiredService<ItemRepository>().FindById(item.Id)!;
            Assert.AreEqual(ItemStatus.Archived, stored.Status);
            Assert.AreEqual(item.ArchivedDate, stored.ArchivedDate);
            Assert.AreEqual(item.LastModifiedDate, stored.LastModifiedDate);
            Assert.AreEqual(storeBefore, StoreSnapshot(provider), "viewing writes nothing");
            Assert.AreEqual(undoSteps, history.UndoCount, "the session history is unchanged");
        });
    }

    // ARCH-02 adjacency edge: a double-click on one card opens exactly that ITEM, never a neighbouring card.
    [TestMethod, TestCategory("Wpf")]
    public void DoubleClickOnOneCard_OpensExactlyThatItem()
    {
        MainWindowHost.Run((window, provider) =>
        {
            var items = CreateArchived(provider, "First", "Second", "Third");
            var dashboard = (DashboardViewModel)window.DataContext;
            ShowArchive(window);

            foreach (var item in items)
            {
                DoubleClick(WpfTestHost.Find<TextBlock>(CardOf(window, item.Id), "Archive.Card.Title"));
                Assert.AreEqual(item.Id, ((ItemPageViewModel)dashboard.ActivePage!).Id, item.Title);

                WpfTestHost.PressKey(window, Key.Escape);
                WpfTestHost.DoIdle();
                Assert.IsInstanceOfType<ArchivePageViewModel>(dashboard.ActivePage);
            }
        });
    }

    // ARCH-02 ordering edge (D-12): after Close the ARCHIVE shows the full list in ARCHIVE order, unchanged by the viewing.
    [TestMethod, TestCategory("Wpf")]
    public void AfterClose_TheArchiveShowsTheFullListInArchiveOrder()
    {
        MainWindowHost.Run((window, provider) =>
        {
            var items = CreateArchived(provider, "First", "Second", "Third");
            var dashboard = (DashboardViewModel)window.DataContext;
            var before = ShowArchive(window).Items.Select(card => card.Id).ToArray();

            DoubleClick((Border)CardOf(window, items[1].Id).FindName("CardRoot"));
            Assert.IsInstanceOfType<ItemPageViewModel>(dashboard.ActivePage);
            WpfTestHost.PressKey(window, Key.Escape);
            WpfTestHost.DoIdle();

            var archive = (ArchivePageViewModel)dashboard.ActivePage!;
            var expected = provider.GetRequiredService<ArchiveService>().GetArchive().Select(item => item.Id).ToArray();
            CollectionAssert.AreEqual(expected, archive.Items.Select(card => card.Id).ToArray(), "ARCHIVE order");
            CollectionAssert.AreEqual(before, archive.Items.Select(card => card.Id).ToArray(), "the list is unchanged by the viewing");
        });
    }

    // IN-06 pattern on the new path: an ITEM that vanished after the list was read cannot be opened. One calm notice, the
    // ARCHIVE PAGE stays active and the menu visible.
    [TestMethod, TestCategory("Wpf")]
    public void ViewFactoryFailure_ShowsTheNotice_AndLeavesTheArchiveActive()
    {
        MainWindowHost.Run((window, provider) =>
        {
            var item = CreateArchived(provider, "Pay rent")[0];
            var dashboard = (DashboardViewModel)window.DataContext;
            var archive = ShowArchive(window);
            provider.GetRequiredService<ItemRepository>().Delete(item.Id);

            DoubleClick((Border)CardOf(window, item.Id).FindName("CardRoot"));

            Assert.AreSame(archive, dashboard.ActivePage, "the ARCHIVE PAGE stays active");
            Assert.IsTrue(dashboard.IsMenuVisible);
            var notice = dashboard.Notifications.Single();
            Assert.AreEqual("The ITEM could not be opened", notice.Title);
            StringAssert.EndsWith(notice.Detail, " Your data is unchanged.");
        });
    }

    // On the page view model: Close in Viewing mode closes at once (D-12, Pitfall 9) even when the Contents editor reported a dirty
    // load, and writes nothing.
    [TestMethod, TestCategory("Unit")]
    public async Task Close_InViewingMode_ClosesAtOnce_WithoutADialog()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = Archived(fixture, "Pay rent");
        var closes = 0;
        fixture.Navigator.ItemCloseRequested += (_, _) => closes++;
        using var page = fixture.NewViewPage(item.Id);
        var before = fixture.StoreSnapshot();
        page.MarkContentsDirty();

        var closing = page.CloseCommand.ExecuteAsync(null);
        var asked = fixture.Dialogs.Current is not null;

        // A dialog left open would keep the close waiting forever: answer it, so a failing run ends on the assertions below.
        fixture.Dialogs.Current?.CancelCommand.Execute(null);
        await closing;

        Assert.IsFalse(asked, "no dialog was opened");
        Assert.AreEqual(1, closes, "the page closed");
        Assert.AreEqual(before, fixture.StoreSnapshot(), "nothing was written");
    }

    // D-10, T-06-06: in Viewing mode Save can never run, even with a changed draft or a Contents editor that reports its first load
    // as a change; HasChanges, HasPendingOperations and HasUnlinkedCreatedFiles stay false, so nothing ever asks or writes.
    [TestMethod, TestCategory("Unit")]
    public void ViewingPage_CannotSave_AndReportsNothingToLose()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = Archived(fixture, "Pay rent");
        using var page = fixture.NewViewPage(item.Id);

        page.MarkContentsDirty();
        page.Title = "Pay the rent";

        Assert.IsFalse(page.SaveCommand.CanExecute(null), "Save is disabled");
        Assert.IsFalse(page.HasChanges);
        Assert.IsFalse(page.HasPendingOperations);
        Assert.IsFalse(page.HasUnlinkedCreatedFiles);
    }

    // D-10, T-06-07: the page Undo and Redo are disabled, and the Ctrl+Z / Ctrl+Y entry points change nothing, even when the page
    // history holds a step.
    [TestMethod, TestCategory("Unit")]
    public void ViewingPage_PageUndoAndRedo_AreDisabled_AndTheShortcutsChangeNothing()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = Archived(fixture, "Pay rent");
        using var page = fixture.NewViewPage(item.Id);
        page.BeginTextEdit(ItemTextField.Title);
        page.Title = "Pay the rent";
        page.EndTextEdit();
        var nativeUndos = 0;
        var nativeRedos = 0;
        page.NativeUndoRequested += (_, _) => nativeUndos++;
        page.NativeRedoRequested += (_, _) => nativeRedos++;

        Assert.IsFalse(page.History.UndoCommand.CanExecute(null), "Undo is disabled");
        Assert.IsFalse(page.History.RedoCommand.CanExecute(null), "Redo is disabled");

        page.UndoFromShortcut();
        page.RedoFromShortcut();
        page.BeginTextEdit(ItemTextField.Title);
        page.UndoFromShortcut();
        page.RedoFromShortcut();
        page.EndTextEdit();

        Assert.AreEqual("Pay the rent", page.Title, "no shortcut restored anything");
        Assert.AreEqual(0, nativeUndos);
        Assert.AreEqual(0, nativeRedos);
    }

    // D-11: the pill reads "Read only · archived <short date>" in Viewing mode only.
    [TestMethod, TestCategory("Unit")]
    public void ReadOnlyIndicator_ShowsTheArchivedDate_InViewingModeOnly()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = Archived(fixture, "Pay rent");
        using var viewing = fixture.NewViewPage(item.Id);
        using var editable = fixture.NewItemPage(item.Id);

        Assert.IsTrue(viewing.IsReadOnlyIndicatorVisible);
        Assert.AreEqual("Read only · archived " + DateText.Format(item.ArchivedDate!.Value), viewing.ReadOnlyIndicatorText);
        Assert.IsFalse(editable.IsReadOnlyIndicatorVisible);
        Assert.AreEqual("", editable.ReadOnlyIndicatorText);
    }

    // §1.11: the "Scheduled" pill shows on an editable page of a SCHEDULED ITEM only; not for OPEN, not in Viewing mode.
    [TestMethod, TestCategory("Unit")]
    public void ScheduledIndicator_ShowsForAScheduledItem_OnAnEditablePageOnly()
    {
        using var fixture = BacklogFixture.Create(Today);
        var scheduled = Item.Create("Scheduled one", "", Today);
        scheduled.Status = ItemStatus.Scheduled;
        fixture.Items.Insert(scheduled);
        var open = Item.Create("Open one", "", Today);
        fixture.Items.Insert(open);
        var archived = Archived(fixture, "Archived one");

        using var scheduledPage = fixture.NewItemPage(scheduled.Id);
        using var openPage = fixture.NewItemPage(open.Id);
        using var viewing = fixture.NewViewPage(archived.Id);

        Assert.IsTrue(scheduledPage.IsScheduledIndicatorVisible);
        Assert.IsFalse(openPage.IsScheduledIndicatorVisible);
        Assert.IsFalse(viewing.IsScheduledIndicatorVisible);
    }

    // Toggle ITEM Status on the ITEM PAGE: the draft flips (pill included), Undo restores it, nothing is persisted before Save, and a
    // Save whose only change is the Status writes it but keeps LastModifiedDate. A viewed page ignores the toggle.
    [TestMethod, TestCategory("Unit")]
    public void ToggleStatus_ChangesTheDraft_IsUndoable_AndSaveKeepsLastModifiedDate()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = Item.Create("Pay rent", "", Today.AddDays(-5));
        item.LastModifiedDate = Today.AddDays(-3);
        fixture.Items.Insert(item);
        var archived = Archived(fixture, "Archived one");

        using var page = fixture.NewItemPage(item.Id);
        page.ToggleStatus();

        Assert.IsTrue(page.IsScheduledIndicatorVisible);
        Assert.IsTrue(page.HasChanges);
        Assert.AreEqual(ItemStatus.Open, fixture.Items.FindById(item.Id)!.Status, "nothing is persisted before Save");

        page.History.UndoCommand.Execute(null);
        Assert.IsFalse(page.IsScheduledIndicatorVisible, "Undo restores the previous Status");
        Assert.IsFalse(page.HasChanges);

        page.ToggleStatus();
        page.SaveCommand.Execute(null);
        var saved = fixture.Items.FindById(item.Id)!;
        Assert.AreEqual(ItemStatus.Scheduled, saved.Status);
        Assert.AreEqual(Today.AddDays(-3), saved.LastModifiedDate, "a Status-only Save keeps LastModifiedDate");

        page.ToggleStatus();
        Assert.IsFalse(page.IsScheduledIndicatorVisible);
        page.Title = "Pay the rent";
        page.SaveCommand.Execute(null);
        Assert.AreEqual(Today, fixture.Items.FindById(item.Id)!.LastModifiedDate, "any other change sets it");

        using var viewing = fixture.NewViewPage(archived.Id);
        viewing.ToggleStatus();
        Assert.IsFalse(viewing.IsScheduledIndicatorVisible);
        Assert.IsFalse(viewing.HasChanges);
    }

    // In the real window (D-10, D-11): the pill is shown with its text, Title and Description are read-only but focusable, Ctrl+T
    // focuses the read-only Title, Save, Undo and Redo are disabled and Ctrl+S does nothing.
    [TestMethod, TestCategory("Wpf")]
    public void ViewedPage_InTheWindow_ShowsThePill_ReadOnlyFields_AndDisabledPageActions()
    {
        MainWindowHost.Run((window, provider) =>
        {
            var item = CreateArchived(provider, "Pay rent")[0];
            var dashboard = (DashboardViewModel)window.DataContext;
            ShowArchive(window);
            DoubleClick((Border)CardOf(window, item.Id).FindName("CardRoot"));
            Assert.IsTrue(WpfTestHost.Exists(window, "Page.Item"));

            Assert.IsTrue(WpfTestHost.Exists(window, "ItemPage.ReadOnly"), "the read-only pill is shown");
            Assert.AreEqual(
                "Read only · archived " + DateText.Format(item.ArchivedDate!.Value),
                WpfTestHost.Find<TextBlock>(window, "ItemPage.ReadOnly").Text);

            var title = WpfTestHost.Find<TextBox>(window, "ItemPage.Title");
            var description = WpfTestHost.Find<TextBox>(window, "ItemPage.Description");
            Assert.IsTrue(title.IsReadOnly, "Title is read-only");
            Assert.IsTrue(description.IsReadOnly, "Description is read-only");
            Assert.IsTrue(title.IsEnabled && title.Focusable, "Title stays focusable for selecting and copying");
            Assert.IsTrue(description.IsEnabled && description.Focusable);

            Assert.IsFalse(WpfTestHost.Find<Button>(window, "ItemPage.Save").IsEnabled, "Save is disabled");
            Assert.IsFalse(WpfTestHost.Find<Button>(window, "History.Undo").IsEnabled, "Undo is disabled");
            Assert.IsFalse(WpfTestHost.Find<Button>(window, "History.Redo").IsEnabled, "Redo is disabled");
            Assert.IsFalse(dashboard.CommandsByActionId[ActionRegistry.EditItemSave.Id].CanExecute(null), "Ctrl+S does nothing");

            dashboard.CommandsByActionId[ActionRegistry.EditItemEditTitle.Id].Execute(null);
            WpfTestHost.DoEvents();
            Assert.AreSame(title, FocusManager.GetFocusedElement(window), "Ctrl+T focuses the read-only Title");
        });
    }

    // An editable ITEM PAGE has no pill and editable fields.
    [TestMethod, TestCategory("Wpf")]
    public void EditablePage_InTheWindow_HasNoPill_AndEditableFields()
    {
        MainWindowHost.Run((window, provider) =>
        {
            var item = provider.GetRequiredService<BacklogService>().Create("Pay rent", "");
            ((DashboardViewModel)window.DataContext).ShowItemPage(item.Id);
            WpfTestHost.DoEvents();

            Assert.IsTrue(WpfTestHost.Exists(window, "Page.Item"));
            Assert.IsFalse(WpfTestHost.Exists(window, "ItemPage.ReadOnly"), "no pill on an editable page");
            Assert.IsFalse(WpfTestHost.Find<TextBox>(window, "ItemPage.Title").IsReadOnly);
            Assert.IsFalse(WpfTestHost.Find<TextBox>(window, "ItemPage.Description").IsReadOnly);
        });
    }

    // ARCH-02 empty edge: an archived ITEM with empty Description, Contents, Tags and Links opens for viewing without error, and the
    // pill still shows its archived date.
    [TestMethod, TestCategory("Wpf")]
    public void EmptyArchivedItem_OpensForViewing_AndThePillShowsItsDate()
    {
        MainWindowHost.Run((window, provider) =>
        {
            var backlog = provider.GetRequiredService<BacklogService>();
            var created = backlog.Create("Bare", "");
            backlog.Archive(created.Id);
            var item = provider.GetRequiredService<ItemRepository>().FindById(created.Id)!;
            Assert.AreEqual("", item.Contents);
            Assert.AreEqual(0, item.Tags.Count);
            Assert.AreEqual(0, item.Links.Count);
            var dashboard = (DashboardViewModel)window.DataContext;
            ShowArchive(window);

            DoubleClick((Border)CardOf(window, item.Id).FindName("CardRoot"));

            Assert.IsTrue(((ItemPageViewModel)dashboard.ActivePage!).IsReadOnly);
            Assert.AreEqual(0, dashboard.Notifications.Count, "no error");
            Assert.IsTrue(WpfTestHost.Exists(window, "ItemPage.ReadOnly"), "the pill is shown");
            Assert.AreEqual(
                "Read only · archived " + DateText.Format(item.ArchivedDate!.Value),
                WpfTestHost.Find<TextBlock>(window, "ItemPage.ReadOnly").Text);
        });
    }

    // Pitfall 9: closing the window while an ITEM is open for viewing closes it at once, with no dialog, even when the Contents
    // editor reported a change.
    [TestMethod, TestCategory("Wpf")]
    public void ClosingTheWindow_FromAViewedItem_ClosesAtOnce()
    {
        MainWindowHost.Run((window, provider) =>
        {
            var item = CreateArchived(provider, "Pay rent")[0];
            var dashboard = (DashboardViewModel)window.DataContext;
            ShowArchive(window);
            DoubleClick((Border)CardOf(window, item.Id).FindName("CardRoot"));
            var page = (ItemPageViewModel)dashboard.ActivePage!;
            page.MarkContentsDirty();

            window.Close();
            WpfTestHost.DoIdle();

            Assert.IsNull(dashboard.Dialogs.Current, "no dialog was opened");
            Assert.IsNull(PresentationSource.FromVisual(window), "the window closed at once");
        });
    }

    // The property controls of the top bar, with their small buttons (D-10).
    private static readonly string[] PropertyControls =
    [
        "ItemPage.Priority",
        "ItemPage.Deadline",
        "ItemPage.Deadline.Clear",
        "ItemPage.Reminder",
        "ItemPage.Reminder.Refresh",
        "ItemPage.Reminder.Clear",
    ];

    // Tracer (ARCH-02, D-10): on a viewed ITEM with Priority High, a Deadline and an expired recurring Reminder, the page shows the
    // stored values and none of the property commands can execute; running them anyway changes nothing and opens no dialog.
    [TestMethod, TestCategory("Unit")]
    public async Task Tracer_ViewingPage_PropertyCommandsCannotExecute_AndTheStoredValuesAreShown()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = WithEveryProperty(Archived(fixture, "Pay rent"), Today);
        fixture.Items.Update(item);
        using var page = fixture.NewViewPage(item.Id);
        var draft = page.Draft;

        Assert.AreEqual("High", page.PriorityText);
        Assert.AreEqual(DateText.Format(item.Deadline!.Value), page.DeadlineText);
        Assert.AreEqual(DateText.FormatReminder(new ReminderDraft(item.Reminder!.Date, 7)), page.ReminderText);
        Assert.IsTrue(page.HasDeadline && page.HasReminder && page.IsRefreshAvailable, "the stored values, an expired recurring Reminder");

        Assert.IsFalse(page.SetPriorityCommand.CanExecute(Priority.Low), "SetPriority");
        Assert.IsFalse(page.SetDeadlineCommand.CanExecute(Today), "SetDeadline");
        Assert.IsFalse(page.ClearDeadlineCommand.CanExecute(null), "ClearDeadline");
        Assert.IsFalse(page.EditReminderCommand.CanExecute(null), "EditReminder");
        Assert.IsFalse(page.RefreshReminderCommand.CanExecute(null), "RefreshReminder");
        Assert.IsFalse(page.ClearReminderCommand.CanExecute(null), "ClearReminder");

        // Defence in depth (T-06-11): a command run past its CanExecute changes nothing and opens nothing.
        page.SetPriorityCommand.Execute(Priority.Low);
        page.SetDeadlineCommand.Execute(Today);
        page.ClearDeadlineCommand.Execute(null);
        page.RefreshReminderCommand.Execute(null);
        page.ClearReminderCommand.Execute(null);
        var editing = page.EditReminderCommand.ExecuteAsync(null);
        var asked = fixture.Dialogs.Current is not null;
        fixture.Dialogs.Current?.CancelCommand.Execute(null);
        await editing;

        Assert.IsFalse(asked, "the Reminder editor did not open");
        Assert.AreEqual(draft, page.Draft, "the draft never changed");
        Assert.AreEqual(0, page.PageUndoCount, "no step");
    }

    // ARCH-02, D-10: an editable page keeps every property command (the gate is the mode, nothing else).
    [TestMethod, TestCategory("Unit")]
    public void EditablePage_PropertyCommandsStillExecute()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = WithEveryProperty(Item.Create("Pay rent", "", Today), Today);
        fixture.Items.Insert(item);
        using var page = fixture.NewItemPage(item.Id);

        Assert.IsTrue(page.SetPriorityCommand.CanExecute(Priority.Low));
        Assert.IsTrue(page.SetDeadlineCommand.CanExecute(Today));
        Assert.IsTrue(page.ClearDeadlineCommand.CanExecute(null));
        Assert.IsTrue(page.EditReminderCommand.CanExecute(null));
        Assert.IsTrue(page.RefreshReminderCommand.CanExecute(null));
        Assert.IsTrue(page.ClearReminderCommand.CanExecute(null));
    }

    // In the real window (D-10): the property controls and their small buttons are shown with the stored values, muted, and can
    // be reached neither by the keyboard (no focus) nor by the pointer or UI Automation (disabled): no popup, no editor, no change.
    [TestMethod, TestCategory("Wpf")]
    public void ViewedPage_InTheWindow_PropertyControlsAreDisabled_AndShowTheStoredValues()
    {
        MainWindowHost.Run((window, provider) =>
        {
            var today = DateOnly.FromDateTime(provider.GetRequiredService<TimeProvider>().GetLocalNow().DateTime);
            var item = CreateArchived(provider, "Pay rent")[0];
            provider.GetRequiredService<ItemRepository>().Update(WithEveryProperty(item, today));
            var dashboard = (DashboardViewModel)window.DataContext;
            dashboard.ShowItemPage(item.Id, ItemPageMode.Viewing);
            WpfTestHost.DoEvents();
            var page = (ItemPageViewModel)dashboard.ActivePage!;
            var draft = page.Draft;

            Assert.AreEqual("High", AutomationProperties.GetItemStatus(WpfTestHost.Find<Button>(window, "ItemPage.Priority")));
            Assert.AreEqual(DateText.Format(item.Deadline!.Value), AutomationProperties.GetItemStatus(WpfTestHost.Find<Button>(window, "ItemPage.Deadline")));
            Assert.AreEqual(
                DateText.FormatReminder(new ReminderDraft(item.Reminder!.Date, 7)),
                AutomationProperties.GetItemStatus(WpfTestHost.Find<Button>(window, "ItemPage.Reminder")));

            foreach (var id in PropertyControls)
            {
                Assert.IsTrue(WpfTestHost.Exists(window, id), id + " is shown");
                var button = WpfTestHost.Find<Button>(window, id);
                Assert.IsFalse(button.IsEnabled, id + " is disabled");
                Assert.IsFalse(button.Focus(), id + " cannot take the keyboard focus");
                var invoke = (IInvokeProvider)UIElementAutomationPeer.CreatePeerForElement(button).GetPattern(PatternInterface.Invoke);
                Assert.ThrowsExactly<ElementNotEnabledException>(() => invoke.Invoke(), id + " cannot be invoked");
                WpfTestHost.DoIdle();
            }

            Assert.IsFalse(WpfTestHost.Exists(window, "ItemPage.Priority.High"), "the Priority popup did not open");
            Assert.IsFalse(WpfTestHost.Exists(window, "DateSelector.Calendar"), "the date selector did not open");
            Assert.IsNull(dashboard.Dialogs.Current, "the Reminder editor did not open");
            Assert.AreEqual(draft, page.Draft, "the draft never changed");
        });
    }

    // A real ITEM PAGE view over a page opened for viewing: an ARCHIVED ITEM with the TAGs "work" (an existing TAG) and "gone" (no
    // TAG), Contents with one embedded web link "last link", and two LINKs. The fixture's fake launcher records what opens.
    private sealed class ViewHost : IDisposable
    {
        private ViewHost(BacklogFixture fixture, Item item, ItemPageViewModel page, ItemPageView view, Window window)
        {
            Fixture = fixture;
            Item = item;
            Page = page;
            View = view;
            Window = window;
            Editor = WpfTestHost.Find<RichTextBox>(view, "ItemPage.Contents");
            ContentsView = Descendants<ContentsEditorView>(view).Single();
        }

        public BacklogFixture Fixture { get; }

        public Item Item { get; }

        public ItemPageViewModel Page { get; }

        public ItemPageView View { get; }

        public Window Window { get; }

        public RichTextBox Editor { get; }

        public ContentsEditorView ContentsView { get; }

        public static ViewHost Open(BacklogFixture fixture)
        {
            fixture.SeedTag("work", "#2E3A6E");
            var item = Archived(fixture, "Pay rent");
            item.Tags = ["work", "gone"];
            var document = new FlowDocument();
            document.Blocks.Add(new Paragraph(new Run("See the ")) { Inlines = { WebLink("last link", "https://example.com/last") } });
            item.Contents = ContentsCodec.Serialize(document);
            item.Links = [new Link { Caption = "Docs", Target = @"C:\docs" }, new Link { Caption = "Web", Target = "https://example.com" }];
            fixture.Items.Update(item);

            var page = fixture.NewViewPage(item.Id);
            var view = new ItemPageView { DataContext = page };
            var window = WpfTestHost.Show(view);
            var host = new ViewHost(fixture, item, page, view, window);
            host.Editor.UpdateLayout();
            return host;
        }

        // A point inside the caption of the embedded link, in the editor's coordinates.
        public Point InsideTheLinkCaption()
        {
            var link = ContentsLinksOf(Editor.Document).Single();
            var rect = link.ContentStart.GetPositionAtOffset(2)!.GetCharacterRect(LogicalDirection.Forward);
            return new Point(rect.X + 1, rect.Y + (rect.Height / 2));
        }

        // Waits (pumping the dispatcher) until the fake launcher started something or the time is up.
        public void WaitForLaunch(TimeSpan limit)
        {
            var clock = System.Diagnostics.Stopwatch.StartNew();
            while (Fixture.Launcher.Started.Count == 0 && clock.Elapsed < limit)
            {
                WpfTestHost.DoEvents();
            }
        }

        public void Dispose()
        {
            Window.Close();
            Page.Dispose();
        }

        private static Hyperlink WebLink(string caption, string target) =>
            new(new Run(caption)) { NavigateUri = new Uri(target, UriKind.RelativeOrAbsolute) };

        private static List<Hyperlink> ContentsLinksOf(FlowDocument document) =>
            [.. document.Blocks.OfType<Paragraph>().SelectMany(paragraph => paragraph.Inlines.OfType<Hyperlink>())];
    }

    // D-10, T-06-11: on a viewed ITEM no tag command can change anything. Removing, committing, pasting, accepting a suggestion and
    // moving a badge leave the draft, the page history and the store (no TAG is created) as they were; "#w" opens no suggestion
    // list and Esc has nothing to cancel.
    [TestMethod, TestCategory("Unit")]
    public void ViewingPage_TagCommandsDoNothing_AndTypingOpensNoSuggestions()
    {
        using var fixture = BacklogFixture.Create(Today);
        fixture.SeedTag("work", "#2E3A6E");
        var item = Archived(fixture, "Pay rent");
        item.Tags = ["work"];
        fixture.Items.Update(item);
        using var page = fixture.NewViewPage(item.Id);
        var draft = page.Draft;
        var store = fixture.StoreSnapshot();

        Assert.IsFalse(page.RemoveTagCommand.CanExecute("work"), "RemoveTag");
        Assert.IsFalse(page.SelectSuggestionOrCommitCommand.CanExecute(null), "SelectSuggestionOrCommit");

        page.TagEntryText = "#w";
        Assert.IsFalse(page.Suggestions.IsOpen, "typing opens no suggestion list");
        Assert.IsFalse(page.CancelTagEntryCommand.CanExecute(null), "CancelTagEntry");

        page.TagEntryText = "#home";
        page.CommitTagEntry();
        page.SelectSuggestionOrCommitCommand.Execute(null);
        page.PasteTagText("#one #two ");
        page.RemoveTagCommand.Execute("work");
        page.MoveTag("work", 0);
        page.CancelTagEntryCommand.Execute(null);

        Assert.AreEqual(draft, page.Draft, "the draft never changed");
        Assert.AreEqual(0, page.PageUndoCount, "no step");
        Assert.AreEqual(store, fixture.StoreSnapshot(), "no TAG was created, nothing was written");
    }

    // D-10, Pitfall 9: the Contents of a viewed ITEM never become dirty, whatever the editor reports, and are never synced.
    [TestMethod, TestCategory("Unit")]
    public void ViewingPage_ContentsNeverBecomeDirty()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = Archived(fixture, "Pay rent");
        using var page = fixture.NewViewPage(item.Id);
        var draft = page.Draft;

        page.MarkContentsDirty();
        page.SyncContents();

        Assert.IsFalse(page.ContentsDirty, "a viewed page never marks itself dirty");
        Assert.AreEqual(draft, page.Draft);
    }

    // D-10 in the real view: the tag entry and every badge "x" are disabled; the Contents editor is read-only, its toolbar is
    // disabled and Ctrl+K cannot run; typing and the formatting commands change nothing and the Contents stay clean.
    [TestMethod, TestCategory("Wpf")]
    public void ViewedPage_TagBarAndContents_AreReadOnly()
    {
        using var fixture = BacklogFixture.Create(Today);
        WpfTestHost.Run(() =>
        {
            using var host = ViewHost.Open(fixture);
            var draft = host.Page.Draft;
            var stored = host.ContentsView.Serialize();

            Assert.IsFalse(WpfTestHost.Find<TextBox>(host.View, "ItemPage.TagEntry").IsEnabled, "the tag entry is disabled");
            var removes = Descendants<Button>(host.View).Where(button => AutomationProperties.GetAutomationId(button) == "ItemPage.RemoveTag").ToList();
            Assert.AreEqual(2, removes.Count, "one x per badge");
            Assert.IsTrue(removes.All(button => !button.IsEnabled), "every badge x is disabled");

            Assert.IsTrue(host.Editor.IsReadOnly, "the Contents editor is read-only");
            foreach (var id in ContentsToolbar)
            {
                Assert.IsFalse(WpfTestHost.Find<ButtonBase>(host.View, id).IsEnabled, id + " is disabled");
            }

            Assert.IsFalse(host.Page.EditLinkCommand.CanExecute(null), "Ctrl+K cannot run");

            host.Editor.Focus();
            host.Editor.SelectAll();
            EditingCommands.ToggleBold.Execute(null, host.Editor);
            EditingCommands.ToggleItalic.Execute(null, host.Editor);
            EditingCommands.ToggleUnderline.Execute(null, host.Editor);
            host.Editor.CaretPosition = host.Editor.Document.ContentStart;
            host.Editor.RaiseEvent(new TextCompositionEventArgs(Keyboard.PrimaryDevice, new TextComposition(InputManager.Current, host.Editor, "x"))
            {
                RoutedEvent = TextCompositionManager.TextInputEvent,
            });
            WpfTestHost.DoEvents();
            host.ContentsView.RunSyncTick();

            Assert.AreEqual(stored, host.ContentsView.Serialize(), "typing and formatting changed nothing");
            Assert.IsFalse(host.Page.ContentsDirty, "the Contents stay clean");
            Assert.AreEqual(draft, host.Page.Draft, "the draft never changed");
        });
    }

    // Phase 5 D-03 on a viewed ITEM: a plain click on an embedded link opens it through the TargetOpener.
    [TestMethod, TestCategory("Wpf")]
    public void ViewedPage_PlainClickOnAnEmbeddedLink_OpensIt()
    {
        using var fixture = BacklogFixture.Create(Today);
        WpfTestHost.Run(() =>
        {
            using var host = ViewHost.Open(fixture);

            var opened = host.ContentsView.TryOpenLinkAt(host.InsideTheLinkCaption(), ModifierKeys.None);
            host.WaitForLaunch(TimeSpan.FromSeconds(5));

            Assert.IsTrue(opened, "a plain click is the open gesture on a read-only editor");
            Assert.AreEqual("https://example.com/last", string.Join("|", host.Fixture.Launcher.Started));
        });
    }

    // D-10, ITEM-23: Up and Down still walk Title, Description, Contents on a viewed ITEM; the disabled tag entry is skipped.
    [TestMethod, TestCategory("Wpf")]
    public void ViewedPage_UpAndDown_MoveBetweenTheFields_SkippingTheDisabledTagEntry()
    {
        using var fixture = BacklogFixture.Create(Today);
        WpfTestHost.Run(() =>
        {
            using var host = ViewHost.Open(fixture);
            var title = WpfTestHost.Find<TextBox>(host.View, "ItemPage.Title");
            var description = WpfTestHost.Find<TextBox>(host.View, "ItemPage.Description");

            title.Focus();
            WpfTestHost.PressKey(title, Key.Down);
            Assert.AreSame(description, Keyboard.FocusedElement, "Down from the Title: the Description");

            WpfTestHost.PressKey(description, Key.Down);
            Assert.AreSame(host.Editor, Keyboard.FocusedElement, "Down from the Description: the Contents (the tag entry is skipped)");

            host.Editor.CaretPosition = host.Editor.Document.ContentStart;
            WpfTestHost.PressKey(host.Editor, Key.Up);
            Assert.AreSame(description, Keyboard.FocusedElement, "Up from the first line of the Contents: the Description");

            WpfTestHost.PressKey(description, Key.Up);
            Assert.AreSame(title, Keyboard.FocusedElement, "Up from the Description: the Title");
        });
    }

    private static readonly string[] ContentsToolbar =
    [
        "ItemPage.Contents.Bold",
        "ItemPage.Contents.Italic",
        "ItemPage.Contents.Underline",
        "ItemPage.Contents.TextColor",
        "ItemPage.Contents.Background",
        "ItemPage.Contents.Link",
    ];

    // Gives the ITEM Priority High, a Deadline in two days and an expired Reminder every 7 days (the widest top bar).
    private static Item WithEveryProperty(Item item, DateOnly today)
    {
        item.Priority = Priority.High;
        item.Deadline = today.AddDays(2);
        item.Reminder = new Reminder { Date = today.AddDays(-10), IntervalDays = 7 };
        return item;
    }

    // Inserts one ARCHIVED ITEM straight into the store.
    private static Item Archived(BacklogFixture fixture, string title, string description = "About it")
    {
        var item = Item.Create(title, description, Today.AddDays(-10));
        item.Status = ItemStatus.Archived;
        item.ArchivedDate = Today.AddDays(-2);
        item.LastModifiedDate = Today.AddDays(-3);
        fixture.Items.Insert(item);
        return item;
    }

    private static IEnumerable<T> Descendants<T>(DependencyObject root)
        where T : DependencyObject
    {
        var count = VisualTreeHelper.GetChildrenCount(root);
        for (var i = 0; i < count; i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is T match)
            {
                yield return match;
            }

            foreach (var nested in Descendants<T>(child))
            {
                yield return nested;
            }
        }
    }
}
