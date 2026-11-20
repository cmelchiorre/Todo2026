using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Media;
using Todo2026.App.ViewModels;
using Todo2026.App.Views;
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
