using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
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
    private static readonly string[] CollapsedAreaRoots = ["Card.Description", "Card.Tags", "Card.Expiry"];
    private static readonly string[] CollapsibleAreas =
        ["Card.Description", "Card.Tags", "Card.Expiry", "Card.DeadlineExpired", "Card.ReminderExpired"];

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

    [TestMethod, TestCategory("Wpf")]
    public void EmptyAreas_AreCollapsed()
    {
        using var fixture = BacklogFixture.Create(Today);
        fixture.Seed(Item.Create("Title only", "", Today));
        var page = fixture.NewPage();

        WpfTestHost.Run(() =>
        {
            var view = new BacklogPageView { DataContext = page };
            var window = WpfTestHost.Show(view);
            try
            {
                var card = Cards(view).Single();
                foreach (var id in CollapsibleAreas)
                {
                    var element = WpfTestHost.Find<UIElement>(card, id);
                    Assert.IsFalse(element.IsVisible, id + " is not shown while empty");
                }

                foreach (var id in CollapsedAreaRoots)
                {
                    var area = WpfTestHost.Find<FrameworkElement>(card, id);
                    Assert.AreEqual(Visibility.Collapsed, area.Visibility, id);
                    Assert.AreEqual(0, area.ActualHeight, id + " takes no space while empty");
                }

                Assert.IsTrue(WpfTestHost.Exists(card, "Card.Title"));
                Assert.IsTrue(WpfTestHost.Exists(card, "Card.Toggle"));
            }
            finally
            {
                window.Close();
            }
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void TagsAndDescription_RenderWhenTheItemHasThem()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = Item.Create("Tagged", "some words", Today);
        item.Tags = ["home", "work"];
        fixture.Seed(item);
        var page = fixture.NewPage();

        WpfTestHost.Run(() =>
        {
            var view = new BacklogPageView { DataContext = page };
            var window = WpfTestHost.Show(view);
            try
            {
                var card = Cards(view).Single();
                Assert.IsTrue(WpfTestHost.Exists(card, "Card.Description"));
                Assert.IsTrue(WpfTestHost.Exists(card, "Card.Tags"));
                Assert.IsFalse(WpfTestHost.Exists(card, "Card.Expiry"), "no expired date, no expiry area");
                var tags = WpfTestHost.Find<ItemsControl>(card, "Card.Tags");
                Assert.AreEqual(2, tags.Items.Count);
            }
            finally
            {
                window.Close();
            }
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void ExpiredDeadline_RendersThePeachPill()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = Item.Create("Due", "", Today);
        item.Deadline = Today;
        fixture.Seed(item);
        var page = fixture.NewPage();

        WpfTestHost.Run(() =>
        {
            var view = new BacklogPageView { DataContext = page };
            var window = WpfTestHost.Show(view);
            try
            {
                var card = Cards(view).Single();
                var text = WpfTestHost.Find<TextBlock>(card, "Card.DeadlineExpired");
                Assert.IsTrue(text.IsVisible);
                StringAssert.StartsWith(text.Text, "Deadline ");
                Assert.IsFalse(WpfTestHost.Exists(card, "Card.ReminderExpired"));

                var pill = (Border)Ancestor<Border>(text);
                Assert.AreEqual(Color.FromRgb(0xFD, 0xE8, 0xDC), ((SolidColorBrush)pill.Background).Color);
            }
            finally
            {
                window.Close();
            }
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void Description_IsLimitedToTwoLines()
    {
        using var fixture = BacklogFixture.Create(Today);
        var words = string.Concat(Enumerable.Repeat("lorem ipsum ", 50)).TrimEnd();
        fixture.Seed(Item.Create("Long", words, Today));
        var page = fixture.NewPage();

        WpfTestHost.Run(() =>
        {
            var view = new BacklogPageView { DataContext = page };
            var window = WpfTestHost.Show(view);
            try
            {
                var card = Cards(view).Single();
                var description = WpfTestHost.Find<TextBlock>(card, "Card.Description");
                var limit = (double)view.FindResource("Size.DescriptionMaxHeight");
                var line = (double)view.FindResource("Size.DescriptionLineHeight");

                Assert.IsTrue(words.Length >= 500, "a Description far longer than two lines");
                Assert.IsTrue(description.ActualHeight <= limit, $"height {description.ActualHeight} is within {limit}");
                Assert.IsTrue(description.ActualHeight >= 2 * line, "it uses its two lines");
                Assert.AreEqual(words, description.ToolTip, "the tooltip carries the full text");
                Assert.AreEqual(TextTrimming.CharacterEllipsis, description.TextTrimming);
            }
            finally
            {
                window.Close();
            }
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void Title_IsOneLineWithEllipsis()
    {
        using var fixture = BacklogFixture.Create(Today);
        fixture.Seed(
            Item.Create("Short", "", Today),
            Item.Create(string.Concat(Enumerable.Repeat("a very long title ", 40)), "", Today));
        var page = fixture.NewPage();

        WpfTestHost.Run(() =>
        {
            var view = new BacklogPageView { DataContext = page };
            var window = WpfTestHost.Show(view);
            try
            {
                var cards = Cards(view);
                var shortTitle = WpfTestHost.Find<TextBlock>(cards[0], "Card.Title");
                var longTitle = WpfTestHost.Find<TextBlock>(cards[1], "Card.Title");

                Assert.AreEqual(shortTitle.ActualHeight, longTitle.ActualHeight, "the long Title is still one line");
                Assert.AreEqual(TextTrimming.CharacterEllipsis, longTitle.TextTrimming);
                Assert.AreEqual(TextWrapping.NoWrap, longTitle.TextWrapping);
                Assert.AreEqual(FontWeights.SemiBold, longTitle.FontWeight);
            }
            finally
            {
                window.Close();
            }
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void TwoIdenticalCards_AreSeparateCards()
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = fixture.Seed(Item.Create("Same", "same text", Today), Item.Create("Same", "same text", Today));
        var page = fixture.NewPage();

        WpfTestHost.Run(() =>
        {
            var view = new BacklogPageView { DataContext = page };
            var window = WpfTestHost.Show(view);
            try
            {
                var cards = Cards(view);
                Assert.AreEqual(2, cards.Count);

                WpfTestHost.Click(WpfTestHost.Find<Button>(cards[0], "Card.Toggle"));

                Assert.AreEqual(ItemStatus.Scheduled, fixture.Items.FindById(seeded[0].Id)!.Status);
                Assert.AreEqual(ItemStatus.Open, fixture.Items.FindById(seeded[1].Id)!.Status);
                Assert.AreEqual(Color.FromRgb(0xFF, 0xF4, 0xD6), BackgroundOf(cards[0]));
                Assert.AreEqual(Color.FromRgb(0xFF, 0xFF, 0xFF), BackgroundOf(cards[1]));
            }
            finally
            {
                window.Close();
            }
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void HoverShadow_IsHiddenUntilTheCardIsHovered_AndFadesInOverTheFastDuration()
    {
        using var fixture = BacklogFixture.Create(Today);
        fixture.Seed(Item.Create("Hover me", "", Today));
        var page = fixture.NewPage();

        WpfTestHost.Run(() =>
        {
            var view = new BacklogPageView { DataContext = page };
            var window = WpfTestHost.Show(view);
            try
            {
                var card = Cards(view).Single();
                var shadow = (Border)card.FindName("HoverShadow");
                Assert.AreEqual(0, shadow.Opacity, "idle");

                card.RaiseEvent(new System.Windows.Input.MouseEventArgs(System.Windows.Input.Mouse.PrimaryDevice, 0)
                {
                    RoutedEvent = System.Windows.Input.Mouse.MouseEnterEvent,
                });
                var raised = false;
                for (var attempt = 0; attempt < 200 && !raised; attempt++)
                {
                    WpfTestHost.DoEvents();
                    raised = shadow.Opacity > 0;
                    Thread.Sleep(15);
                }

                Assert.IsTrue(raised, "the lifted shadow fades in on hover");
                Assert.IsNotNull(shadow.Effect, "the shadow layer carries the hover elevation");
            }
            finally
            {
                window.Close();
            }
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void DoubleClickOnTheBody_OpensTheItem()
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = fixture.Seed(Item.Create("First", "with a description", Today), Item.Create("Second", "other", Today));
        var page = fixture.NewPage();
        var opened = new List<Guid>();
        fixture.Navigator.ItemOpenRequested += (_, id) => opened.Add(id);
        var before = fixture.StoreSnapshot();

        WpfTestHost.Run(() =>
        {
            var view = new BacklogPageView { DataContext = page };
            var window = WpfTestHost.Show(view);
            try
            {
                Foreground.Ensure(window);
                var second = Cards(view)[1];

                DoubleClick(WpfTestHost.Find<TextBlock>(second, "Card.Description"));

                Assert.AreEqual(seeded[1].Id, opened.Single());

                opened.Clear();
                DoubleClick((Border)second.FindName("CardRoot"));
                Assert.AreEqual(seeded[1].Id, opened.Single(), "the empty part of the body opens it too");
            }
            finally
            {
                window.Close();
            }
        });

        Assert.AreEqual(before, fixture.StoreSnapshot(), "opening changes nothing");
    }

    [TestMethod, TestCategory("Wpf")]
    public void SingleClickOnTheBody_DoesNotOpenTheItem()
    {
        using var fixture = BacklogFixture.Create(Today);
        fixture.Seed(Item.Create("First", "text", Today));
        var page = fixture.NewPage();
        var opened = new List<Guid>();
        fixture.Navigator.ItemOpenRequested += (_, id) => opened.Add(id);

        WpfTestHost.Run(() =>
        {
            var view = new BacklogPageView { DataContext = page };
            var window = WpfTestHost.Show(view);
            try
            {
                DoubleClick(WpfTestHost.Find<TextBlock>(Cards(view)[0], "Card.Title"), clickCount: 1);

                Assert.AreEqual(0, opened.Count);
            }
            finally
            {
                window.Close();
            }
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void DoubleClickOnTheStatusButton_DoesNotOpenTheItem()
    {
        using var fixture = BacklogFixture.Create(Today);
        fixture.Seed(Item.Create("First", "text", Today));
        var page = fixture.NewPage();
        var opened = new List<Guid>();
        fixture.Navigator.ItemOpenRequested += (_, id) => opened.Add(id);

        WpfTestHost.Run(() =>
        {
            var view = new BacklogPageView { DataContext = page };
            var window = WpfTestHost.Show(view);
            try
            {
                DoubleClick(WpfTestHost.Find<Button>(Cards(view)[0], "Card.Toggle"));

                Assert.AreEqual(0, opened.Count, "a card control keeps its own action");
            }
            finally
            {
                window.Close();
            }
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void DoubleClickOnTheTitleOfACardWithoutDescription_OpensTheItem()
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = fixture.Seed(Item.Create("Only a title", "", Today));
        var page = fixture.NewPage();
        var opened = new List<Guid>();
        fixture.Navigator.ItemOpenRequested += (_, id) => opened.Add(id);

        WpfTestHost.Run(() =>
        {
            var view = new BacklogPageView { DataContext = page };
            var window = WpfTestHost.Show(view);
            try
            {
                DoubleClick(WpfTestHost.Find<TextBlock>(Cards(view)[0], "Card.Title"));

                Assert.AreEqual(seeded[0].Id, opened.Single());
            }
            finally
            {
                window.Close();
            }
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void DoubleClickOnTheGrip_DoesNotOpenTheItem()
    {
        using var fixture = BacklogFixture.Create(Today);
        fixture.Seed(Item.Create("First", "text", Today));
        var page = fixture.NewPage();
        var opened = new List<Guid>();
        fixture.Navigator.ItemOpenRequested += (_, id) => opened.Add(id);

        WpfTestHost.Run(() =>
        {
            var view = new BacklogPageView { DataContext = page };
            var window = WpfTestHost.Show(view);
            try
            {
                DoubleClick(WpfTestHost.Find<System.Windows.Controls.Primitives.Thumb>(Cards(view)[0], "Card.Grip"));

                Assert.AreEqual(0, opened.Count, "the grip keeps its own gesture");
            }
            finally
            {
                window.Close();
            }
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void Grip_IsNotFocusable_AndShowsTheMoveCursor()
    {
        using var fixture = BacklogFixture.Create(Today);
        fixture.Seed(Item.Create("First", "text", Today));
        var page = fixture.NewPage();

        WpfTestHost.Run(() =>
        {
            var view = new BacklogPageView { DataContext = page };
            var window = WpfTestHost.Show(view);
            try
            {
                var grip = WpfTestHost.Find<System.Windows.Controls.Primitives.Thumb>(Cards(view)[0], "Card.Grip");

                Assert.IsFalse(grip.Focusable, "manual ordering has no keyboard path (D-14)");
                Assert.AreEqual(Cursors.SizeAll, grip.Cursor);
                Assert.AreEqual("Grip handle", System.Windows.Automation.AutomationProperties.GetName(grip));
            }
            finally
            {
                window.Close();
            }
        });
    }

    // D-12: the grip is always visible at low contrast and brightens under the mouse.
    [TestMethod, TestCategory("Wpf")]
    public void Grip_RestsAtLowContrast_AndBrightensOnHover()
    {
        using var fixture = BacklogFixture.Create(Today);
        fixture.Seed(Item.Create("First", "text", Today));
        var page = fixture.NewPage();

        WpfTestHost.Run(() =>
        {
            var view = new BacklogPageView { DataContext = page };
            var window = WpfTestHost.Show(view);
            try
            {
                var grip = WpfTestHost.Find<System.Windows.Controls.Primitives.Thumb>(Cards(view)[0], "Card.Grip");
                var rest = (double)view.FindResource("Opacity.GripRest");
                Assert.IsTrue(grip.IsVisible, "always visible");
                Assert.AreEqual(rest, grip.Opacity, "faint at rest");

                grip.RaiseEvent(new System.Windows.Input.MouseEventArgs(Mouse.PrimaryDevice, 0) { RoutedEvent = Mouse.MouseEnterEvent });
                var brightened = false;
                for (var attempt = 0; attempt < 200 && !brightened; attempt++)
                {
                    WpfTestHost.DoEvents();
                    brightened = grip.Opacity >= 1;
                    Thread.Sleep(15);
                }

                Assert.IsTrue(brightened, "the grip brightens on hover");

                grip.RaiseEvent(new System.Windows.Input.MouseEventArgs(Mouse.PrimaryDevice, 0) { RoutedEvent = Mouse.MouseLeaveEvent });
                var dimmed = false;
                for (var attempt = 0; attempt < 200 && !dimmed; attempt++)
                {
                    WpfTestHost.DoEvents();
                    dimmed = grip.Opacity <= rest;
                    Thread.Sleep(15);
                }

                Assert.IsTrue(dimmed, "and fades back when the mouse leaves");
            }
            finally
            {
                window.Close();
            }
        });
    }

    // Raises a left MouseDown the way the input system does for a double-click: the click count is set on the event.
    private static void DoubleClick(IInputElement target, int clickCount = 2)
    {
        var args = new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left)
        {
            RoutedEvent = Mouse.MouseDownEvent,
            Source = target,
        };
        typeof(MouseButtonEventArgs).GetProperty(nameof(MouseButtonEventArgs.ClickCount))!.SetValue(args, clickCount);
        target.RaiseEvent(args);
        WpfTestHost.DoEvents();
    }

    private static T Ancestor<T>(DependencyObject start) where T : DependencyObject
    {
        for (var node = VisualTreeHelper.GetParent(start); node is not null; node = VisualTreeHelper.GetParent(node))
        {
            if (node is T found)
            {
                return found;
            }
        }

        throw new InvalidOperationException($"No {typeof(T).Name} ancestor.");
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
