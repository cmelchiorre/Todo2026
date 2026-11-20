using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Todo2026.App.Views;
using Todo2026.Core.Domain;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

// The filter field, its two actions and the no-match message in a real BACKLOG PAGE (Filter BACKLOG, BKLG-11, BKLG-14).
[TestClass]
public sealed class BacklogFilterViewTests
{
    private static readonly DateOnly Today = new(2026, 11, 10);
    private static readonly string[] PayRentOnly = ["Pay rent"];
    private static readonly string[] GroceriesOnly = ["Groceries"];
    private static readonly string[] Everything = ["Pay rent", "Weekly report", "Groceries"];

    private static BacklogFixture SeededFixture()
    {
        var fixture = BacklogFixture.Create(Today);
        fixture.Seed(
            Item.Create("Pay rent", "", Today),
            Item.Create("Weekly report", "status", Today),
            Item.Create("Groceries", "", Today));
        return fixture;
    }

    private static string[] CardTitles(BacklogPageView view) =>
        [.. BacklogCardViewTests.Cards(view).Select(card => ((Todo2026.App.ViewModels.BacklogCardViewModel)card.DataContext).Title)];

    [TestMethod, TestCategory("Wpf")]
    public void TheField_ShowsItsPrompt_AndIsEmptyAtFirst()
    {
        using var fixture = SeededFixture();
        var page = fixture.NewPage();

        WpfTestHost.Run(() =>
        {
            var view = new BacklogPageView { DataContext = page };
            var window = WpfTestHost.Show(view);
            try
            {
                var box = WpfTestHost.Find<TextBox>(view, "Backlog.Filter");
                Assert.AreEqual("Filter by text or #tag", box.Tag);
                Assert.AreEqual("", box.Text);
                Assert.IsFalse(WpfTestHost.Exists(view, "Backlog.FilterClear"), "the x shows only while the field has text");
                Assert.IsFalse(WpfTestHost.Exists(view, "Backlog.NoMatches"));
            }
            finally
            {
                window.Close();
            }
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void Typing_IsNotLive_ButEnterFilters()
    {
        using var fixture = SeededFixture();
        var page = fixture.NewPage();
        var before = fixture.StoreSnapshot();

        WpfTestHost.Run(() =>
        {
            var view = new BacklogPageView { DataContext = page };
            var window = WpfTestHost.Show(view);
            try
            {
                var box = WpfTestHost.Find<TextBox>(view, "Backlog.Filter");

                box.Text = "pay rent";
                WpfTestHost.DoEvents();
                CollectionAssert.AreEqual(Everything, CardTitles(view), "typing changes nothing");

                WpfTestHost.PressKey(box, Key.Enter);

                CollectionAssert.AreEqual(PayRentOnly, CardTitles(view));
                Assert.IsTrue(WpfTestHost.Exists(view, "Backlog.FilterClear"));
            }
            finally
            {
                window.Close();
            }
        });

        Assert.AreEqual(before, fixture.StoreSnapshot(), "nothing is persisted");
    }

    [TestMethod, TestCategory("Wpf")]
    public void TheSearchButton_Filters()
    {
        using var fixture = SeededFixture();
        var page = fixture.NewPage();

        WpfTestHost.Run(() =>
        {
            var view = new BacklogPageView { DataContext = page };
            var window = WpfTestHost.Show(view);
            try
            {
                WpfTestHost.Find<TextBox>(view, "Backlog.Filter").Text = "groceries";
                WpfTestHost.DoEvents();

                WpfTestHost.Click(WpfTestHost.Find<Button>(view, "Backlog.FilterSearch"));

                CollectionAssert.AreEqual(GroceriesOnly, CardTitles(view));
            }
            finally
            {
                window.Close();
            }
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void TheXButton_ClearsTheFilter_AndEmptiesTheField()
    {
        using var fixture = SeededFixture();
        var page = fixture.NewPage();

        WpfTestHost.Run(() =>
        {
            var view = new BacklogPageView { DataContext = page };
            var window = WpfTestHost.Show(view);
            try
            {
                var box = WpfTestHost.Find<TextBox>(view, "Backlog.Filter");
                box.Text = "pay rent";
                WpfTestHost.PressKey(box, Key.Enter);
                CollectionAssert.AreEqual(PayRentOnly, CardTitles(view));

                WpfTestHost.Click(WpfTestHost.Find<Button>(view, "Backlog.FilterClear"));

                Assert.AreEqual("", box.Text);
                CollectionAssert.AreEqual(Everything, CardTitles(view));
                Assert.IsFalse(WpfTestHost.Exists(view, "Backlog.FilterClear"));
            }
            finally
            {
                window.Close();
            }
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void EscInTheField_ClearsTheFilter()
    {
        using var fixture = SeededFixture();
        var page = fixture.NewPage();

        WpfTestHost.Run(() =>
        {
            var view = new BacklogPageView { DataContext = page };
            var window = WpfTestHost.Show(view);
            try
            {
                var box = WpfTestHost.Find<TextBox>(view, "Backlog.Filter");
                box.Text = "pay rent";
                WpfTestHost.PressKey(box, Key.Enter);

                WpfTestHost.PressKey(box, Key.Escape);

                Assert.AreEqual("", box.Text);
                CollectionAssert.AreEqual(Everything, CardTitles(view));
            }
            finally
            {
                window.Close();
            }
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void ANonMatchingFilter_ShowsTheNoMatchMessage_NotTheEmptyBacklogOne()
    {
        using var fixture = SeededFixture();
        var page = fixture.NewPage();

        WpfTestHost.Run(() =>
        {
            var view = new BacklogPageView { DataContext = page };
            var window = WpfTestHost.Show(view);
            try
            {
                var box = WpfTestHost.Find<TextBox>(view, "Backlog.Filter");
                box.Text = "zzzzqqqq";
                WpfTestHost.PressKey(box, Key.Enter);

                var message = WpfTestHost.Find<TextBlock>(view, "Backlog.NoMatches");
                Assert.AreEqual("No matching items.", message.Text);
                Assert.IsTrue(message.IsVisible);
                Assert.IsFalse(WpfTestHost.Exists(view, "Backlog.EmptyState"));
                Assert.AreEqual(0, CardTitles(view).Length);

                WpfTestHost.PressKey(box, Key.Escape);
                Assert.IsFalse(WpfTestHost.Exists(view, "Backlog.NoMatches"));
                Assert.AreEqual(3, CardTitles(view).Length);
            }
            finally
            {
                window.Close();
            }
        });
    }

    // ----- TAG badges on the cards (UI-05, P4-05) and the filtered-state grip -----

    private const string Lavender = "#C9D6F5";
    private const string Indigo = "#2E3A6E";
    private static readonly string[] BadgeNames = ["work", "night", "ghost"];
    private static readonly string[] BadgeStatuses = [Lavender, Indigo, "neutral"];

    private static BacklogFixture TaggedFixture()
    {
        var fixture = BacklogFixture.Create(Today);
        fixture.SeedTag("work", Lavender);
        fixture.SeedTag("night", Indigo);
        var item = Item.Create("Tagged", "", Today);
        item.Tags = ["work", "night", "ghost"];
        fixture.Seed(item, Item.Create("Plain", "", Today));
        return fixture;
    }

    private static List<TextBlock> Badges(DependencyObject root)
    {
        var found = new List<TextBlock>();
        Collect(root, found);
        return found;

        static void Collect(DependencyObject node, List<TextBlock> into)
        {
            if (node is TextBlock block && System.Windows.Automation.AutomationProperties.GetAutomationId(block) == "Card.TagBadge")
            {
                into.Add(block);
            }

            var count = System.Windows.Media.VisualTreeHelper.GetChildrenCount(node);
            for (var i = 0; i < count; i++)
            {
                Collect(System.Windows.Media.VisualTreeHelper.GetChild(node, i), into);
            }
        }
    }

    private static System.Windows.Media.Color ColorOf(System.Windows.Media.Brush brush) => ((System.Windows.Media.SolidColorBrush)brush).Color;

    private static double Luminance(System.Windows.Media.Color color)
    {
        static double Channel(byte value)
        {
            var c = value / 255.0;
            return c <= 0.03928 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
        }

        return (0.2126 * Channel(color.R)) + (0.7152 * Channel(color.G)) + (0.0722 * Channel(color.B));
    }

    private static double Contrast(System.Windows.Media.Color a, System.Windows.Media.Color b)
    {
        var (hi, lo) = Luminance(a) >= Luminance(b) ? (Luminance(a), Luminance(b)) : (Luminance(b), Luminance(a));
        return (hi + 0.05) / (lo + 0.05);
    }

    [TestMethod, TestCategory("Wpf")]
    public void CardBadges_ShowTheTagColor_WithReadableText_AndNeutralForAnUnknownName()
    {
        using var fixture = TaggedFixture();
        var page = fixture.NewPage();

        WpfTestHost.Run(() =>
        {
            var view = new BacklogPageView { DataContext = page };
            var window = WpfTestHost.Show(view);
            try
            {
                var badges = Badges(BacklogCardViewTests.Cards(view)[0]);
                Assert.AreEqual(3, badges.Count);
                CollectionAssert.AreEqual(BadgeNames, badges.Select(badge => System.Windows.Automation.AutomationProperties.GetName(badge)).ToArray());
                CollectionAssert.AreEqual(BadgeStatuses, badges.Select(badge => System.Windows.Automation.AutomationProperties.GetItemStatus(badge)).ToArray());

                foreach (var badge in badges.Take(2))
                {
                    var border = (Border)System.Windows.Media.VisualTreeHelper.GetParent(badge);
                    var background = ColorOf(border.Background);
                    Assert.AreEqual(
                        System.Windows.Media.ColorConverter.ConvertFromString(System.Windows.Automation.AutomationProperties.GetItemStatus(badge)),
                        background);
                    Assert.IsGreaterThanOrEqualTo(4.5, Contrast(ColorOf(badge.Foreground), background), "readable text (UI-05)");
                }

                Assert.IsFalse(WpfTestHost.Exists(BacklogCardViewTests.Cards(view)[1], "Card.Tags"), "no TAG area without TAGs");
            }
            finally
            {
                window.Close();
            }
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void DoubleClickOnATagBadge_DoesNotOpenTheItem()
    {
        using var fixture = TaggedFixture();
        var page = fixture.NewPage();
        var opened = new List<Guid>();
        fixture.Navigator.ItemOpenRequested += (_, id) => opened.Add(id);

        WpfTestHost.Run(() =>
        {
            var view = new BacklogPageView { DataContext = page };
            var window = WpfTestHost.Show(view);
            try
            {
                var badge = Badges(BacklogCardViewTests.Cards(view)[0])[0];

                var args = new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left)
                {
                    RoutedEvent = Mouse.MouseDownEvent,
                    Source = badge,
                };
                typeof(MouseButtonEventArgs).GetProperty(nameof(MouseButtonEventArgs.ClickCount))!.SetValue(args, 2);
                badge.RaiseEvent(args);
                WpfTestHost.DoEvents();

                Assert.AreEqual(0, opened.Count, "a card TAG badge has no action and never opens the ITEM PAGE");
            }
            finally
            {
                window.Close();
            }
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void WhileFiltered_TheGripsAreHidden_AndDefaultOrderIsDisabled()
    {
        using var fixture = TaggedFixture();
        var page = fixture.NewPage();

        WpfTestHost.Run(() =>
        {
            var view = new BacklogPageView { DataContext = page };
            var window = WpfTestHost.Show(view);
            try
            {
                Assert.IsTrue(WpfTestHost.Exists(BacklogCardViewTests.Cards(view)[0], "Card.Grip"));
                Assert.IsTrue(WpfTestHost.Find<Button>(view, "Backlog.DefaultOrder").IsEnabled);

                var box = WpfTestHost.Find<TextBox>(view, "Backlog.Filter");
                box.Text = "#work";
                WpfTestHost.PressKey(box, Key.Enter);

                Assert.IsFalse(WpfTestHost.Exists(BacklogCardViewTests.Cards(view)[0], "Card.Grip"));
                Assert.IsFalse(WpfTestHost.Find<Button>(view, "Backlog.DefaultOrder").IsEnabled);

                WpfTestHost.PressKey(box, Key.Escape);

                Assert.IsTrue(WpfTestHost.Exists(BacklogCardViewTests.Cards(view)[0], "Card.Grip"));
                Assert.IsTrue(WpfTestHost.Find<Button>(view, "Backlog.DefaultOrder").IsEnabled);
            }
            finally
            {
                window.Close();
            }
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void AnEmptyBacklog_ShowsItsOwnMessage_EvenWithAFilterApplied()
    {
        using var fixture = BacklogFixture.Create(Today);
        var page = fixture.NewPage();

        WpfTestHost.Run(() =>
        {
            var view = new BacklogPageView { DataContext = page };
            var window = WpfTestHost.Show(view);
            try
            {
                var box = WpfTestHost.Find<TextBox>(view, "Backlog.Filter");
                box.Text = "anything";
                WpfTestHost.PressKey(box, Key.Enter);

                Assert.IsTrue(WpfTestHost.Exists(view, "Backlog.EmptyState"));
                Assert.IsFalse(WpfTestHost.Exists(view, "Backlog.NoMatches"));
            }
            finally
            {
                window.Close();
            }
        });
    }
}
