using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Extensions.DependencyInjection;
using Todo2026.App.ViewModels;
using Todo2026.App.Views;
using Todo2026.Core.Tags;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

// The key routing of the tag bar in the real ITEM PAGE view (Add TAG to ITEM, ui-ux-specs 2.4): terminators, the open suggestion
// list, the Esc order and the native undo of the entry. The keys come from the registry rows EditItem.AddTag:SelectExisting
// and :Cancel; Space, Tab and the arrows of the open list are the view's own rules.
[TestClass]
public sealed class ItemPageTagBarViewTests
{
    private static readonly DateOnly Today = new(2026, 11, 10);
    private static readonly (string, string)[] ThreeTags = [("Work", "#E3EBFB"), ("Web", "#C5EBE6"), ("Home", "#FBF0B2")];

    // Raises PreviewKeyDown only and tells whether the view handled it (Tab and the arrow keys are decided there).
    private static bool PreviewHandled(UIElement target, Key key)
    {
        var source = PresentationSource.FromVisual(target) ?? throw new InvalidOperationException("Not connected to a source.");
        var args = new KeyEventArgs(Keyboard.PrimaryDevice, source, 0, key) { RoutedEvent = Keyboard.PreviewKeyDownEvent };
        target.RaiseEvent(args);
        return args.Handled;
    }

    // Runs the body over a real ITEM PAGE view with the entry holding the keyboard focus.
    private static void WithTheEntryFocused(Action<ItemPageViewModel, ItemPageView, TextBox, BacklogFixture> body)
    {
        using var fixture = BacklogFixture.Create(Today, new Random(7));
        foreach (var (name, color) in ThreeTags)
        {
            fixture.SeedTag(name, color);
        }

        var item = fixture.Seed("Pay rent")[0];
        using var page = fixture.NewItemPage(item.Id);

        WpfTestHost.Run(() =>
        {
            var view = new ItemPageView { DataContext = page };
            var window = WpfTestHost.Show(view);
            try
            {
                var entry = WpfTestHost.Find<TextBox>(view, "ItemPage.TagEntry");
                window.Activate();
                entry.Focus();
                Keyboard.Focus(entry);
                WpfTestHost.DoEvents();
                Assert.IsTrue(entry.IsKeyboardFocused, "precondition: the entry has the keyboard focus");
                body(page, view, entry, fixture);
            }
            finally
            {
                window.Close();
            }
        });
    }

    private static void AssertDraft(ItemPageViewModel page, params string[] expected) =>
        CollectionAssert.AreEqual(expected, DraftTags(page));

    private static string[] DraftTags(ItemPageViewModel page) => [.. page.Draft.Tags.Names];

    [TestMethod, TestCategory("Wpf")]
    public void Enter_AddsTheTypedName_AndTheEntryKeepsTheFocus()
    {
        WithTheEntryFocused((page, _, entry, fixture) =>
        {
            entry.Text = "work";
            WpfTestHost.DoEvents();
            WpfTestHost.PressKey(entry, Key.Enter);

            AssertDraft(page, "Work");
            Assert.AreEqual("", entry.Text);
            Assert.IsTrue(entry.IsKeyboardFocused);
            Assert.AreEqual(3, fixture.Tags.GetAll().Count, "an existing TAG creates nothing");
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void Tab_WithText_IsATerminatorAndKeepsTheFocus_WithAnEmptyEntryItMovesTheFocusAsUsual()
    {
        WithTheEntryFocused((page, _, entry, _) =>
        {
            Assert.IsFalse(PreviewHandled(entry, Key.Tab), "an empty entry: Tab is left to the focus navigation");

            entry.Text = "#errands";
            WpfTestHost.DoEvents();
            Assert.IsTrue(PreviewHandled(entry, Key.Tab), "with text, Tab ends the name and is handled");

            AssertDraft(page, "errands");
            Assert.AreEqual("", entry.Text);
            Assert.IsTrue(entry.IsKeyboardFocused);
        });
    }

    // D-30, Phase 4 review IN-04 (UI-07, ui-ux-specs 2.4): Tab after text that adds nothing moves the focus like Tab on an empty
    // entry, so the keyboard is never trapped; the hint of a refused name stays under the bar.
    [TestMethod, TestCategory("Wpf")]
    public void Tab_AfterTextThatAddsNothing_IsLeftToTheFocusNavigation_ARefusedNameKeepsItsHint()
    {
        WithTheEntryFocused((page, _, entry, fixture) =>
        {
            entry.Text = "#";
            WpfTestHost.DoEvents();
            Assert.IsFalse(PreviewHandled(entry, Key.Tab), "a lone '#' adds nothing: Tab moves on");
            AssertDraft(page);

            entry.Text = "#a​b";
            WpfTestHost.DoEvents();
            Assert.IsFalse(PreviewHandled(entry, Key.Tab), "a refused name adds nothing: Tab moves on");
            Assert.AreEqual(TagRules.NoInvisibleCharacters, page.TagHint);
            AssertDraft(page);
            Assert.IsNull(fixture.Tags.FindByName("a​b"), "no TAG is created");

            entry.Text = new string('x', TagRules.MaxNameLength + 1);
            WpfTestHost.DoEvents();
            Assert.IsFalse(PreviewHandled(entry, Key.Tab), "a name that is too long adds nothing: Tab moves on");
            Assert.AreEqual(TagRules.NameTooLong, page.TagHint);

            entry.Text = "#home";
            WpfTestHost.DoEvents();
            Assert.IsTrue(PreviewHandled(entry, Key.Tab), "an addable name: Tab ends it and the entry keeps the focus");
            AssertDraft(page, "Home");
            Assert.IsTrue(entry.IsKeyboardFocused);
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void Typing_OpensTheSharedPopup_DownThenEnterAddsTheHighlighted_AClickAddsThatOne_AndFocusStaysInTheEntry()
    {
        WithTheEntryFocused((page, view, entry, _) =>
        {
            entry.Text = "#w";
            WpfTestHost.DoEvents();
            Assert.IsTrue(WpfTestHost.Exists(view, "TagSuggestions.List"), "the popup is open under the entry");

            WpfTestHost.PressKey(entry, Key.Down);
            Assert.AreEqual("Web", page.Suggestions.Highlighted);
            Assert.IsTrue(entry.IsKeyboardFocused, "Down moves the highlight, never the focus");

            WpfTestHost.PressKey(entry, Key.Enter);
            AssertDraft(page, "Web");
            Assert.IsFalse(WpfTestHost.Exists(view, "TagSuggestions.List"), "the list closed with the add");

            entry.Text = "#h";
            WpfTestHost.DoEvents();
            WpfTestHost.Click(WpfTestHost.Find<Button>(view, "TagSuggestions.Item"));

            AssertDraft(page, "Web", "Home");
            Assert.AreEqual("", entry.Text);
            Assert.IsTrue(entry.IsKeyboardFocused, "a click on a suggestion leaves the focus in the entry");
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void UpAndDown_WithNoListOpen_AreNotTheTagBarsOwn_TheyBelongToThePageFocusMap()
    {
        WithTheEntryFocused((page, _, entry, _) =>
        {
            // The page's Up/Down map (ITEM-23, ItemPageFocusTests) takes them; the tag bar moves no highlight.
            Assert.IsTrue(PreviewHandled(entry, Key.Down), "Down goes on to the Contents");
            Assert.IsNull(page.Suggestions.Highlighted);
            Assert.IsTrue(PreviewHandled(entry, Key.Up), "Up goes back to the Description");
            Assert.IsNull(page.Suggestions.Highlighted);
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void AnInvalidName_ShowsTheRulesMessageUnderTheBar_UntilTheEntryChanges()
    {
        WithTheEntryFocused((page, view, entry, fixture) =>
        {
            entry.Text = "#" + new string('a', 101);
            WpfTestHost.DoEvents();
            WpfTestHost.PressKey(entry, Key.Enter);

            var hint = WpfTestHost.Find<TextBlock>(view, "ItemPage.TagHint");
            Assert.AreEqual(TagRules.NameTooLong, hint.Text);
            Assert.IsTrue(hint.IsVisible);
            Assert.AreEqual(0, DraftTags(page).Length);
            Assert.AreEqual(3, fixture.Tags.GetAll().Count);

            entry.Text = "#a";
            WpfTestHost.DoEvents();
            Assert.IsFalse(WpfTestHost.Exists(view, "ItemPage.TagHint"), "the hint goes with the change");
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void PastedTextWithWhitespace_AddsEachPiece_ThroughTheViewsPasteHandler()
    {
        WithTheEntryFocused((page, view, entry, _) =>
        {
            var bar = WpfTestHost.Find<TagBarView>(view, "ItemPage.TagBar");
            var pasted = new DataObject(DataFormats.UnicodeText, "#Work #Web ");
            var args = new DataObjectPastingEventArgs(pasted, false, DataFormats.UnicodeText);

            bar.HandlePaste(args);

            Assert.IsTrue(args.CommandCancelled, "the text is not pasted as one name");
            AssertDraft(page, "Work", "Web");
            Assert.AreEqual("", entry.Text);
        });
    }

    // With the entry focused the undo shortcut is the entry's own undo; the page history is not touched (D-04 of Phase 3).
    [TestMethod, TestCategory("Wpf")]
    public void TheUndoShortcut_WithTheEntryFocused_UndoesTheTypingOnly()
    {
        WithTheEntryFocused((page, _, entry, _) =>
        {
            page.TagEntryText = "errands";
            page.CommitTagEntry();
            WpfTestHost.DoIdle();

            // AppendText stands for a keystroke: a bound programmatic Text assignment is not a native undo unit on this runtime.
            entry.AppendText("ab");
            Assert.IsTrue(entry.CanUndo, "the check is meaningful");

            page.UndoFromShortcut();

            Assert.AreEqual("", entry.Text, "the typing is undone");
            AssertDraft(page, "errands"); // the page history was not asked
        });
    }

    // P4-02: the first Esc closes the list, the next cancels the entry, and Esc on an empty entry closes the page as before.
    [TestMethod, TestCategory("Wpf")]
    public void Esc_ClosesTheList_ThenCancelsTheEntry_ThenClosesThePage()
    {
        MainWindowHost.Run((window, provider) =>
        {
            provider.GetRequiredService<TagService>().EnsureForItem("Work");
            var dashboard = (DashboardViewModel)window.DataContext;
            dashboard.CommandsByActionId["Backlog.CreateItem"].Execute(null);
            WpfTestHost.DoEvents();
            var capture = WpfTestHost.Find<TextBox>(window, "Capture.Title");
            capture.Text = "Pay rent";
            WpfTestHost.PressKey(capture, Key.Enter);
            WpfTestHost.DoIdle();
            Assert.IsTrue(WpfTestHost.Exists(window, "Page.Item"));

            var entry = WpfTestHost.Find<TextBox>(window, "ItemPage.TagEntry");
            window.Activate();
            entry.Focus();
            Keyboard.Focus(entry);
            WpfTestHost.DoEvents();
            Assert.IsTrue(entry.IsKeyboardFocused, "precondition: the entry has the keyboard focus");

            entry.Text = "#w";
            WpfTestHost.DoEvents();
            Assert.IsTrue(WpfTestHost.Exists(window, "TagSuggestions.List"));

            WpfTestHost.PressKey(entry, Key.Escape);
            Assert.IsFalse(WpfTestHost.Exists(window, "TagSuggestions.List"), "the first Esc closes the list");
            Assert.AreEqual("#w", entry.Text);
            Assert.IsTrue(WpfTestHost.Exists(window, "Page.Item"));

            WpfTestHost.PressKey(entry, Key.Escape);
            Assert.AreEqual("", entry.Text, "the next Esc cancels the entry");
            Assert.IsTrue(WpfTestHost.Exists(window, "Page.Item"), "the page is still open");

            WpfTestHost.PressKey(entry, Key.Escape);
            WpfTestHost.DoIdle();
            Assert.IsFalse(WpfTestHost.Exists(window, "Page.Item"), "Esc on an empty entry closes the page");
        });
    }
}
