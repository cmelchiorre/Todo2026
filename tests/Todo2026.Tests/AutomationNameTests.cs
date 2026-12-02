using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Input;
using Todo2026.App.ViewModels;
using Todo2026.App.Views;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

// D-29, UI-07, ARCH-01: every dynamic list of the app exposes its items to UI Automation by their own name (TAG name, LINK
// caption, ITEM Title - never the view-model type name), and a new item is among the list's automation children at once, with
// no raw-view walk and no manual reset. The tests read the children of the list's own automation peer, the way a client does.
[TestClass]
public sealed class AutomationNameTests
{
    private static readonly DateOnly Today = new(2026, 12, 2);

    // The names of the automation children of the list element with this automation id, read from a peer made at once (a client
    // that asked before would hold the same peer).
    private static string[] ChildNames(DependencyObject root, string automationId) =>
        ChildNames((UIElement)WpfTestHost.Find<DependencyObject>(root, automationId));

    private static string[] ChildNames(UIElement list)
    {
        var peer = UIElementAutomationPeer.CreatePeerForElement(list)
            ?? throw new InvalidOperationException("The list has no automation peer.");
        return [.. peer.GetChildren().Select(child => child.GetName())];
    }

    // Runs the body over a real ITEM PAGE view of one ITEM, with the TAGs "home", "work" and "errands" known to the store.
    private static void WithItemPage(Action<ItemPageViewModel, ItemPageView, TextBox> body)
    {
        using var fixture = BacklogFixture.Create(Today, new Random(7));
        fixture.SeedTag("home", "#FBF0B2");
        fixture.SeedTag("work", "#E3EBFB");
        fixture.SeedTag("errands", "#C5EBE6");
        var item = fixture.Seed("Pay rent")[0];
        using var page = fixture.NewItemPage(item.Id);

        WpfTestHost.Run(() =>
        {
            var view = new ItemPageView { DataContext = page };
            var window = WpfTestHost.Show(view);
            try
            {
                body(page, view, WpfTestHost.Find<TextBox>(view, "ItemPage.TagEntry"));
            }
            finally
            {
                window.Close();
            }
        });
    }

    private static void AssertNames(string[] actual, string because, params string[] expected) =>
        CollectionAssert.AreEqual(expected, actual, $"{because}: [{string.Join(" | ", actual)}]");

    private static void AddTag(ItemPageViewModel page, string name)
    {
        page.TagEntryText = name;
        page.CommitTagEntry();
        WpfTestHost.DoEvents();
    }

    // Tracer (D-29, Phase 4 finding): the badges of the ITEM PAGE tag bar are named by their TAG, and a badge added through the
    // entry, or removed, shows in the list's automation children at once.
    [TestMethod, TestCategory("Wpf")]
    public void TagBar_BadgesAreNamedByTheirTag_AndANewBadgeAppearsAtOnce()
    {
        WithItemPage((page, view, entry) =>
        {
            AddTag(page, "home");
            AddTag(page, "work");
            var list = WpfTestHost.Find<ItemsControl>(view, "ItemPage.Tags");
            var peer = UIElementAutomationPeer.CreatePeerForElement(list);
            string[] Names() => [.. peer.GetChildren().Select(child => child.GetName())];

            AssertNames(Names(), "the badges", "home", "work");

            entry.Text = "#errands";
            WpfTestHost.DoEvents();
            WpfTestHost.PressKey(entry, Key.Enter);
            WpfTestHost.DoEvents();

            AssertNames(Names(), "the new badge needs no reset by the client", "home", "work", "errands");

            page.RemoveTagCommand.Execute("home");
            WpfTestHost.DoEvents();

            AssertNames(Names(), "a removed badge leaves the children at once", "work", "errands");
            Assert.IsFalse(Names().Any(name => name.Contains("ViewModel", StringComparison.Ordinal)));
        });
    }
}
