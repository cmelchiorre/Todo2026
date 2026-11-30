using System.ComponentModel;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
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
