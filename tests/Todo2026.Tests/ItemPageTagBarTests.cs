using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Todo2026.App.ViewModels;
using Todo2026.App.Views;
using Todo2026.Core.Domain;
using Todo2026.Core.Storage;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

// The tag bar of the ITEM PAGE (Add TAG to ITEM, ITEM-03, UI-05): the entry, the implicit creation of a TAG with an unused
// color, the badges, the page-history step and Save. Behavior is asserted on the view model; the real view has its own cases.
[TestClass]
public sealed class ItemPageTagBarTests
{
    private static readonly DateOnly Today = new(2026, 11, 10);
    private static readonly string[] Errands = ["errands"];
    private static readonly string[] InvisibleThenHome = ["a\u200Bb", "home"];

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

    // D-30 tracer (Phase 4 review IN-02): a new name with an invisible format character is not added, creates no TAG, and the hint
    // says why until the entry changes.
    [TestMethod, TestCategory("Unit")]
    public void ANameWithAnInvisibleCharacter_IsNotAdded_CreatesNoTag_AndTheHintSaysWhy()
    {
        var (fixture, page) = OpenPage(WorkAndWeb);
        using (fixture)
        using (page)
        {
            var before = fixture.StoreSnapshot();
            var steps = page.History.UndoToolTip;

            page.TagEntryText = "#a\u200Bb";
            page.CommitTagEntry();

            Assert.AreEqual("Invisible characters are not allowed.", page.TagHint);
            Assert.AreEqual("#a\u200Bb", page.TagEntryText, "the entry keeps the text");
            Assert.AreEqual(0, page.TagBadges.Count);
            Assert.AreEqual(0, DraftTags(page).Length);
            Assert.AreEqual(before, fixture.StoreSnapshot(), "no TAG is created");
            Assert.AreEqual(steps, page.History.UndoToolTip, "no page step");

            page.TagEntryText = "#ab";
            Assert.AreEqual("", page.TagHint, "the hint goes with the change");
        }
    }

    // RESEARCH Pitfall 11: an ITEM that already carries such a name (stored data) still saves, and its badge has the TAG's color.
    [TestMethod, TestCategory("Unit")]
    public void AnItemThatCarriesAStoredNameWithAnInvisibleCharacter_StillSaves()
    {
        using var fixture = BacklogFixture.Create(Today, new Random(7));
        fixture.SeedTag("a\u200Bb", "#E3EBFB");
        var item = Item.Create("Pay rent", "", Today);
        item.Tags = ["a\u200Bb"];
        fixture.Seed(item);
        using var page = fixture.NewItemPage(item.Id);

        Assert.AreEqual(new TagBadgeViewModel("a\u200Bb", "#E3EBFB"), page.TagBadges.Single());
        page.TagEntryText = "#home";
        page.CommitTagEntry();

        Assert.IsTrue(page.TrySave());

        CollectionAssert.AreEqual(InvisibleThenHome, fixture.Items.FindById(item.Id)!.Tags);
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

    // D-30, Phase 4 review IN-01: when the re-read of the TAG set fails, the badge still shows the color of the TAG that
    // EnsureForItem returned, and the suggestions know its name. A document that cannot be read makes every full read throw,
    // while the lookup of one name (an index query) still finds the TAG.
    [TestMethod, TestCategory("Unit")]
    public void ATagAddedWhileTheTagSetCannotBeReRead_ShowsItsOwnColor_AndIsOfferedAsASuggestion()
    {
        var (fixture, page) = OpenPage();
        using (fixture)
        {
            fixture.SeedTag("errands", "#E1F3E6");
            fixture.Database.GetCollection(StoreCollections.Tags).Insert(
                new LiteDB.BsonDocument { ["_id"] = "not-a-guid", ["Name"] = "broken", ["NameKey"] = "broken" });
            using (page)
            {
                Assert.ThrowsExactly<InvalidCastException>(() => fixture.TagService.GetAllSorted(), "precondition: a full read of the TAGs fails");
                page.TagEntryText = "errands";
                page.CommitTagEntry();

                AssertDraft(page, "errands");
                Assert.AreEqual(new TagBadgeViewModel("errands", "#E1F3E6"), page.TagBadges.Single(), "not neutral");
                page.TagEntryText = "err";
                AssertDraftSuggestions(page, "errands");
            }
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

    // ---- Remove TAG from ITEM (ITEM-04, D-OPEN-5) ----

    private static readonly string[] HomeWorkUrgent = ["home", "work", "urgent"];
    private static readonly string[] HomeUrgent = ["home", "urgent"];
    private static readonly string[] RemoveNames = ["Remove tag 'home'", "Remove tag 'work'", "Remove tag 'urgent'"];
    private static readonly string[] TabOrder = ["Remove tag 'home'", "Remove tag 'work'", "Remove tag 'urgent'", "Tags"];

    // A store with the TAGs home, work and urgent and one ITEM that carries all three, the page open on it.
    private static (BacklogFixture Fixture, ItemPageViewModel Page, Item Item) OpenPageWithThreeTags()
    {
        var fixture = BacklogFixture.Create(Today, new Random(7));
        fixture.SeedTag("home", "#FBF0B2");
        fixture.SeedTag("work", "#E3EBFB");
        fixture.SeedTag("urgent", "#C5EBE6");
        var item = Item.Create("Pay rent", "", Today);
        item.Tags = [.. HomeWorkUrgent];
        fixture.Seed(item);
        return (fixture, fixture.NewItemPage(item.Id), item);
    }

    // ITEM-04 tracer: the "x" removes the TAG from the draft only, with no dialog; the step is "Remove tag"; Undo and Redo move
    // it back and forth; Ctrl+S stores the shorter list and the TAG stays in the global set.
    [TestMethod, TestCategory("Unit")]
    public void RemoveTag_TakesTheTagOutOfTheDraftOnly_UndoRestoresItAtItsPosition_RedoRemovesAgain_AndSaveStoresTheShorterList()
    {
        var (fixture, page, item) = OpenPageWithThreeTags();
        using (fixture)
        using (page)
        {
            var sessionSteps = fixture.History.UndoCount;

            page.RemoveTagCommand.Execute("work");

            AssertDraft(page, "home", "urgent");
            CollectionAssert.AreEqual(HomeUrgent, page.TagBadges.Select(badge => badge.Name).ToArray());
            Assert.IsFalse(fixture.Dialogs.IsOpen, "removing a TAG from the ITEM asks nothing");
            Assert.IsNotNull(fixture.Tags.FindByName("work"), "the TAG stays in the global set");
            Assert.AreEqual("Undo: Remove tag 'work'", page.History.UndoToolTip);
            Assert.AreEqual(sessionSteps, fixture.History.UndoCount, "the page step is not a session step");
            CollectionAssert.AreEqual(HomeWorkUrgent, fixture.Items.FindById(item.Id)!.Tags, "nothing is stored before Save");

            page.History.UndoCommand.Execute(null);

            AssertDraft(page, "home", "work", "urgent");
            Assert.AreEqual(3, page.TagBadges.Count);
            Assert.IsFalse(page.HasChanges);
            Assert.AreEqual("Redo: Remove tag 'work'", page.History.RedoToolTip);

            page.History.RedoCommand.Execute(null);

            AssertDraft(page, "home", "urgent");
            Assert.IsTrue(page.TrySave());
            CollectionAssert.AreEqual(HomeUrgent, fixture.Items.FindById(item.Id)!.Tags);
            Assert.AreEqual(3, fixture.Tags.GetAll().Count, "the TAG is still in the global set after Save");
        }
    }

    // Remove TAG 5 and Save ITEM: removing every TAG is valid for saving; the global set is not touched.
    [TestMethod, TestCategory("Unit")]
    public void RemovingEveryTag_SavesAnEmptyList_AndTheGlobalSetIsUnchanged()
    {
        var (fixture, page, item) = OpenPageWithThreeTags();
        using (fixture)
        using (page)
        {
            page.RemoveTagCommand.Execute("home");
            page.RemoveTagCommand.Execute("work");
            page.RemoveTagCommand.Execute("urgent");

            Assert.AreEqual(0, page.TagBadges.Count);
            Assert.AreEqual(3, page.PageUndoCount);
            Assert.IsTrue(page.TrySave());

            Assert.AreEqual(0, fixture.Items.FindById(item.Id)!.Tags.Count);
            Assert.AreEqual(3, fixture.Tags.GetAll().Count);
        }
    }

    // A name that is not on the ITEM is no change and no step (the Edit rule of Phase 3).
    [TestMethod, TestCategory("Unit")]
    public void RemoveTag_OfANameThatIsNotOnTheItem_IsNoChangeAndNoStep()
    {
        var (fixture, page, _) = OpenPageWithThreeTags();
        using (fixture)
        using (page)
        {
            page.RemoveTagCommand.Execute("missing");

            AssertDraft(page, "home", "work", "urgent");
            Assert.AreEqual(0, page.PageUndoCount);
        }
    }

    // The step name keeps the page-history tooltip short for a long TAG name, like the add.
    [TestMethod, TestCategory("Unit")]
    public void RemoveTag_ShortensALongNameInTheStepName()
    {
        using var fixture = BacklogFixture.Create(Today, new Random(7));
        var longName = new string('n', 60);
        fixture.SeedTag(longName, "#E3EBFB");
        var item = Item.Create("Pay rent", "", Today);
        item.Tags = [longName];
        fixture.Seed(item);
        using var page = fixture.NewItemPage(item.Id);

        page.RemoveTagCommand.Execute(longName);

        Assert.AreEqual("Undo: Remove tag '" + new string('n', 39) + "…'", page.History.UndoToolTip);
    }

    // Add TAG Additional Information, Close ITEM PAGE, P4-11: the TAG created by the add is in the global set at once, so Discard
    // leaves the ITEM as it was and the TAG where it is.
    [TestMethod, TestCategory("Unit")]
    public void AnImplicitTag_StaysInTheGlobalSet_WhenThePageIsClosedWithDiscard()
    {
        var (fixture, page) = OpenPage();
        using (fixture)
        using (page)
        {
            var item = fixture.Items.GetAll().Single();
            var closes = 0;
            fixture.Navigator.ItemCloseRequested += (_, _) => closes++;
            page.TagEntryText = "errands";
            page.CommitTagEntry();
            Assert.IsTrue(page.HasChanges);
            var created = fixture.Tags.FindByName("errands") ?? throw new AssertFailedException("The TAG was not created.");
            var storeBefore = fixture.StoreSnapshot();
            var sessionSteps = fixture.History.UndoCount;

            page.CloseCommand.Execute(null);
            Assert.IsNotNull(fixture.UnsavedChangesDialog, "the draft has a change to decide about");
            fixture.AnswerUnsavedChanges(Todo2026.App.ViewModels.Dialogs.UnsavedChangesChoice.Discard);

            Assert.AreEqual(1, closes);
            Assert.AreEqual(0, fixture.Items.FindById(item.Id)!.Tags.Count, "the stored ITEM is unchanged");
            Assert.AreEqual(created.Id, fixture.Tags.FindByName("errands")!.Id, "the TAG is still in the set");
            Assert.AreEqual(storeBefore, fixture.StoreSnapshot(), "Discard writes nothing");
            Assert.AreEqual(sessionSteps, fixture.History.UndoCount);
        }
    }

    // P4-11: undoing the add and then closing leaves the TAG too; the page has no change left, so it closes without a question.
    [TestMethod, TestCategory("Unit")]
    public void AnImplicitTag_StaysInTheGlobalSet_WhenTheAddIsUndoneAndThePageClosed()
    {
        var (fixture, page) = OpenPage();
        using (fixture)
        using (page)
        {
            var closes = 0;
            fixture.Navigator.ItemCloseRequested += (_, _) => closes++;
            page.TagEntryText = "errands";
            page.CommitTagEntry();
            page.History.UndoCommand.Execute(null);

            page.CloseCommand.Execute(null);

            Assert.IsFalse(fixture.Dialogs.IsOpen, "nothing to lose");
            Assert.AreEqual(1, closes);
            Assert.IsNotNull(fixture.Tags.FindByName("errands"), "the TAG is still in the set");
            Assert.AreEqual(0, fixture.Items.GetAll().Single().Tags.Count);
        }
    }

    private static List<Button> RemoveButtons(DependencyObject root)
    {
        var found = new List<Button>();
        void Walk(DependencyObject node)
        {
            if (node is Button button && AutomationProperties.GetAutomationId(button) == "ItemPage.RemoveTag")
            {
                found.Add(button);
            }

            for (var i = 0; i < VisualTreeHelper.GetChildrenCount(node); i++)
            {
                Walk(VisualTreeHelper.GetChild(node, i));
            }
        }

        Walk(root);
        return found;
    }

    // The real view: each badge has its own "x" named after the TAG; invoking one removes that badge and the keyboard focus moves
    // to the entry (the "x" disappears with its badge).
    [TestMethod, TestCategory("Wpf")]
    public void EachBadgeHasARemoveButton_InvokingItRemovesTheBadge_AndTheFocusGoesToTheEntry()
    {
        var (fixture, page, _) = OpenPageWithThreeTags();
        using (fixture)
        using (page)
        {
            WpfTestHost.Run(() =>
            {
                var view = new ItemPageView { DataContext = page };
                var window = WpfTestHost.Show(view);
                try
                {
                    var entry = WpfTestHost.Find<TextBox>(view, "ItemPage.TagEntry");
                    var buttons = RemoveButtons(view);
                    CollectionAssert.AreEqual(RemoveNames, buttons.Select(AutomationProperties.GetName).ToArray());
                    Assert.IsTrue(buttons.All(button => button.IsTabStop && button.Focusable), "each x is a Tab stop");

                    window.Activate();
                    buttons[1].Focus();
                    Keyboard.Focus(buttons[1]);
                    WpfTestHost.DoEvents();
                    Assert.IsTrue(buttons[1].IsKeyboardFocused, "precondition: the x of 'work' has the keyboard focus");

                    WpfTestHost.Click(buttons[1]);
                    WpfTestHost.DoIdle();

                    AssertDraft(page, "home", "urgent");
                    Assert.AreEqual(2, RemoveButtons(view).Count, "the x went with its badge");
                    Assert.IsTrue(entry.IsKeyboardFocused, "the focus goes to the tag entry");
                }
                finally
                {
                    window.Close();
                }
            });
        }
    }

    // Tab from the Description passes the badges' "x" buttons in badge order, then reaches the entry.
    [TestMethod, TestCategory("Wpf")]
    public void TabFromTheDescription_PassesTheRemoveButtons_ThenTheEntry()
    {
        var (fixture, page, _) = OpenPageWithThreeTags();
        using (fixture)
        using (page)
        {
            WpfTestHost.Run(() =>
            {
                var view = new ItemPageView { DataContext = page };
                var window = WpfTestHost.Show(view);
                try
                {
                    var description = WpfTestHost.Find<TextBox>(view, "ItemPage.Description");
                    window.Activate();
                    description.Focus();
                    Keyboard.Focus(description);
                    WpfTestHost.DoEvents();

                    var order = new List<string>();
                    for (var step = 0; step < 4; step++)
                    {
                        ((UIElement)Keyboard.FocusedElement).MoveFocus(new TraversalRequest(FocusNavigationDirection.Next));
                        order.Add(AutomationProperties.GetName((DependencyObject)Keyboard.FocusedElement));
                    }

                    CollectionAssert.AreEqual(TabOrder, order);
                }
                finally
                {
                    window.Close();
                }
            });
        }
    }
}
