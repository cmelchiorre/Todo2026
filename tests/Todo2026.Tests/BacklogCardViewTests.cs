using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Todo2026.App.Views;
using Todo2026.Core.Domain;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

// The BACKLOG card in a real visual tree: colours, the Status button and what a click does.
[TestClass]
public sealed class BacklogCardViewTests
{
    private static readonly DateOnly Today = new(2026, 11, 10);

    [TestMethod, TestCategory("Wpf")]
    public void ScheduledCard_HasThePastelYellowBackground_OpenCardIsWhite()
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = fixture.Seed("open one", "scheduled one");
        fixture.Service.ToggleStatus(seeded[1].Id);
        var page = fixture.NewPage();

        WpfTestHost.Run(() =>
        {
            var view = new BacklogPageView { DataContext = page };
            var window = WpfTestHost.Show(view);
            try
            {
                var cards = Cards(view);
                Assert.AreEqual(2, cards.Count);
                Assert.AreEqual(Color.FromRgb(0xFF, 0xFF, 0xFF), BackgroundOf(cards[0]), "OPEN is white");
                Assert.AreEqual(Color.FromRgb(0xFF, 0xF4, 0xD6), BackgroundOf(cards[1]), "SCHEDULED is pastel yellow");
            }
            finally
            {
                window.Close();
            }
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void ClickingTheStatusButton_SchedulesTheItem_AndKeepsItsPosition()
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = fixture.Seed("first", "second", "third");
        var page = fixture.NewPage();
        var orderingBefore = StoreHelpers.Snapshot(fixture.Database, Todo2026.Core.Storage.StoreCollections.BacklogOrder);

        WpfTestHost.Run(() =>
        {
            var view = new BacklogPageView { DataContext = page };
            var window = WpfTestHost.Show(view);
            try
            {
                var second = Cards(view)[1];
                var button = WpfTestHost.Find<Button>(second, "Card.Toggle");
                var openTip = (string)button.ToolTip;
                Assert.AreEqual(Color.FromRgb(0xFF, 0xFF, 0xFF), BackgroundOf(second));

                WpfTestHost.Click(button);

                Assert.AreEqual(ItemStatus.Scheduled, fixture.Items.FindById(seeded[1].Id)!.Status);
                Assert.AreEqual(ItemStatus.Open, fixture.Items.FindById(seeded[0].Id)!.Status);
                Assert.AreEqual(ItemStatus.Open, fixture.Items.FindById(seeded[2].Id)!.Status);
                Assert.AreEqual(orderingBefore, StoreHelpers.Snapshot(fixture.Database, Todo2026.Core.Storage.StoreCollections.BacklogOrder));
                CollectionAssert.AreEqual(
                    new[] { seeded[0].Id, seeded[1].Id, seeded[2].Id },
                    page.Items.Select(card => card.Id).ToArray());
                Assert.AreNotEqual(openTip, (string)button.ToolTip, "the tooltip tells the new Status");
                Assert.AreEqual(Color.FromRgb(0xFF, 0xF4, 0xD6), BackgroundOf(second), "the same card turned yellow");
            }
            finally
            {
                window.Close();
            }
        });
    }

    // The card views of the list in display order.
    internal static List<BacklogCardView> Cards(DependencyObject root)
    {
        var found = new List<BacklogCardView>();
        Collect(root, found);
        return found;
    }

    private static void Collect(DependencyObject node, List<BacklogCardView> found)
    {
        if (node is BacklogCardView card)
        {
            found.Add(card);
        }

        var count = VisualTreeHelper.GetChildrenCount(node);
        for (var i = 0; i < count; i++)
        {
            Collect(VisualTreeHelper.GetChild(node, i), found);
        }
    }

    private static Color BackgroundOf(BacklogCardView card)
    {
        var root = (Border)card.FindName("CardRoot");
        return ((SolidColorBrush)root.Background).Color;
    }
}
