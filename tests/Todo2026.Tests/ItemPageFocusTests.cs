using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using Todo2026.App.Services;
using Todo2026.App.ViewModels;
using Todo2026.App.Views;
using Todo2026.Core.Domain;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

// The keyboard map of the ITEM PAGE column (ITEM-23, ui-ux-specs 2.4 Rules): Up and Down walk Title, Description, Tags and
// Contents; Contents keeps the caret where the USER expects it (P4-04); Ctrl+T always reaches the Title. Keys are raised on the
// focused element the way the keyboard does (PreviewKeyDown, then KeyDown when not handled). Modified keys cannot be raised
// in-process (KeyGesture.Matches reads the physical modifier state), so those rules are tested through their decision helpers.
[TestClass]
public sealed class ItemPageFocusTests
{
    private static readonly DateOnly Today = new(2026, 11, 20);

    private sealed class FocusHost : IDisposable
    {
        private FocusHost(BacklogFixture fixture, ItemPageViewModel page, ItemPageView view, Window window)
        {
            Fixture = fixture;
            Page = page;
            View = view;
            Window = window;
            Title = WpfTestHost.Find<TextBox>(view, "ItemPage.Title");
            Description = WpfTestHost.Find<TextBox>(view, "ItemPage.Description");
            TagEntry = WpfTestHost.Find<TextBox>(view, "ItemPage.TagEntry");
            Editor = WpfTestHost.Find<RichTextBox>(view, "ItemPage.Contents");
            ContentsView = FindDescendant<ContentsEditorView>(view)!;
        }

        public BacklogFixture Fixture { get; }

        public ItemPageViewModel Page { get; }

        public ItemPageView View { get; }

        public Window Window { get; }

        public TextBox Title { get; }

        public TextBox Description { get; }

        public TextBox TagEntry { get; }

        public RichTextBox Editor { get; }

        public ContentsEditorView ContentsView { get; }

        // An ITEM whose Contents is the given FlowDocument (null: empty Contents).
        public static FocusHost Open(BacklogFixture fixture, FlowDocument? contents = null)
        {
            var item = Item.Create("Pay rent", "", Today.AddDays(-1));
            if (contents is not null)
            {
                item.Contents = ContentsCodec.Serialize(contents);
            }

            var id = fixture.Seed(item)[0].Id;
            var page = fixture.NewItemPage(id);
            var view = new ItemPageView { DataContext = page };
            var window = WpfTestHost.Show(view);
            window.Activate();
            var host = new FocusHost(fixture, page, view, window);
            host.Editor.UpdateLayout();
            WpfTestHost.DoEvents();
            return host;
        }

        public static void Focus(UIElement element)
        {
            element.Focus();
            Keyboard.Focus(element);
            WpfTestHost.DoEvents();
        }

        // Raises PreviewKeyDown then KeyDown like the keyboard; true when the preview was handled.
        public static bool Press(UIElement target, Key key)
        {
            var source = PresentationSource.FromVisual(target) ?? throw new InvalidOperationException("Not connected to a source.");
            var preview = new KeyEventArgs(Keyboard.PrimaryDevice, source, 0, key) { RoutedEvent = Keyboard.PreviewKeyDownEvent };
            target.RaiseEvent(preview);
            if (!preview.Handled)
            {
                target.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, source, 0, key) { RoutedEvent = Keyboard.KeyDownEvent });
            }

            WpfTestHost.DoEvents();
            return preview.Handled;
        }

        public void Dispose()
        {
            Window.Close();
            Page.Dispose();
        }
    }

    // The start of the document as the editor reports it: its first insertion position, inside the first paragraph.
    private static void AssertCaretAtStart(RichTextBox editor) =>
        Assert.AreEqual(
            0,
            editor.CaretPosition.CompareTo(editor.Document.ContentStart.GetInsertionPosition(LogicalDirection.Forward)),
            "the caret is at the start of the document");

    private static FlowDocument TwoParagraphs()
    {
        var document = new FlowDocument();
        document.Blocks.Add(new Paragraph(new Run("First paragraph")));
        document.Blocks.Add(new Paragraph(new Run("Second paragraph")));
        return document;
    }

    // One long paragraph that wraps over several lines of the editor.
    private static FlowDocument OneWrappedParagraph() =>
        new(new Paragraph(new Run(string.Join(' ', Enumerable.Repeat("wrapping words fill the line", 60)))));

    private static FlowDocument ListDocument()
    {
        var list = new List();
        list.ListItems.Add(new ListItem(new Paragraph(new Run("one"))));
        list.ListItems.Add(new ListItem(new Paragraph(new Run("two"))));
        return new FlowDocument(list);
    }

    private static T? FindDescendant<T>(DependencyObject root) where T : DependencyObject
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is T match)
            {
                return match;
            }

            if (FindDescendant<T>(child) is { } deep)
            {
                return deep;
            }
        }

        return null;
    }

    // ----- Title, Description, tag entry -----

    [TestMethod, TestCategory("Wpf")]
    public void InTheTitle_DownGoesToTheDescription_AndUpDoesNothing()
    {
        using var fixture = BacklogFixture.Create(Today);
        WpfTestHost.Run(() =>
        {
            using var host = FocusHost.Open(fixture);
            FocusHost.Focus(host.Title);

            Assert.IsTrue(FocusHost.Press(host.Title, Key.Up), "Up in the Title is consumed: nothing above it");
            Assert.IsTrue(host.Title.IsKeyboardFocused);

            Assert.IsTrue(FocusHost.Press(host.Title, Key.Down));
            Assert.IsTrue(host.Description.IsKeyboardFocused);
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void InTheDescription_UpGoesToTheTitle_DownGoesToTheTagEntry()
    {
        using var fixture = BacklogFixture.Create(Today);
        WpfTestHost.Run(() =>
        {
            using var host = FocusHost.Open(fixture);
            FocusHost.Focus(host.Description);

            Assert.IsTrue(FocusHost.Press(host.Description, Key.Up));
            Assert.IsTrue(host.Title.IsKeyboardFocused);

            FocusHost.Focus(host.Description);
            Assert.IsTrue(FocusHost.Press(host.Description, Key.Down));
            Assert.IsTrue(host.TagEntry.IsKeyboardFocused);
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void InTheTagEntry_UpGoesToTheDescription_DownGoesToTheContentsWithTheCaretAtTheStart()
    {
        using var fixture = BacklogFixture.Create(Today);
        WpfTestHost.Run(() =>
        {
            using var host = FocusHost.Open(fixture, TwoParagraphs());
            FocusHost.Focus(host.TagEntry);

            Assert.IsTrue(FocusHost.Press(host.TagEntry, Key.Up));
            Assert.IsTrue(host.Description.IsKeyboardFocused);

            // The caret was left at the end of the document on an earlier visit; the keyboard entry puts it back at the start.
            host.Editor.CaretPosition = host.Editor.Document.ContentEnd;
            FocusHost.Focus(host.TagEntry);
            Assert.IsTrue(FocusHost.Press(host.TagEntry, Key.Down));

            Assert.IsTrue(host.Editor.IsKeyboardFocused);
            AssertCaretAtStart(host.Editor);
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void WhileTheSuggestionListIsOpen_UpAndDownMoveTheHighlight_AndTheFocusStaysInTheEntry()
    {
        using var fixture = BacklogFixture.Create(Today, new Random(7));
        fixture.SeedTag("Work", "#E3EBFB");
        fixture.SeedTag("Web", "#C5EBE6");
        WpfTestHost.Run(() =>
        {
            using var host = FocusHost.Open(fixture);
            FocusHost.Focus(host.TagEntry);
            host.TagEntry.Text = "#w";
            WpfTestHost.DoEvents();
            Assert.IsTrue(host.Page.Suggestions.IsOpen, "precondition: the list is open");

            WpfTestHost.PressKey(host.TagEntry, Key.Down);
            Assert.AreEqual("Web", host.Page.Suggestions.Highlighted);
            Assert.IsTrue(host.TagEntry.IsKeyboardFocused, "Down moved the highlight, not the focus");

            WpfTestHost.PressKey(host.TagEntry, Key.Up);
            Assert.IsTrue(host.TagEntry.IsKeyboardFocused, "Up moved the highlight, not the focus");
            Assert.IsFalse(host.Description.IsKeyboardFocused);
        });
    }

    // ----- Contents -----

    [TestMethod, TestCategory("Wpf")]
    public void InContents_UpLeavesForTheTagEntryOnlyFromTheFirstLine()
    {
        using var fixture = BacklogFixture.Create(Today);
        WpfTestHost.Run(() =>
        {
            using var host = FocusHost.Open(fixture, TwoParagraphs());
            FocusHost.Focus(host.Editor);

            host.Editor.CaretPosition = host.Editor.Document.ContentEnd.GetPositionAtOffset(-3)!;
            Assert.IsFalse(host.ContentsView.IsCaretOnFirstLine(), "the caret is in the second paragraph");
            Assert.IsFalse(FocusHost.Press(host.Editor, Key.Up), "Up keeps its editor meaning on the second paragraph");
            Assert.IsTrue(host.Editor.IsKeyboardFocused);

            host.Editor.CaretPosition = host.Editor.Document.ContentStart;
            Assert.IsTrue(host.ContentsView.IsCaretOnFirstLine());
            Assert.IsTrue(FocusHost.Press(host.Editor, Key.Up), "Up on the first line leaves for the tag bar");
            Assert.IsTrue(host.TagEntry.IsKeyboardFocused);
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void InContents_DownDoesNothingOnTheLastLine_AndKeepsItsEditorMeaningBefore()
    {
        using var fixture = BacklogFixture.Create(Today);
        WpfTestHost.Run(() =>
        {
            using var host = FocusHost.Open(fixture, TwoParagraphs());
            FocusHost.Focus(host.Editor);

            host.Editor.CaretPosition = host.Editor.Document.ContentStart;
            Assert.IsFalse(host.ContentsView.IsCaretOnLastLine());
            Assert.IsFalse(FocusHost.Press(host.Editor, Key.Down), "Down on the first of two paragraphs moves the caret natively");

            host.Editor.CaretPosition = host.Editor.Document.ContentEnd.GetPositionAtOffset(-3)!;
            Assert.IsTrue(host.ContentsView.IsCaretOnLastLine());
            Assert.IsTrue(FocusHost.Press(host.Editor, Key.Down), "Down on the last line does nothing");
            Assert.IsTrue(host.Editor.IsKeyboardFocused, "and the focus stays");
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void FirstAndLastLine_AreVisualLines_NotParagraphs()
    {
        using var fixture = BacklogFixture.Create(Today);
        WpfTestHost.Run(() =>
        {
            using var host = FocusHost.Open(fixture, OneWrappedParagraph());
            FocusHost.Focus(host.Editor);

            host.Editor.CaretPosition = host.Editor.Document.ContentStart;
            Assert.IsTrue(host.ContentsView.IsCaretOnFirstLine());
            Assert.IsFalse(host.ContentsView.IsCaretOnLastLine(), "the paragraph wraps over several lines");

            host.Editor.CaretPosition = host.Editor.Document.ContentStart.GetPositionAtOffset(200)!;
            Assert.IsFalse(host.ContentsView.IsCaretOnFirstLine(), "a caret on a later line of the first paragraph");
            Assert.IsFalse(FocusHost.Press(host.Editor, Key.Up), "Up moves up one line natively");

            host.Editor.CaretPosition = host.Editor.Document.ContentEnd.GetPositionAtOffset(-3)!;
            Assert.IsTrue(host.ContentsView.IsCaretOnLastLine());
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void ANonEmptySelection_KeepsTheEditorMeaningOfUpAndDown()
    {
        using var fixture = BacklogFixture.Create(Today);
        WpfTestHost.Run(() =>
        {
            using var host = FocusHost.Open(fixture, TwoParagraphs());
            FocusHost.Focus(host.Editor);

            host.Editor.Selection.Select(host.Editor.Document.ContentStart, host.Editor.Document.ContentStart.GetPositionAtOffset(4)!);
            Assert.IsFalse(host.ContentsView.IsCaretOnFirstLine(), "a selection is not a caret");
            Assert.IsFalse(FocusHost.Press(host.Editor, Key.Up));
            Assert.IsTrue(host.Editor.IsKeyboardFocused);

            host.Editor.Selection.Select(host.Editor.Document.ContentEnd.GetPositionAtOffset(-6)!, host.Editor.Document.ContentEnd.GetPositionAtOffset(-3)!);
            Assert.IsFalse(host.ContentsView.IsCaretOnLastLine());
            Assert.IsFalse(FocusHost.Press(host.Editor, Key.Down));
        });
    }

    // ----- The caret on entering Contents (P4-04, SC-5) -----

    [TestMethod, TestCategory("Wpf")]
    public void TabFromTheTagEntry_PutsTheCaretAtTheStartOfTheContents()
    {
        using var fixture = BacklogFixture.Create(Today);
        WpfTestHost.Run(() =>
        {
            using var host = FocusHost.Open(fixture, TwoParagraphs());
            host.Editor.CaretPosition = host.Editor.Document.ContentEnd;
            FocusHost.Focus(host.TagEntry);

            // D-29: the two Contents color buttons are Tab stops between the tag entry and the editor.
            host.TagEntry.MoveFocus(new TraversalRequest(FocusNavigationDirection.Next));
            WpfTestHost.DoEvents();
            Assert.AreEqual("ItemPage.Contents.TextColor", AutomationProperties.GetAutomationId((DependencyObject)Keyboard.FocusedElement));
            ((UIElement)Keyboard.FocusedElement).MoveFocus(new TraversalRequest(FocusNavigationDirection.Next));
            WpfTestHost.DoEvents();
            Assert.AreEqual("ItemPage.Contents.Background", AutomationProperties.GetAutomationId((DependencyObject)Keyboard.FocusedElement));
            ((UIElement)Keyboard.FocusedElement).MoveFocus(new TraversalRequest(FocusNavigationDirection.Next));
            WpfTestHost.DoEvents();

            Assert.IsTrue(host.Editor.IsKeyboardFocused);
            AssertCaretAtStart(host.Editor);
        });
    }

    [TestMethod, TestCategory("Unit")]
    public void TheCaretMovesToTheStartOnlyForAKeyboardEntryFromAnotherElementOfThePage()
    {
        Assert.IsTrue(ContentsEditorView.ShouldMoveCaretToStart(leftButtonPressed: false, cameFromDialog: false, cameFromAnotherElement: true));
        Assert.IsFalse(
            ContentsEditorView.ShouldMoveCaretToStart(leftButtonPressed: true, cameFromDialog: false, cameFromAnotherElement: true),
            "a mouse click places the caret where clicked");
        Assert.IsFalse(
            ContentsEditorView.ShouldMoveCaretToStart(leftButtonPressed: false, cameFromDialog: true, cameFromAnotherElement: true),
            "focus returning from a dialog keeps the caret");
        Assert.IsFalse(
            ContentsEditorView.ShouldMoveCaretToStart(leftButtonPressed: false, cameFromDialog: false, cameFromAnotherElement: false),
            "a window that is activated again keeps the caret");
    }

    [TestMethod, TestCategory("Wpf")]
    public void FocusReturningAfterADialog_KeepsTheCaretWhereItWas()
    {
        using var fixture = BacklogFixture.Create(Today);
        WpfTestHost.Run(() =>
        {
            using var host = FocusHost.Open(fixture, TwoParagraphs());
            FocusHost.Focus(host.Editor);
            var inSecondParagraph = host.Editor.Document.ContentEnd.GetPositionAtOffset(-3)!;
            host.Editor.CaretPosition = inSecondParagraph;
            var offset = host.Editor.Document.ContentStart.GetOffsetToPosition(host.Editor.CaretPosition);

            // A dialog opens (Ctrl+K, say) and takes the focus; the title box stands for its control. Then it closes and the
            // focus is given back to the editor.
            host.Page.EditReminderCommand.Execute(null);
            FocusHost.Focus(host.Title);
            Assert.IsTrue(host.Fixture.Dialogs.IsOpen, "precondition: a dialog is open while the editor loses the focus");
            host.Fixture.Dialogs.Current!.CancelCommand.Execute(null);
            FocusHost.Focus(host.Editor);

            Assert.IsTrue(host.Editor.IsKeyboardFocused);
            Assert.AreEqual(offset, host.Editor.Document.ContentStart.GetOffsetToPosition(host.Editor.CaretPosition), "the caret did not move");
        });
    }

    // ----- Ctrl+T inside Contents (assumption A2) -----

    // The key cannot be raised with Ctrl held in-process, so the binding that the editor itself carries is located and its command
    // executed: the editor's own Ctrl+T (IncreaseIndentation, a class binding) is only passed by an instance binding of the editor.
    [TestMethod, TestCategory("Wpf")]
    public void CtrlT_InsideAListOfTheContents_MovesTheFocusToTheTitleAndSelectsIt_NeverIndents()
    {
        using var fixture = BacklogFixture.Create(Today);
        WpfTestHost.Run(() =>
        {
            using var host = FocusHost.Open(fixture, ListDocument());
            FocusHost.Focus(host.Editor);
            var second = host.Editor.Document.ContentEnd.GetPositionAtOffset(-4)!;
            host.Editor.CaretPosition = second;

            var binding = host.Editor.InputBindings.OfType<KeyBinding>()
                .SingleOrDefault(candidate => candidate.Key == Key.T && candidate.Modifiers == ModifierKeys.Control);
            Assert.IsNotNull(binding, "the editor carries its own Ctrl+T, so its indentation command never takes the key");
            Assert.IsTrue(binding.Command.CanExecute(null));

            var before = ContentsCodec.Serialize(host.Editor.Document);
            binding.Command.Execute(null);
            WpfTestHost.DoIdle();

            Assert.IsTrue(host.Title.IsKeyboardFocused, "the Title has the focus");
            Assert.AreEqual(host.Title.Text, host.Title.SelectedText, "and its text is selected");
            Assert.AreEqual(before, ContentsCodec.Serialize(host.Editor.Document), "the list was not indented");
        });
    }
}
