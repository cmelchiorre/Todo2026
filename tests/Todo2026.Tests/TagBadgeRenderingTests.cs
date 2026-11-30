using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Media;
using Todo2026.App.ViewModels;
using Todo2026.App.Views;
using Todo2026.Core.Domain;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

// UI-05, P4-08: one shared style renders any TAG readably, and a TAG name with no TAG neutrally.
[TestClass]
public sealed class TagBadgeRenderingTests
{
    [TestMethod, TestCategory("Wpf")]
    public void DarkTagColor_GetsTheTagBackground_AndTheSurfaceRaisedText()
    {
        WpfTestHost.Run(() =>
        {
            Render(new TagBadgeViewModel("work", "#2E3A6E"), badge =>
            {
                Assert.AreEqual(Color.FromRgb(0x2E, 0x3A, 0x6E), ColorOf(badge.Background));
                Assert.AreEqual(TokenColor("Brush.SurfaceRaised"), ColorOf(TextElement.GetForeground(badge)));
            });
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void LightTagColor_GetsTheTextPrimaryText()
    {
        WpfTestHost.Run(() =>
        {
            Render(new TagBadgeViewModel("home", "#E1F3E6"), badge =>
            {
                Assert.AreEqual(Color.FromRgb(0xE1, 0xF3, 0xE6), ColorOf(badge.Background));
                Assert.AreEqual(TokenColor("Brush.TextPrimary"), ColorOf(TextElement.GetForeground(badge)));
            });
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void MissingOrMalformedColor_RendersTheNeutralLavenderBadge()
    {
        WpfTestHost.Run(() =>
        {
            foreach (var color in new string?[] { null, "red", "#12", string.Empty })
            {
                Render(new TagBadgeViewModel("ghost", color), badge =>
                {
                    Assert.AreEqual(TokenColor("Brush.Pastel.Lavender"), ColorOf(badge.Background), $"background for '{color}'");
                    Assert.AreEqual(TokenColor("Brush.TextPrimary"), ColorOf(TextElement.GetForeground(badge)), $"text for '{color}'");
                });
            }
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void BackgroundConverter_ReturnsTheSameFrozenBrushForTheSameHex()
    {
        WpfTestHost.Run(() =>
        {
            var converter = Resource<TagBackgroundConverter>("Converter.TagBackground");

            var first = converter.Convert("#2E3A6E", typeof(Brush), null!, CultureInfo.InvariantCulture);
            var second = converter.Convert("#2e3a6e", typeof(Brush), null!, CultureInfo.InvariantCulture);

            Assert.IsInstanceOfType<SolidColorBrush>(first);
            Assert.AreSame(first, second);
            Assert.IsTrue(((Freezable)first!).IsFrozen);
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void Converters_NeverThrow_OnForeignInput()
    {
        WpfTestHost.Run(() =>
        {
            var background = Resource<IValueConverter>("Converter.TagBackground");
            var foreground = Resource<IValueConverter>("Converter.TagForeground");

            foreach (var value in new object?[] { null, 42, string.Empty, "#GGGGGG", "#12345678", DependencyProperty.UnsetValue })
            {
                Assert.IsNotNull(background.Convert(value, typeof(Brush), null!, CultureInfo.InvariantCulture), $"background for '{value}'");
                Assert.IsNotNull(foreground.Convert(value, typeof(Brush), null!, CultureInfo.InvariantCulture), $"foreground for '{value}'");
            }
        });
    }

    // ARCH-08, D-04: an archive card badge whose TAG name has no TAG renders on the neutral Color.Pastel.Lavender with the
    // TagContrast text color; no new color token exists for it.
    [TestMethod, TestCategory("Wpf")]
    public void ArchiveCard_BadgeOfAMissingTag_RendersTheNeutralLavenderBadge()
    {
        using var fixture = BacklogFixture.Create(ArchiveToday);
        InsertArchivedWithTags(fixture, "gone");
        using var page = fixture.NewArchivePage();

        WpfTestHost.Run(() =>
        {
            RenderArchiveCard(page.Items.Single(), badges =>
            {
                var badge = badges.Single();
                Assert.AreEqual(TokenColor("Brush.Pastel.Lavender"), ColorOf(badge.Background));
                Assert.AreEqual(TokenColor("Brush.TextPrimary"), ColorOf(TextElement.GetForeground(badge)));
            });
        });
    }

    // ARCH-08 adjacency and encoding edges: a carried name differing from an existing TAG only in case takes that TAG's color
    // (Tag.KeyOf), and the badge shows the name as the ITEM carries it.
    [TestMethod, TestCategory("Wpf")]
    public void ArchiveCard_BadgeOfACaseDifferentTag_TakesThatTagColor_AndKeepsTheCarriedName()
    {
        using var fixture = BacklogFixture.Create(ArchiveToday);
        fixture.SeedTag("work", "#2E3A6E");
        InsertArchivedWithTags(fixture, "WORK");
        using var page = fixture.NewArchivePage();

        WpfTestHost.Run(() =>
        {
            RenderArchiveCard(page.Items.Single(), badges =>
            {
                var badge = badges.Single();
                Assert.AreEqual(Color.FromRgb(0x2E, 0x3A, 0x6E), ColorOf(badge.Background));
                Assert.AreEqual(TokenColor("Brush.SurfaceRaised"), ColorOf(TextElement.GetForeground(badge)));
                Assert.AreEqual("WORK", ((TextBlock)badge.Child).Text);
            });
        });
    }

    // ARCH-08, D-04 on the read-only ITEM PAGE: a viewed ITEM whose TAG name has no TAG shows that badge on the neutral
    // Color.Pastel.Lavender, through the same badge style and converters as the archive card; an existing TAG keeps its color.
    [TestMethod, TestCategory("Wpf")]
    public void ViewedItemPage_BadgeOfAMissingTag_RendersTheNeutralLavenderBadge()
    {
        using var fixture = BacklogFixture.Create(ArchiveToday);
        fixture.SeedTag("work", "#2E3A6E");
        var item = InsertArchivedWithTags(fixture, "gone", "work");
        using var page = fixture.NewViewPage(item.Id);

        WpfTestHost.Run(() =>
        {
            var view = new ItemPageView { DataContext = page };
            var window = WpfTestHost.Show(view);
            try
            {
                var badges = BadgeTexts(view, "ItemPage.TagBadge")
                    .ToDictionary(text => text.Text, text => (Border)VisualTreeHelper.GetParent(VisualTreeHelper.GetParent(text)));
                Assert.AreEqual(2, badges.Count);
                Assert.AreEqual(TokenColor("Brush.Pastel.Lavender"), ColorOf(badges["gone"].Background), "no TAG: neutral");
                Assert.AreEqual(TokenColor("Brush.TextPrimary"), ColorOf(TextElement.GetForeground(badges["gone"])));
                Assert.AreEqual(Color.FromRgb(0x2E, 0x3A, 0x6E), ColorOf(badges["work"].Background), "an existing TAG keeps its color");
            }
            finally
            {
                window.Close();
            }
        });
    }

    private static readonly DateOnly ArchiveToday = new(2026, 11, 30);

    private static Item InsertArchivedWithTags(BacklogFixture fixture, params string[] tags)
    {
        var item = Item.Create("Archived", "", ArchiveToday);
        item.Status = ItemStatus.Archived;
        item.ArchivedDate = ArchiveToday;
        item.Tags = [.. tags];
        fixture.Items.Insert(item);
        return item;
    }

    // Shows one archive card in a real window and hands the rendered badge borders to the checks.
    private static void RenderArchiveCard(ArchiveCardViewModel card, Action<IReadOnlyList<Border>> check)
    {
        var view = new ArchiveCardView
        {
            DataContext = card,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
        };
        var window = WpfTestHost.Show(view, 600, 300);
        try
        {
            var badges = BadgeTexts(view, "Archive.Card.TagBadge").Select(text => (Border)VisualTreeHelper.GetParent(text)).ToList();
            check(badges);
        }
        finally
        {
            window.Close();
        }
    }

    private static IEnumerable<TextBlock> BadgeTexts(DependencyObject root, string automationId)
    {
        var count = VisualTreeHelper.GetChildrenCount(root);
        for (var i = 0; i < count; i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is TextBlock text && AutomationProperties.GetAutomationId(text) == automationId)
            {
                yield return text;
            }

            foreach (var nested in BadgeTexts(child, automationId))
            {
                yield return nested;
            }
        }
    }

    private static T Resource<T>(string key)
        where T : class
    {
        var resource = Application.Current.TryFindResource(key) as T;
        Assert.IsNotNull(resource, $"{key} is not defined");
        return resource;
    }

    // Shows one badge in a real window (a style is only applied to an element that is part of a tree), runs the checks, closes.
    private static void Render(TagBadgeViewModel viewModel, Action<Border> check)
    {
        var style = Application.Current.TryFindResource("Style.TagBadge") as Style;
        Assert.IsNotNull(style, "Style.TagBadge is not defined");

        var badge = new Border
        {
            Style = style,
            DataContext = viewModel,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
            Child = new TextBlock { Text = viewModel.Name },
        };
        var window = WpfTestHost.Show(badge, 300, 200);
        try
        {
            check(badge);
        }
        finally
        {
            window.Close();
        }
    }

    private static Color TokenColor(string brushKey) => ColorOf((Brush)Application.Current.FindResource(brushKey));

    private static Color ColorOf(Brush? brush)
    {
        Assert.IsInstanceOfType<SolidColorBrush>(brush);
        return ((SolidColorBrush)brush!).Color;
    }
}
