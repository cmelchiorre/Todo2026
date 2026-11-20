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

    private static void AssertDraft(ItemPageViewModel page, params string[] expected) =>
        CollectionAssert.AreEqual(expected, DraftTags(page));

    private static void AssertDraftSuggestions(ItemPageViewModel page, params string[] expected) =>
        CollectionAssert.AreEqual(expected, page.Suggestions.Items.Select(item => item.Name).ToArray());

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

    private static (BacklogFixture Fixture, ItemPageViewModel Page) OpenPage(params (string Name, string Color)[] tags)
    {
        var fixture = BacklogFixture.Create(Today, new Random(7));
        foreach (var (name, color) in tags)
        {
            fixture.SeedTag(name, color);
        }

        var item = fixture.Seed("Pay rent")[0];
        return (fixture, fixture.NewItemPage(item.Id));
    }

    private static readonly (string, string)[] WorkAndWeb = [("Work", "#E3EBFB"), ("Web", "#C5EBE6"), ("Home", "#FBF0B2")];

    // Add TAG 3a, 4a: an existing TAG goes in under its own spelling and creates nothing; the same TAG again is no change.
    [TestMethod, TestCategory("Unit")]
    public void ATagThatExists_IsAddedUnderItsOwnName_AndAddingItAgainChangesNothing()
    {
        var (fixture, page) = OpenPage(("Work", "#E3EBFB"));
        using (fixture)
        using (page)
        {
            page.TagEntryText = "work";
            page.SelectSuggestionOrCommitCommand.Execute(null);

            AssertDraft(page, "Work");
            Assert.AreEqual(1, fixture.Tags.GetAll().Count, "nothing is created");
            Assert.AreEqual("", page.TagEntryText);
            Assert.AreEqual(1, page.PageUndoCount);

            page.TagEntryText = "#WORK";
            page.CommitTagEntry();

            AssertDraft(page, "Work");
            Assert.AreEqual(1, page.PageUndoCount, "no change, no step");
            Assert.AreEqual("", page.TagEntryText, "a name already on the ITEM also empties the entry");
        }
    }

    // Add TAG 4a and P4-06.
    [TestMethod, TestCategory("Unit")]
    public void ALoneHash_AddsNothingAndStaysInTheEntry_AndANameWithoutHash_IsTakenAsIfItHadOne()
    {
        var (fixture, page) = OpenPage();
        using (fixture)
        using (page)
        {
            page.TagEntryText = "#";
            page.CommitTagEntry();

            Assert.AreEqual(0, DraftTags(page).Length);
            Assert.AreEqual("#", page.TagEntryText, "the bar stays open");
            Assert.AreEqual(0, page.PageUndoCount);

            page.TagEntryText = "errands";
            page.CommitTagEntry();

            CollectionAssert.AreEqual(Errands, DraftTags(page));
            Assert.IsNotNull(fixture.Tags.FindByName("errands"));
        }
    }

    // Add TAG 3, 4: the suggestions follow the typed letters; Down + Enter or a click adds that TAG.
    [TestMethod, TestCategory("Unit")]
    public void Suggestions_ListTheTagsThatStartWithTheLetters_DownThenEnterAddsTheHighlighted_AClickAddsThatOne()
    {
        var (fixture, page) = OpenPage(WorkAndWeb);
        using (fixture)
        using (page)
        {
            page.TagEntryText = "#w";
            Assert.IsTrue(page.Suggestions.IsOpen);
            AssertDraftSuggestions(page, "Web", "Work");

            page.Suggestions.MoveHighlight(1);
            page.SelectSuggestionOrCommitCommand.Execute(null);

            AssertDraft(page, "Web");
            Assert.AreEqual("", page.TagEntryText);
            Assert.IsFalse(page.Suggestions.IsOpen);

            page.TagEntryText = "#";
            Assert.AreEqual(3, page.Suggestions.Items.Count, "a lone # lists every TAG");
            page.Suggestions.AcceptCommand.Execute("Work");

            AssertDraft(page, "Web", "Work");
            Assert.AreEqual("", page.TagEntryText);
            Assert.AreEqual(3, fixture.Tags.GetAll().Count, "no TAG was created");
        }
    }

    // P4-02, Add TAG 1a: Esc closes the list first, then cancels the entry; with nothing to cancel it is left to the page's Close.
    [TestMethod, TestCategory("Unit")]
    public void Esc_ClosesTheListFirst_ThenClearsTheEntry_AndIsUnavailableOnAnEmptyEntry()
    {
        var (fixture, page) = OpenPage(WorkAndWeb);
        using (fixture)
        using (page)
        {
            Assert.IsFalse(page.CancelTagEntryCommand.CanExecute(null), "an empty entry: Esc closes the page");

            page.TagEntryText = "#w";
            Assert.IsTrue(page.CancelTagEntryCommand.CanExecute(null));
            page.CancelTagEntryCommand.Execute(null);

            Assert.IsFalse(page.Suggestions.IsOpen, "the first Esc closes the list");
            Assert.AreEqual("#w", page.TagEntryText, "the text is kept");

            Assert.IsTrue(page.CancelTagEntryCommand.CanExecute(null));
            page.CancelTagEntryCommand.Execute(null);

            Assert.AreEqual("", page.TagEntryText, "the next Esc cancels the entry");
            Assert.AreEqual(0, DraftTags(page).Length, "nothing was added");
            Assert.IsFalse(page.CancelTagEntryCommand.CanExecute(null));
        }
    }

    // T-4-20: a name that fails TagRules is not added and creates nothing; the message stays until the entry changes.
    [TestMethod, TestCategory("Unit")]
    public void AnInvalidName_IsNotAdded_ShowsTheRulesMessage_UntilTheEntryChanges()
    {
        var (fixture, page) = OpenPage();
        using (fixture)
        using (page)
        {
            var tooLong = "#" + new string('a', 101);
            page.TagEntryText = tooLong;
            page.CommitTagEntry();

            Assert.AreEqual(Todo2026.Core.Tags.TagRules.NameTooLong, page.TagHint);
            Assert.IsTrue(page.HasTagHint);
            Assert.AreEqual(tooLong, page.TagEntryText);
            Assert.AreEqual(0, fixture.Tags.GetAll().Count);
            Assert.AreEqual(0, DraftTags(page).Length);

            page.TagEntryText = "ab\u0001c";
            Assert.AreEqual("", page.TagHint, "the hint goes with the change");
            page.CommitTagEntry();
            Assert.AreEqual(Todo2026.Core.Tags.TagRules.NoControlCharacters, page.TagHint);
            Assert.AreEqual(0, fixture.Tags.GetAll().Count);
        }
    }

    // P4-06: whitespace in pasted text ends each name; each complete piece is added in order, an unfinished last one stays.
    [TestMethod, TestCategory("Unit")]
    public void PastedText_WithWhitespace_AddsEachCompletePiece_InOrder_AndKeepsTheUnfinishedOne()
    {
        var (fixture, page) = OpenPage();
        using (fixture)
        using (page)
        {
            page.PasteTagText("#a b ");
            AssertDraft(page, "a", "b");
            Assert.AreEqual("", page.TagEntryText);

            page.PasteTagText("c #d");
            AssertDraft(page, "a", "b", "c");
            Assert.AreEqual("#d", page.TagEntryText, "the last piece is still being typed");
            Assert.AreEqual(3, fixture.Tags.GetAll().Count);
        }
    }

    // Add TAG Additional Information, D-OPEN-5, P4-11: the add is a page step; Undo and Redo restore the draft; the TAG stays.
    [TestMethod, TestCategory("Unit")]
    public void UndoOfTheAdd_RestoresTheDraft_AndLeavesTheTagInTheGlobalSet_RedoAddsItAgain()
    {
        var (fixture, page) = OpenPage();
        using (fixture)
        using (page)
        {
            page.TagEntryText = "errands";
            page.CommitTagEntry();
            Assert.IsTrue(page.HasChanges);

            page.History.UndoCommand.Execute(null);

            Assert.AreEqual(0, DraftTags(page).Length);
            Assert.AreEqual(0, page.TagBadges.Count);
            Assert.IsFalse(page.HasChanges);
            Assert.IsNotNull(fixture.Tags.FindByName("errands"), "the TAG stays in the global set");
            Assert.AreEqual("Redo: Add tag 'errands'", page.History.RedoToolTip);

            page.History.RedoCommand.Execute(null);

            CollectionAssert.AreEqual(Errands, DraftTags(page));
            Assert.AreEqual(1, page.TagBadges.Count);
        }
    }

    // Ctrl+Z in the focused entry acts on the entry only (D-04 of Phase 3).
    [TestMethod, TestCategory("Unit")]
    public void WithTheEntryFocused_TheUndoShortcutIsTheEntrysOwn_AndTheDraftIsLeftAlone()
    {
        var (fixture, page) = OpenPage();
        using (fixture)
        using (page)
        {
            page.TagEntryText = "errands";
            page.CommitTagEntry();
            var nativeUndos = 0;
            page.NativeUndoRequested += (_, _) => nativeUndos++;

            page.IsTagEntryFocused = true;
            Assert.IsTrue(page.IsTextFieldFocused);
            page.UndoFromShortcut();

            Assert.AreEqual(1, nativeUndos, "the entry's own undo is asked for");
            CollectionAssert.AreEqual(Errands, DraftTags(page), "the page history is not touched");

            page.IsTagEntryFocused = false;
            page.UndoFromShortcut();

            Assert.AreEqual(0, DraftTags(page).Length, "without the entry focus the shortcut is the page Undo");
        }
    }
}
