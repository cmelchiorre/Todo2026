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
