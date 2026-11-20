using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using Todo2026.App.Services;
using Todo2026.App.ViewModels;
using Todo2026.App.Views;
using Todo2026.Core.Backlog;
using Todo2026.Core.Contents;
using Todo2026.Core.Domain;
using Todo2026.Core.Storage;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

// The Contents editor of the ITEM PAGE (ITEM-06, STORE-04): typing and formatting reach the draft, Save and LiteDB, and come
// back from a new page and from a reopened store. Whitelist rules: ContentsXaml. History rules: the Contents visit.
[TestClass]
public sealed class ItemPageContentsTests
{
    private static readonly DateOnly Today = new(2026, 11, 20);

    private const string Presentation = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";

    // A real ITEM PAGE view over a page view model, shown in a plain window. Disposing closes both.
    private sealed class PageHost : IDisposable
    {
        private PageHost(ItemPageViewModel page, ItemPageView view, Window window, RichTextBox editor)
        {
            Page = page;
            View = view;
            Window = window;
            Editor = editor;
        }

        public ItemPageViewModel Page { get; }

        public ItemPageView View { get; }

        public Window Window { get; }

        public RichTextBox Editor { get; }

        public static PageHost Open(BacklogFixture fixture, Guid id)
        {
            var page = fixture.NewItemPage(id);
            var view = new ItemPageView { DataContext = page };
            var window = WpfTestHost.Show(view);
            var editor = WpfTestHost.Find<RichTextBox>(view, "ItemPage.Contents");
            editor.UpdateLayout();
            return new PageHost(page, view, window, editor);
        }

        // Puts the caret in the editor the way a Tab or a click does.
        public void FocusEditor()
        {
            Editor.Focus();
            WpfTestHost.DoEvents();
        }

        public void Dispose()
        {
            Window.Close();
            Page.Dispose();
        }
    }

    private static string StoredContents(BacklogFixture fixture, Guid id) =>
        (fixture.Items.FindById(id) ?? throw new AssertFailedException("The ITEM is not in the store.")).Contents;

    // The text and the weight of the whole document, read through a TextRange (never used for storage).
    private static (string Text, object Weight) Describe(FlowDocument document)
    {
        var range = new TextRange(document.ContentStart, document.ContentEnd);
        return (range.Text.Trim(), range.GetPropertyValue(TextElement.FontWeightProperty));
    }

    private static string RichContents(string text)
    {
        var document = new FlowDocument(new Paragraph(new Run(text)));
        return ContentsCodec.Serialize(document);
    }

    // ITEM-06 / STORE-04 tracer: type, Ctrl+B, Ctrl+S in the editor, reopen: the text and its bold come back from LiteDB.
    [TestMethod, TestCategory("Wpf")]
    public void TypedAndBoldedContents_AreSaved_AndComeBackFromANewPage_AndFromAReopenedStore()
    {
        using var folder = new TempFolder();
        Guid id;
        string orderingBefore;
        using (var store = StoreFile.OpenOrCreate(folder.Path, mayCreateFolder: false))
        {
            var fixture = BacklogFixture.Over(store.Database!, Today);
            id = fixture.Seed(Item.Create("Pay rent", "", Today.AddDays(-5)))[0].Id;
            orderingBefore = StoreHelpers.Snapshot(store.Database!, StoreCollections.BacklogOrder);

            WpfTestHost.Run(() =>
            {
                using var host = PageHost.Open(fixture, id);
                Assert.AreEqual("", host.Page.Draft.Contents, "a new ITEM has empty Contents");
                Assert.IsFalse(host.Page.HasChanges, "opening the page changes nothing");

                host.FocusEditor();
                host.Editor.AppendText("Pay rent");
                host.Editor.SelectAll();
                EditingCommands.ToggleBold.Execute(null, host.Editor);
                WpfTestHost.DoEvents();

                Assert.IsTrue(host.Page.ContentsDirty, "typing marks the Contents dirty, nothing is serialized yet");
                Assert.IsTrue(host.Page.SaveCommand.CanExecute(null), "Save is available before any serialization");

                // Ctrl+S with the caret still in the editor.
                Assert.IsTrue(host.Page.TrySave());
            });

            var item = fixture.Items.FindById(id)!;
            StringAssert.StartsWith(item.Contents, "<FlowDocument");
            StringAssert.Contains(item.Contents, "Pay rent");
            StringAssert.Contains(item.Contents, "Bold");
            Assert.IsFalse(item.Contents.Contains("FontFamily", StringComparison.Ordinal), "no font is baked into the stored XAML");
            Assert.IsFalse(item.Contents.Contains("Foreground", StringComparison.Ordinal), "no color is baked into the stored XAML");
            Assert.IsTrue(ContentsXaml.TryValidate(item.Contents, out var reason), "what XamlWriter wrote passes the whitelist: " + reason);
            Assert.AreEqual(Today, item.LastModifiedDate, "the ITEM's own data changed");
            Assert.AreEqual(orderingBefore, StoreHelpers.Snapshot(store.Database!, StoreCollections.BacklogOrder), "Saving never reorders");

            // A new ITEM PAGE over the same store.
            WpfTestHost.Run(() =>
            {
                using var host = PageHost.Open(fixture, id);
                var (text, weight) = Describe(host.Editor.Document);
                Assert.AreEqual("Pay rent", text);
                Assert.AreEqual(FontWeights.Bold, weight, "the text is bold");
                Assert.IsFalse(host.Page.ContentsDirty, "loading the document is not an edit");
                Assert.IsFalse(host.Page.HasChanges);
            });
        }

        // The store reopened from its folder.
        using var reopened = StoreFile.OpenOrCreate(folder.Path, mayCreateFolder: false);
        var again = BacklogFixture.Over(reopened.Database!, Today);
        WpfTestHost.Run(() =>
        {
            using var host = PageHost.Open(again, id);
            var (text, weight) = Describe(host.Editor.Document);
            Assert.AreEqual("Pay rent", text);
            Assert.AreEqual(FontWeights.Bold, weight, "the bold survived the reopen");
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void NewItem_HasEmptyContents_AndTheEditorShowsItsPromptWhileEmpty()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed("Pay rent")[0];
        Assert.AreEqual("", ItemDraft.From(item).Contents);

        WpfTestHost.Run(() =>
        {
            using var host = PageHost.Open(fixture, item.Id);
            var prompt = FindDescendant<ContentsPrompt>(host.View)!;
            Assert.AreEqual("Add content…", prompt.Text);
            Assert.IsTrue(prompt.IsVisible, "an empty editor shows the prompt");

            host.FocusEditor();
            host.Editor.AppendText("x");
            WpfTestHost.DoEvents();
            Assert.IsFalse(prompt.IsVisible, "typed text replaces the prompt");
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void ClearingTheEditor_AndSaving_StoresTheCanonicalEmptyString()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = Item.Create("Pay rent", "", Today.AddDays(-1));
        item.Contents = RichContents("old text");
        fixture.Seed(item);

        WpfTestHost.Run(() =>
        {
            using var host = PageHost.Open(fixture, item.Id);
            Assert.AreEqual("old text", Describe(host.Editor.Document).Text);

            host.FocusEditor();
            host.Editor.SelectAll();
            host.Editor.Selection.Text = "";
            WpfTestHost.DoEvents();

            Assert.IsTrue(host.Page.TrySave());
        });

        Assert.AreEqual("", StoredContents(fixture, item.Id), "empty is \"\", not an empty-paragraph document");
    }

    // Research Pattern 4 / Pitfall 2: type a character and delete it again, and the draft equals the persisted ITEM.
    [TestMethod, TestCategory("Wpf")]
    public void TypingAndDeleting_LeavesTheDraftEqualToTheBaseline_AndSaveDisabled()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed("Pay rent")[0];

        WpfTestHost.Run(() =>
        {
            using var host = PageHost.Open(fixture, item.Id);
            host.FocusEditor();
            host.Editor.AppendText("x");
            Assert.IsTrue(host.Page.HasChanges, "a dirty editor counts as changed before any sync");

            host.Editor.SelectAll();
            host.Editor.Selection.Text = "";
            host.Page.SyncContents();

            Assert.IsFalse(host.Page.ContentsDirty);
            Assert.AreEqual("", host.Page.Draft.Contents);
            Assert.IsFalse(host.Page.HasChanges, "type-then-delete is no change");
            Assert.IsFalse(host.Page.SaveCommand.CanExecute(null), "Save is disabled");
        });
    }

    // T-4-01: the documents XamlWriter emits pass the whitelist; a document that names a Button, a CLR namespace or a markup
    // extension does not. (The full rejection corpus is plan 04-12.)
    [TestMethod, TestCategory("Unit")]
    public void Whitelist_AcceptsATextDocument_AndRejectsAnElementOutsideTheAllowlist()
    {
        var plain = $"<FlowDocument xmlns=\"{Presentation}\"><Paragraph><Run FontWeight=\"Bold\">hi</Run></Paragraph></FlowDocument>";
        var button = $"<FlowDocument xmlns=\"{Presentation}\"><Paragraph><Button>x</Button></Paragraph></FlowDocument>";
        var clr = $"<FlowDocument xmlns=\"{Presentation}\" xmlns:s=\"clr-namespace:System.Diagnostics;assembly=System\"><Paragraph /></FlowDocument>";
        var extension = $"<FlowDocument xmlns=\"{Presentation}\"><Paragraph><Run Text=\"{{Binding Path=X}}\" /></Paragraph></FlowDocument>";

        Assert.IsTrue(ContentsXaml.TryValidate(plain, out _));
        Assert.IsFalse(ContentsXaml.TryValidate(button, out var buttonReason));
        StringAssert.Contains(buttonReason, "Button");
        Assert.IsFalse(ContentsXaml.TryValidate(clr, out _));
        Assert.IsFalse(ContentsXaml.TryValidate(extension, out _));
        Assert.IsFalse(ContentsXaml.TryValidate("<FlowDocument", out _), "malformed XML is refused, not thrown");
    }

    [TestMethod, TestCategory("Wpf")]
    public void Load_RunsTheWhitelistBeforeTheParse()
    {
        var button = $"<FlowDocument xmlns=\"{Presentation}\"><Paragraph><Button>x</Button></Paragraph></FlowDocument>";

        WpfTestHost.Run(() =>
        {
            Assert.ThrowsExactly<FormatException>(() => ContentsCodec.Load(button));
            Assert.AreEqual("", ContentsCodec.Serialize(ContentsCodec.Load("")), "\"\" loads as an empty editor and serializes back to \"\"");
        });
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
}
