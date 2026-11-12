using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Todo2026.App.Views;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

// The BACKLOG view reacting to a reveal request: scroll the card into view, then a brief soft highlight (D-17).
[TestClass]
public sealed class BacklogPageViewTests
{
    private static readonly DateOnly Today = new(2026, 11, 10);

    [TestMethod, TestCategory("Wpf")]
    public void Reveal_ScrollsTheCardIntoView_AndStartsTheHighlight()
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = fixture.Seed(Enumerable.Range(1, 30).Select(i => "Item " + i).ToArray());
        var page = fixture.NewPage();

        WpfTestHost.Run(() =>
        {
            var view = new BacklogPageView { DataContext = page };
            var window = WpfTestHost.Show(view, 1000, 500);
            try
            {
                var scroll = WpfTestHost.Find<ScrollViewer>(view, "Backlog.Scroll");
                var list = (ItemsControl)view.FindName("CardList");
                Assert.AreEqual(0, scroll.VerticalOffset, "the list starts at the top");

                page.Reveal(seeded[^1].Id);
                WpfTestHost.DoEvents();

                Assert.IsTrue(scroll.VerticalOffset > 0, $"scrolled, offset {scroll.VerticalOffset}");
                var container = (FrameworkElement)list.ItemContainerGenerator.ContainerFromItem(page.Items[^1])!;
                var inViewport = container.TransformToAncestor(scroll)
                    .TransformBounds(new Rect(0, 0, container.ActualWidth, container.ActualHeight));
                Assert.IsTrue(
                    inViewport.IntersectsWith(new Rect(0, 0, scroll.ViewportWidth, scroll.ViewportHeight)),
                    $"the card is inside the viewport: {inViewport}");

                var overlay = FindOverlay(container);
                Assert.IsNotNull(overlay, "the card has a HighlightOverlay");
                Assert.IsTrue(WaitFor(() => overlay.Opacity > 0), "the highlight started");
            }
            finally
            {
                window.Close();
            }
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void ReplacedViewModel_StopsRevealing()
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = fixture.Seed(Enumerable.Range(1, 30).Select(i => "Item " + i).ToArray());
        var first = fixture.NewPage();
        var second = fixture.NewPage();

        WpfTestHost.Run(() =>
        {
            var view = new BacklogPageView { DataContext = first };
            var window = WpfTestHost.Show(view, 1000, 500);
            try
            {
                var scroll = WpfTestHost.Find<ScrollViewer>(view, "Backlog.Scroll");
                view.DataContext = second;
                WpfTestHost.DoEvents();

                first.Reveal(seeded[^1].Id);
                WpfTestHost.DoEvents();

                Assert.AreEqual(0, scroll.VerticalOffset, "the old view model no longer drives the view");
            }
            finally
            {
                window.Close();
            }
        });
    }

    private static FrameworkElement? FindOverlay(DependencyObject root)
    {
        if (root is FrameworkElement { Name: "HighlightOverlay" } found)
        {
            return found;
        }

        var count = VisualTreeHelper.GetChildrenCount(root);
        for (var i = 0; i < count; i++)
        {
            var match = FindOverlay(VisualTreeHelper.GetChild(root, i));
            if (match is not null)
            {
                return match;
            }
        }

        return null;
    }

    // The highlight is an animation, so give the dispatcher a few frames; the whole glow lasts well over half a second.
    private static bool WaitFor(Func<bool> condition)
    {
        for (var attempt = 0; attempt < 30; attempt++)
        {
            WpfTestHost.DoEvents();
            if (condition())
            {
                return true;
            }

            Thread.Sleep(15);
        }

        return false;
    }
}
