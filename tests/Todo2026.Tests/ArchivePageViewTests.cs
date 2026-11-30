using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Todo2026.App.ViewModels;
using Todo2026.App.Views;
using Todo2026.Core.Domain;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

// The ARCHIVE PAGE view (ARCH-01, D-05, D-06): the two-line empty state in place of the list, and a virtualized card list that
// stays light however long the ARCHIVE grows (Pitfall 6).
[TestClass]
public sealed class ArchivePageViewTests
{
    private static readonly DateOnly Today = new(2026, 11, 30);

    private static readonly string[] EmptyStateTexts = ["No archived items.", "ITEMs you archive on the BACKLOG appear here."];

    private static void InsertArchived(BacklogFixture fixture, int count)
    {
        for (var i = 0; i < count; i++)
        {
            var item = Item.Create("Archived " + i, "", new DateOnly(2026, 1, 1).AddDays(i % 300));
            item.Status = ItemStatus.Archived;
            item.ArchivedDate = item.CreatedDate.AddDays(1);
            fixture.Items.Insert(item);
        }
    }

    [TestMethod, TestCategory("Wpf")]
    public void EmptyArchive_ShowsTheTwoLineEmptyState_InPlaceOfTheList()
    {
        using var fixture = BacklogFixture.Create(Today);
        fixture.Seed("open, never archived");
        using var page = fixture.NewArchivePage();

        WpfTestHost.Run(() =>
        {
            var view = new ArchivePageView { DataContext = page };
            var window = WpfTestHost.Show(view, 1000, 600);
            try
            {
                Assert.IsTrue(WpfTestHost.Exists(view, "Archive.Empty"), "the empty state is shown");
                var empty = WpfTestHost.Find<FrameworkElement>(view, "Archive.Empty");
                var texts = Descendants<TextBlock>(empty).Select(text => text.Text).ToArray();
                CollectionAssert.AreEqual(EmptyStateTexts, texts);
                Assert.IsFalse(WpfTestHost.Exists(view, "Archive.Cards"), "no card list while the ARCHIVE is empty");
            }
            finally
            {
                window.Close();
            }
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void ArchiveWithItems_HidesTheEmptyState_AndShowsOneCardPerItem()
    {
        using var fixture = BacklogFixture.Create(Today);
        InsertArchived(fixture, 3);
        using var page = fixture.NewArchivePage();

        WpfTestHost.Run(() =>
        {
            var view = new ArchivePageView { DataContext = page };
            var window = WpfTestHost.Show(view, 1000, 900);
            try
            {
                Assert.IsFalse(WpfTestHost.Exists(view, "Archive.Empty"), "no empty state while the ARCHIVE has ITEMs");
                Assert.IsTrue(WpfTestHost.Exists(view, "Archive.Cards"));
                var cards = Descendants<ArchiveCardView>(view).ToArray();
                Assert.AreEqual(page.Items.Count, cards.Length, "one card per ARCHIVED ITEM");
                CollectionAssert.AreEqual(page.Items.ToArray(), cards.Select(card => card.DataContext).ToArray(), "in ARCHIVE order");
            }
            finally
            {
                window.Close();
            }
        });
    }

    // Pitfall 6: the list carries its own ScrollViewer around a recycling VirtualizingStackPanel and no ScrollViewer sits between
    // it and the page, so a long ARCHIVE realizes only the cards on screen.
    [TestMethod, TestCategory("Wpf")]
    public void CardList_IsVirtualized_WithItsOwnScrollViewer_AndNoOuterOne()
    {
        using var fixture = BacklogFixture.Create(Today);
        InsertArchived(fixture, 300);
        using var page = fixture.NewArchivePage();

        WpfTestHost.Run(() =>
        {
            var view = new ArchivePageView { DataContext = page };
            var window = WpfTestHost.Show(view, 1000, 600);
            try
            {
                var list = WpfTestHost.Find<ItemsControl>(view, "Archive.Cards");
                Assert.IsTrue(VirtualizingPanel.GetIsVirtualizing(list));
                Assert.AreEqual(VirtualizationMode.Recycling, VirtualizingPanel.GetVirtualizationMode(list));
                Assert.IsTrue(ScrollViewer.GetCanContentScroll(list));

                var scroller = Descendants<ScrollViewer>(list).Single();
                Assert.IsTrue(scroller.CanContentScroll, "the list's own ScrollViewer scrolls the panel");
                Assert.IsFalse(scroller.Focusable);
                Assert.IsInstanceOfType<VirtualizingStackPanel>(Descendants<Panel>(scroller).First(panel => panel.IsItemsHost));
                Assert.IsFalse(Ancestors(list, view).OfType<ScrollViewer>().Any(), "no outer ScrollViewer around the list");

                var realized = Descendants<ArchiveCardView>(list).Count();
                Assert.IsTrue(realized > 0 && realized < 60, $"only the visible cards are realized: {realized} of {page.Items.Count}");
            }
            finally
            {
                window.Close();
            }
        });
    }

    // D-14: after a Reopen the keyboard focus goes to the Reopen button of the card now at the index the reopened card had, else
    // to the previous card's Reopen button, else to the first focusable element of the page. The focus is set after the dialog's
    // own focus restore (ContextIdle), so DoIdle runs it.
    [TestMethod, TestCategory("Wpf")]
    public void Reopen_MovesFocusToTheNextCard_ThenToThePreviousOne_ThenToThePage()
    {
        using var fixture = BacklogFixture.Create(Today);
        InsertArchived(fixture, 3);
        using var page = fixture.NewArchivePage();

        WpfTestHost.Run(() =>
        {
            var view = new ArchivePageView { DataContext = page };
            var window = WpfTestHost.Show(view, 1000, 900);
            window.Activate();
            try
            {
                ReopenAt(fixture, page, 1);
                Assert.AreSame(ReopenButtonOf(view, page.Items[1]), FocusManager.GetFocusedElement(window), "the next card, now at index 1");

                ReopenAt(fixture, page, 1);
                Assert.AreSame(ReopenButtonOf(view, page.Items[0]), FocusManager.GetFocusedElement(window), "the last card left: the previous one");

                ReopenAt(fixture, page, 0);
                Assert.AreSame(
                    WpfTestHost.Find<Button>(view, "History.Undo"),
                    FocusManager.GetFocusedElement(window),
                    "no card left: the first focusable element of the page");
            }
            finally
            {
                window.Close();
            }
        });
    }

    // Reopens the card at the index through its command and the confirmation, then lets the deferred focus run.
    private static void ReopenAt(BacklogFixture fixture, ArchivePageViewModel page, int index)
    {
        page.Items[index].ReopenCommand.Execute(null);
        fixture.AnswerConfirmation(true);
        WpfTestHost.DoIdle();
    }

    private static Button ReopenButtonOf(ArchivePageView view, ArchiveCardViewModel card) =>
        Descendants<ArchiveCardView>(view)
            .Where(cardView => cardView.IsVisible && ReferenceEquals(cardView.DataContext, card))
            .Select(cardView => WpfTestHost.Find<Button>(cardView, "Archive.Card.Reopen"))
            .Single();

    private static IEnumerable<DependencyObject> Ancestors(DependencyObject start, DependencyObject stopAt)
    {
        for (var node = VisualTreeHelper.GetParent(start); node is not null && !ReferenceEquals(node, stopAt); node = VisualTreeHelper.GetParent(node))
        {
            yield return node;
        }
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
