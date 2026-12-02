using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Input;
using Todo2026.App.ViewModels;
using Todo2026.App.ViewModels.Dialogs;
using Todo2026.App.Views;
using Todo2026.Core.Domain;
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

    // A client's peer that stays alive across changes: the children are asked again after each change, with no reset by the test.
    private static Func<string[]> WatchChildren(DependencyObject root, string automationId)
    {
        var peer = UIElementAutomationPeer.CreatePeerForElement((UIElement)WpfTestHost.Find<DependencyObject>(root, automationId))
            ?? throw new InvalidOperationException("The list has no automation peer.");
        return () => [.. peer.GetChildren().Select(child => child.GetName())];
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

    // ---- LINK rows, the SETTINGS TAG list, both card lists and the card badges -----------------------------------------------

    private static LinkDialogViewModel LinkDialog(BacklogFixture fixture) =>
        fixture.Dialogs.Current as LinkDialogViewModel ?? throw new AssertFailedException("The link dialog is not open.");

    private static void AddLink(BacklogFixture fixture, ItemPageViewModel page, string caption, string target)
    {
        page.AddLinkCommand.Execute(null);
        var dialog = LinkDialog(fixture);
        dialog.Caption = caption;
        dialog.Target = target;
        dialog.ConfirmCommand.Execute(null);
        WpfTestHost.DoEvents();
    }

    // D-29 (Phase 5 finding): a LINK row is announced by its caption, never by the record text; a new row shows at once, and an
    // edited row takes the new caption.
    [TestMethod, TestCategory("Wpf")]
    public void LinkRows_AreNamedByTheirCaption_ANewRowAppearsAtOnce_AndAnEditedCaptionIsFollowed()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed("Pay rent")[0];
        using var page = fixture.NewItemPage(item.Id);

        WpfTestHost.Run(() =>
        {
            var view = new ItemPageView { DataContext = page };
            var window = WpfTestHost.Show(view);
            try
            {
                AddLink(fixture, page, "Docs", @"C:\docs");
                AddLink(fixture, page, "Site", "https://example.com");
                var names = WatchChildren(view, "ItemPage.LinkRows");

                AssertNames(names(), "the rows", "Docs", "Site");

                AddLink(fixture, page, "Wiki", "https://example.com/wiki");
                AssertNames(names(), "the new row", "Docs", "Site", "Wiki");

                page.EditLinkRowCommand.Execute(page.LinkRows[0]);
                var dialog = LinkDialog(fixture);
                dialog.Caption = "Docs 2";
                dialog.ConfirmCommand.Execute(null);
                WpfTestHost.DoEvents();
                AssertNames(names(), "the edited row", "Docs 2", "Site", "Wiki");
            }
            finally
            {
                window.Close();
            }
        });
    }

    // D-29: the TAG list of the SETTINGS PAGE is announced by TAG name in the alphabetical order of the list; a TAG that comes back
    // (Redo of its creation) shows at once and one that goes (Undo) leaves at once.
    [TestMethod, TestCategory("Wpf")]
    public void SettingsTagList_IsNamedByTagName_InListOrder_ARestoredTagAppearsAtOnce()
    {
        using var fixture = BacklogFixture.Create(Today);
        fixture.SeedTag("work", "#E3EBFB");
        fixture.SeedTag("Home", "#2E3A6E");
        using var page = SettingsTagListTests.NewPage(fixture);

        WpfTestHost.Run(() =>
        {
            var view = new SettingsPageView { DataContext = page };
            var window = WpfTestHost.Show(view);
            try
            {
                var names = WatchChildren(view, "Settings.Tags");
                AssertNames(names(), "the TAGs", "Home", "work");

                fixture.TagService.CreateOrRecolor("errands", "#C9D6F5");
                Assert.IsTrue(fixture.History.Undo());
                Assert.IsTrue(fixture.History.Redo());
                WpfTestHost.DoEvents();
                AssertNames(names(), "the created TAG", "errands", "Home", "work");

                Assert.IsTrue(fixture.History.Undo());
                WpfTestHost.DoEvents();
                AssertNames(names(), "the undone TAG is gone", "Home", "work");
            }
            finally
            {
                window.Close();
            }
        });
    }

    // D-29: the BACKLOG cards are announced by Title; a created ITEM shows at once and an archived one leaves at once.
    [TestMethod, TestCategory("Wpf")]
    public void BacklogCards_AreNamedByTitle_ANewCardAppearsAtOnce_AnArchivedOneLeaves()
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = fixture.Seed("Pay rent", "Call mum");
        var page = fixture.NewPage();

        WpfTestHost.Run(() =>
        {
            var view = new BacklogPageView { DataContext = page };
            var window = WpfTestHost.Show(view);
            try
            {
                var names = WatchChildren(view, "Backlog.Items");
                AssertNames(names(), "the cards", "Pay rent", "Call mum");

                fixture.Service.Create("Water plants", "");
                page.Refresh();
                WpfTestHost.DoEvents();
                AssertNames(names(), "the created card, first on the BACKLOG", "Water plants", "Pay rent", "Call mum");

                fixture.Service.Archive(seeded[0].Id);
                page.Refresh();
                WpfTestHost.DoEvents();
                AssertNames(names(), "the archived card is gone", "Water plants", "Call mum");
            }
            finally
            {
                window.Close();
            }
        });
    }

    // D-29, Pitfall 24, ARCH-01: the ARCHIVE list is virtualized, so only realized cards have automation children. A list of
    // three is fully realized: its children are the Titles; the total is counted on the view-model items.
    [TestMethod, TestCategory("Wpf")]
    public void ArchiveCards_AreNamedByTitle_ForTheRealizedCards()
    {
        using var fixture = BacklogFixture.Create(Today);
        foreach (var title in new[] { "Old rent", "Old call", "Old plants" })
        {
            var archived = Item.Create(title, "", new DateOnly(2026, 1, 1));
            archived.Status = ItemStatus.Archived;
            archived.ArchivedDate = new DateOnly(2026, 1, 2);
            fixture.Items.Insert(archived);
        }

        using var page = fixture.NewArchivePage();

        WpfTestHost.Run(() =>
        {
            var view = new ArchivePageView { DataContext = page };
            var window = WpfTestHost.Show(view, 1000, 900);
            try
            {
                Assert.AreEqual(3, page.Items.Count, "the total is counted on the view-model items");
                var names = ChildNames(view, "Archive.Cards");

                CollectionAssert.AreEquivalent(
                    page.Items.Select(card => card.Title).ToArray(), names, $"the realized cards: [{string.Join(" | ", names)}]");
            }
            finally
            {
                window.Close();
            }
        });
    }

    // D-29: the badge row of a BACKLOG card and of an ARCHIVE card is announced by TAG names.
    [TestMethod, TestCategory("Wpf")]
    public void CardBadgeRows_AreNamedByTagName_OnBothCardTypes()
    {
        using var fixture = BacklogFixture.Create(Today);
        fixture.SeedTag("a", "#E3EBFB");
        fixture.SeedTag("b", "#FBF0B2");
        var open = Item.Create("Pay rent", "", Today);
        open.Tags = ["a", "b"];
        fixture.Seed(open);
        var archived = Item.Create("Old rent", "", new DateOnly(2026, 1, 1));
        archived.Tags = ["a", "b"];
        archived.Status = ItemStatus.Archived;
        archived.ArchivedDate = new DateOnly(2026, 1, 2);
        fixture.Items.Insert(archived);
        var backlog = fixture.NewPage();
        using var archive = fixture.NewArchivePage();

        WpfTestHost.Run(() =>
        {
            var backlogView = new BacklogPageView { DataContext = backlog };
            var window = WpfTestHost.Show(backlogView);
            try
            {
                AssertNames(ChildNames(backlogView, "Card.Tags"), "the BACKLOG card badges", "a", "b");
            }
            finally
            {
                window.Close();
            }

            var archiveView = new ArchivePageView { DataContext = archive };
            window = WpfTestHost.Show(archiveView, 1000, 900);
            try
            {
                AssertNames(ChildNames(archiveView, "Archive.Card.Tags"), "the ARCHIVE card badges", "a", "b");
            }
            finally
            {
                window.Close();
            }
        });
    }
}
