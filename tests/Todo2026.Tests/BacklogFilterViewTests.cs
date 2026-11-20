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

    // ----- "#" suggestions in the field (Filter BACKLOG 1a, BKLG-12, research Pitfall 11) -----

    private static readonly string[] WebThenWork = ["Web", "work"];
    private static readonly string[] HomeWebWork = ["home", "Web", "work"];
    private static readonly string[] WeeklyReportOnly = ["Weekly report"];

    // TAGs work, Web and home; only "Weekly report" carries Web.
    private static BacklogFixture SuggestionFixture()
    {
        var fixture = BacklogFixture.Create(Today);
        fixture.SeedTag("work", Lavender);
        fixture.SeedTag("Web", Indigo);
        fixture.SeedTag("home", Lavender);
        var report = Item.Create("Weekly report", "status", Today);
        report.Tags = ["Web"];
        fixture.Seed(Item.Create("Pay rent", "", Today), report, Item.Create("Groceries", "", Today));
        return fixture;
    }

    // Gives the field the keyboard focus the way the USER does (the popup shows only while it has it).
    private static TextBox FocusedFilterBox(BacklogPageView view, Window window)
    {
        window.Activate();
        var box = WpfTestHost.Find<TextBox>(view, "Backlog.Filter");
        box.Focus();
        Keyboard.Focus(box);
        WpfTestHost.DoEvents();
        Assert.IsTrue(box.IsKeyboardFocused, "the filter field has the keyboard focus (desktop-dependent: rerun once on an in-use desktop)");
        return box;
    }

    // Types the text with the caret at its end, like the keyboard does.
    private static void TypeInto(TextBox box, string text)
    {
        box.Text = text;
        box.CaretIndex = text.Length;
        WpfTestHost.DoEvents();
    }

    private static List<Button> SuggestionButtons(DependencyObject root)
    {
        var found = new List<Button>();
        Collect(root, found);
        return found;

        static void Collect(DependencyObject node, List<Button> into)
        {
            if (node is Button button && System.Windows.Automation.AutomationProperties.GetAutomationId(button) == "TagSuggestions.Item")
            {
                into.Add(button);
            }

            var count = System.Windows.Media.VisualTreeHelper.GetChildrenCount(node);
            for (var i = 0; i < count; i++)
            {
                Collect(System.Windows.Media.VisualTreeHelper.GetChild(node, i), into);
            }

            if (node is System.Windows.Controls.Primitives.Popup { IsOpen: true, Child: { } content })
            {
                Collect(content, into);
            }
        }
    }

    private static string[] Suggested(BacklogPageView view) =>
        [.. SuggestionButtons(view).Select(button => System.Windows.Automation.AutomationProperties.GetName(button))];

    [TestMethod, TestCategory("Wpf")]
    public void HashAndLetters_OpenTheSharedPopup_WithTheMatchingTags_AndTheFieldKeepsTheFocus()
    {
        using var fixture = SuggestionFixture();
        var page = fixture.NewPage();

        WpfTestHost.Run(() =>
        {
            var view = new BacklogPageView { DataContext = page };
            var window = WpfTestHost.Show(view);
            try
            {
                var box = FocusedFilterBox(view, window);
                Assert.IsFalse(WpfTestHost.Exists(view, "TagSuggestions.List"), "no list before a token is typed");

                TypeInto(box, "report #w");

                Assert.IsTrue(WpfTestHost.Exists(view, "TagSuggestions.List"));
                CollectionAssert.AreEqual(WebThenWork, Suggested(view), "TAGs starting with 'w', ignoring case");
                Assert.IsTrue(box.IsKeyboardFocused, "the popup never takes the keyboard focus");
                CollectionAssert.AreEqual(Everything, CardTitles(view), "typing filters nothing");
            }
            finally
            {
                window.Close();
            }
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void DownThenEnter_CompletesTheToken_WithoutFiltering_AndTheNextEnterFilters()
    {
        using var fixture = SuggestionFixture();
        var page = fixture.NewPage();
        var before = fixture.StoreSnapshot();

        WpfTestHost.Run(() =>
        {
            var view = new BacklogPageView { DataContext = page };
            var window = WpfTestHost.Show(view);
            try
            {
                var box = FocusedFilterBox(view, window);
                TypeInto(box, "report #w");

                WpfTestHost.PressKey(box, Key.Down);
                var highlighted = SuggestionButtons(view).Where(button => System.Windows.Automation.AutomationProperties.GetItemStatus(button) == "Highlighted").ToList();
                Assert.AreEqual(1, highlighted.Count);
                Assert.AreEqual("Web", System.Windows.Automation.AutomationProperties.GetName(highlighted[0]));

                WpfTestHost.PressKey(box, Key.Enter);

                Assert.AreEqual("report #Web ", box.Text);
                Assert.AreEqual(box.Text.Length, box.CaretIndex, "the caret ends after the completed token");
                CollectionAssert.AreEqual(Everything, CardTitles(view), "completing the token does not filter");
                Assert.IsFalse(WpfTestHost.Exists(view, "TagSuggestions.List"), "the list closes");

                WpfTestHost.PressKey(box, Key.Enter);

                CollectionAssert.AreEqual(WeeklyReportOnly, CardTitles(view), "the next Enter filters");
            }
            finally
            {
                window.Close();
            }
        });

        Assert.AreEqual(before, fixture.StoreSnapshot(), "suggestions and filtering write nothing");
    }

    [TestMethod, TestCategory("Wpf")]
    public void ClickingASuggestion_CompletesTheTokenTheSameWay_AndTheFieldKeepsTheFocus()
    {
        using var fixture = SuggestionFixture();
        var page = fixture.NewPage();

        WpfTestHost.Run(() =>
        {
            var view = new BacklogPageView { DataContext = page };
            var window = WpfTestHost.Show(view);
            try
            {
                var box = FocusedFilterBox(view, window);
                TypeInto(box, "#wo");
                var item = SuggestionButtons(view).Single();
                Assert.AreEqual("work", System.Windows.Automation.AutomationProperties.GetName(item));

                WpfTestHost.Click(item);

                Assert.AreEqual("#work ", box.Text);
                Assert.AreEqual(box.Text.Length, box.CaretIndex);
                Assert.IsTrue(box.IsKeyboardFocused);
                CollectionAssert.AreEqual(Everything, CardTitles(view), "a click completes, it does not filter");
                Assert.IsFalse(WpfTestHost.Exists(view, "TagSuggestions.List"));
            }
            finally
            {
                window.Close();
            }
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void AHashAlone_ListsEveryTag_AndACSharpWordListsNothing()
    {
        using var fixture = SuggestionFixture();
        var page = fixture.NewPage();

        WpfTestHost.Run(() =>
        {
            var view = new BacklogPageView { DataContext = page };
            var window = WpfTestHost.Show(view);
            try
            {
                var box = FocusedFilterBox(view, window);

                TypeInto(box, "#");
                CollectionAssert.AreEqual(HomeWebWork, Suggested(view));

                TypeInto(box, "C#");
                Assert.IsFalse(WpfTestHost.Exists(view, "TagSuggestions.List"), "a # inside a word is no token");
            }
            finally
            {
                window.Close();
            }
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void TextWithNoTokenAtTheCaret_ClosesTheList()
    {
        using var fixture = SuggestionFixture();
        var page = fixture.NewPage();

        WpfTestHost.Run(() =>
        {
            var view = new BacklogPageView { DataContext = page };
            var window = WpfTestHost.Show(view);
            try
            {
                var box = FocusedFilterBox(view, window);
                TypeInto(box, "#w");
                Assert.IsTrue(WpfTestHost.Exists(view, "TagSuggestions.List"));

                TypeInto(box, "#w ");
                Assert.IsFalse(WpfTestHost.Exists(view, "TagSuggestions.List"), "the caret left the token");

                TypeInto(box, "#w x");
                Assert.IsFalse(WpfTestHost.Exists(view, "TagSuggestions.List"));
            }
            finally
            {
                window.Close();
            }
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void UpAndDown_AreMovedToTheHighlightOnlyWhileTheListIsOpen()
    {
        using var fixture = SuggestionFixture();
        var page = fixture.NewPage();

        WpfTestHost.Run(() =>
        {
            var view = new BacklogPageView { DataContext = page };
            var window = WpfTestHost.Show(view);
            try
            {
                var box = FocusedFilterBox(view, window);
                TypeInto(box, "report");

                Assert.IsFalse(PreviewKeyHandled(box, Key.Down), "list closed: Down keeps its native meaning");
                Assert.IsFalse(PreviewKeyHandled(box, Key.Up));

                TypeInto(box, "report #w");
                Assert.IsTrue(PreviewKeyHandled(box, Key.Down), "list open: Down moves the highlight");
                Assert.IsTrue(PreviewKeyHandled(box, Key.Up));
            }
            finally
            {
                window.Close();
            }
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void ThePopup_ShowsOnlyWhileTheFieldHasTheKeyboardFocus()
    {
        using var fixture = SuggestionFixture();
        var page = fixture.NewPage();

        WpfTestHost.Run(() =>
        {
            var view = new BacklogPageView { DataContext = page };
            var window = WpfTestHost.Show(view);
            try
            {
                var box = FocusedFilterBox(view, window);
                TypeInto(box, "#w");
                Assert.IsTrue(WpfTestHost.Exists(view, "TagSuggestions.List"));

                Keyboard.Focus(WpfTestHost.Find<Button>(view, "Backlog.NewItem"));
                WpfTestHost.DoEvents();
                Assert.IsFalse(WpfTestHost.Exists(view, "TagSuggestions.List"), "focus left the field");

                Keyboard.Focus(box);
                WpfTestHost.DoEvents();
                Assert.IsTrue(WpfTestHost.Exists(view, "TagSuggestions.List"), "focus is back in the field");
            }
            finally
            {
                window.Close();
            }
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void Esc_WithTheListOpen_ClosesOnlyThePopup_AndTheNextEscClearsTheFilter()
    {
        using var fixture = SuggestionFixture();
        var page = fixture.NewPage();

        WpfTestHost.Run(() =>
        {
            var view = new BacklogPageView { DataContext = page };
            var window = WpfTestHost.Show(view);
            try
            {
                var box = FocusedFilterBox(view, window);
                TypeInto(box, "pay rent");
                WpfTestHost.PressKey(box, Key.Enter);
                CollectionAssert.AreEqual(PayRentOnly, CardTitles(view));

                TypeInto(box, "pay rent #w");
                Assert.IsTrue(WpfTestHost.Exists(view, "TagSuggestions.List"));

                WpfTestHost.PressKey(box, Key.Escape);

                Assert.IsFalse(WpfTestHost.Exists(view, "TagSuggestions.List"), "the first Esc closes the list");
                Assert.AreEqual("pay rent #w", box.Text, "the text is kept");
                CollectionAssert.AreEqual(PayRentOnly, CardTitles(view), "the filter state is kept");
                Assert.IsTrue(box.IsKeyboardFocused);

                TypeInto(box, "pay rent #wo");
                Assert.IsTrue(WpfTestHost.Exists(view, "TagSuggestions.List"), "typing on reopens it");

                WpfTestHost.PressKey(box, Key.Escape);
                WpfTestHost.PressKey(box, Key.Escape);

                Assert.AreEqual("", box.Text, "the next Esc clears the filter");
                CollectionAssert.AreEqual(Everything, CardTitles(view));
            }
            finally
            {
                window.Close();
            }
        });
    }

    // True when a PreviewKeyDown of the key on the target is handled (what the USER's key press would do before the field sees it).
    private static bool PreviewKeyHandled(TextBox target, Key key)
    {
        var source = PresentationSource.FromVisual(target)!;
        var preview = new KeyEventArgs(Keyboard.PrimaryDevice, source, 0, key) { RoutedEvent = Keyboard.PreviewKeyDownEvent };
        target.RaiseEvent(preview);
        WpfTestHost.DoEvents();
        return preview.Handled;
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
