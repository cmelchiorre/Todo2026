using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Todo2026.App.ViewModels;
using Todo2026.App.Views;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

// The tag bar of the ITEM PAGE (Add TAG to ITEM, ITEM-03, UI-05): the entry, the implicit creation of a TAG with an unused
// color, the badges, the page-history step and Save. Behavior is asserted on the view model; the real view has its own cases.
[TestClass]
public sealed class ItemPageTagBarTests
{
    private static readonly DateOnly Today = new(2026, 11, 10);
    private static readonly string[] Errands = ["errands"];

    private static string[] DraftTags(ItemPageViewModel page) => [.. page.Draft.Tags.Names];

    // ITEM-03 tracer: "#errands" + terminator creates the TAG with an unused color, shows its badge, Save stores it on the ITEM
    // and the BACKLOG card shows it.
    [TestMethod, TestCategory("Unit")]
    public void TypingAnUnknownName_CreatesTheTagWithAnUnusedColor_ShowsItsBadge_AndSaveStoresItOnTheItem()
    {
        using var fixture = BacklogFixture.Create(Today, new Random(7));
        fixture.SeedTag("Work", "#E3EBFB");
        var item = fixture.Seed("Pay rent")[0];
        using var page = fixture.NewItemPage(item.Id);
        var sessionSteps = fixture.History.UndoCount;

        page.TagEntryText = "#errands";
        page.CommitTagEntry();

        var created = fixture.Tags.FindByName("errands") ?? throw new AssertFailedException("The TAG was not created.");
        Assert.AreEqual("errands", created.Name);
        Assert.AreNotEqual("#E3EBFB", created.Color, "no other TAG uses the color");
        CollectionAssert.AreEqual(Errands, DraftTags(page));
        Assert.AreEqual(1, page.TagBadges.Count);
        Assert.AreEqual(new TagBadgeViewModel("errands", created.Color), page.TagBadges[0]);
        Assert.AreEqual("", page.TagEntryText, "the entry is empty again");
        Assert.AreEqual("Undo: Add tag 'errands'", page.History.UndoToolTip);
        Assert.AreEqual(sessionSteps, fixture.History.UndoCount, "the implicit creation is no session step");

        Assert.IsTrue(page.TrySave());

        var stored = fixture.Items.FindById(item.Id)!;
        CollectionAssert.AreEqual(Errands, stored.Tags);
        Assert.AreEqual(Today, stored.LastModifiedDate);
        Assert.AreEqual(sessionSteps, fixture.History.UndoCount, "Save leaves the session history as it was");

        var backlog = fixture.NewPage();
        var card = backlog.Items.Single();
        Assert.AreEqual(new TagBadgeViewModel("errands", created.Color), card.Badges.Single());
    }

    // The real view: the tag bar sits between the Description and the Contents; "#errands" and Space in the entry do the same.
    [TestMethod, TestCategory("Wpf")]
    public void TheTagBar_SitsBetweenDescriptionAndContents_AndSpaceInTheEntryAddsTheTag()
    {
        using var fixture = BacklogFixture.Create(Today, new Random(7));
        var item = fixture.Seed("Pay rent")[0];
        using var page = fixture.NewItemPage(item.Id);

        WpfTestHost.Run(() =>
        {
            var view = new ItemPageView { DataContext = page };
            var window = WpfTestHost.Show(view);
            try
            {
                var description = WpfTestHost.Find<TextBox>(view, "ItemPage.Description");
                var entry = WpfTestHost.Find<TextBox>(view, "ItemPage.TagEntry");
                var contents = WpfTestHost.Find<RichTextBox>(view, "ItemPage.Contents");
                double Top(FrameworkElement element) => element.TranslatePoint(new Point(0, 0), view).Y;
                Assert.IsTrue(Top(description) < Top(entry), "the tag bar is under the Description");
                Assert.IsTrue(Top(entry) < Top(contents), "the tag bar is above the Contents");
                Assert.AreEqual("#tag", entry.Tag, "the prompt is the label of EditItem.AddTag");

                entry.Focus();
                WpfTestHost.DoEvents();
                entry.Text = "#errands";
                WpfTestHost.DoEvents();
                WpfTestHost.PressKey(entry, Key.Space);

                Assert.AreEqual("", entry.Text, "the entry is empty again");
                Assert.IsNotNull(fixture.Tags.FindByName("errands"), "the TAG exists");
                CollectionAssert.AreEqual(Errands, DraftTags(page));
                var badge = WpfTestHost.Find<TextBlock>(view, "ItemPage.TagBadge");
                Assert.AreEqual("errands", badge.Text);
            }
            finally
            {
                window.Close();
            }
        });
    }
}
