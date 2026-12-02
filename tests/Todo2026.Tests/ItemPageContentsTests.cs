using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using Todo2026.App.Services;
using Todo2026.App.ViewModels;
using Todo2026.App.ViewModels.Dialogs;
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

    // ----- Stored Contents that cannot be shown (research Pitfall 3, T-4-01, T-4-04, T-4-30) -----

    // A hostile document: a Button inside a BlockUIContainer, as a replaced database could hold.
    private static readonly string HostileContents =
        $"<FlowDocument xmlns=\"{Presentation}\"><Paragraph>Before</Paragraph>"
        + "<BlockUIContainer><Button Content=\"Hostile\" /></BlockUIContainer></FlowDocument>";

    private static bool ContainsButton(object node)
    {
        if (node is Button)
        {
            return true;
        }

        if (node is not DependencyObject element)
        {
            return false;
        }

        foreach (var child in LogicalTreeHelper.GetChildren(element))
        {
            if (ContainsButton(child))
            {
                return true;
            }
        }

        return false;
    }

    private static BacklogFixture FixtureWithHostileItem(out Guid id)
    {
        var fixture = BacklogFixture.Create(Today);
        var item = Item.Create("Pay rent", "", Today.AddDays(-1));
        item.Contents = HostileContents;
        id = fixture.Seed(item)[0].Id;
        return fixture;
    }

    // Tracer (04-12): the hostile Contents open as plain text, with one calm notice, and are not marked as edited.
    [TestMethod, TestCategory("Wpf")]
    public void HostileStoredContents_OpenAsPlainText_WithOneNotice_AndNothingInstantiated()
    {
        using var fixture = FixtureWithHostileItem(out var id);

        WpfTestHost.Run(() =>
        {
            using var host = PageHost.Open(fixture, id);

            Assert.IsFalse(ContainsButton(host.Editor.Document), "the Button of the stored XAML was never instantiated");
            Assert.AreEqual(ContentsXaml.ToPlainText(HostileContents), Describe(host.Editor.Document).Text, "the editor shows the plain text");
            StringAssert.Contains(Describe(host.Editor.Document).Text, "Before");

            Assert.AreEqual(1, fixture.Notifications.Items.Count, "one notice");
            StringAssert.EndsWith(fixture.Notifications.Items[0].Detail, "Your data is unchanged.");
            Assert.AreEqual(HostileContents, host.Page.Draft.Contents, "the draft keeps the stored string");
            Assert.IsFalse(host.Page.ContentsDirty, "showing the fallback is not an edit");
            Assert.IsFalse(host.Page.HasChanges);
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void HostileStoredContents_AreWrittenBackUnchanged_WhenOnlyTheTitleChanges()
    {
        using var fixture = FixtureWithHostileItem(out var id);

        WpfTestHost.Run(() =>
        {
            using var host = PageHost.Open(fixture, id);
            host.Page.Title = "Pay the rent";

            Assert.IsTrue(host.Page.TrySave());
        });

        var stored = fixture.Items.FindById(id)!;
        Assert.AreEqual("Pay the rent", stored.Title);
        Assert.AreEqual(HostileContents, stored.Contents, "the raw string is written back until the USER edits the Contents");
    }

    [TestMethod, TestCategory("Wpf")]
    public void HostileStoredContents_AreReplaced_WhenTheUserTypesInTheEditor()
    {
        using var fixture = FixtureWithHostileItem(out var id);

        WpfTestHost.Run(() =>
        {
            using var host = PageHost.Open(fixture, id);
            host.FocusEditor();
            host.Editor.AppendText("typed");
            WpfTestHost.DoEvents();

            Assert.IsTrue(host.Page.TrySave());
        });

        var stored = StoredContents(fixture, id);
        Assert.AreNotEqual(HostileContents, stored);
        Assert.IsTrue(ContentsXaml.TryValidate(stored, out var reason), "what the editor wrote passes the whitelist: " + reason);
        StringAssert.Contains(stored, "typed");
        StringAssert.Contains(stored, "Before");
        Assert.IsFalse(stored.Contains("Button", StringComparison.Ordinal));
    }

    [TestMethod, TestCategory("Unit")]
    public void ToPlainText_IsEmptyForEmpty_AndTheTextOfAParagraph()
    {
        Assert.AreEqual("", ContentsXaml.ToPlainText(""));
        Assert.AreEqual("Hello", ContentsXaml.ToPlainText($"<FlowDocument xmlns=\"{Presentation}\"><Paragraph>Hello</Paragraph></FlowDocument>"));
    }

    // A stand-in for the RichTextBox: counts how often the page asks for the (costly) serialization.
    private sealed class FakeEditor : IContentsEditor
    {
        public string Xaml { get; set; } = "";

        public int SerializeCalls { get; private set; }

        // When set, Serialize throws it: a document XamlWriter cannot write (D-30, Phase 4 review WR-04).
        public Exception? Failure { get; set; }

        public string Serialize()
        {
            SerializeCalls++;
            return Failure is { } failure ? throw failure : Xaml;
        }

        public LinkContext GetLinkContext() => new("", "", false, null);

        public void ApplyLink(LinkContext context, string caption, string target)
        {
        }
    }

    // ----- The Contents in the page history (D-OPEN-5, research Pattern 3) -----

    [TestMethod, TestCategory("Unit")]
    public void ContentsVisit_IsOneStepNamedEditContents_UndoAndRedoDoNotMarkItDirty()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed("Pay rent")[0];
        using var page = fixture.NewItemPage(item.Id);
        var editor = new FakeEditor();
        page.AttachContentsEditor(editor);

        page.BeginTextEdit(ItemTextField.Contents);
        editor.Xaml = "typed once";
        page.MarkContentsDirty();
        editor.Xaml = "typed twice";
        page.MarkContentsDirty();
        Assert.AreEqual("Undo: Edit contents", page.History.UndoToolTip, "the typing is offered as a pending step while the editor has the focus");

        page.EndTextEdit();

        Assert.AreEqual(1, page.PageUndoCount, "all the typing of one focus visit is ONE step");
        Assert.AreEqual("Undo: Edit contents", page.History.UndoToolTip);
        Assert.AreEqual("typed twice", page.Draft.Contents);

        page.History.UndoCommand.Execute(null);
        Assert.AreEqual("", page.Draft.Contents, "Undo restores the previous Contents");
        Assert.IsFalse(page.ContentsDirty, "a restore is not typing");
        Assert.AreEqual("Redo: Edit contents", page.History.RedoToolTip);

        page.History.RedoCommand.Execute(null);
        Assert.AreEqual("typed twice", page.Draft.Contents);
        Assert.IsFalse(page.ContentsDirty);
    }

    [TestMethod, TestCategory("Unit")]
    public void Typing_MarksDirtyAndEnablesSave_BeforeAnySerialization_AndSyncSerializesOnce()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed("Pay rent")[0];
        using var page = fixture.NewItemPage(item.Id);
        var editor = new FakeEditor { Xaml = "typed" };
        page.AttachContentsEditor(editor);

        page.BeginTextEdit(ItemTextField.Contents);
        page.MarkContentsDirty();
        page.MarkContentsDirty();
        page.MarkContentsDirty();

        Assert.AreEqual(0, editor.SerializeCalls, "TextChanged never serializes (research Pitfall 1)");
        Assert.IsTrue(page.HasChanges);
        Assert.IsTrue(page.SaveCommand.CanExecute(null), "Save is available before any serialization");
        Assert.AreEqual("", page.Draft.Contents);

        page.SyncContents();
        page.SyncContents();

        Assert.AreEqual(1, editor.SerializeCalls, "one serialization for all the typing");
        Assert.AreEqual("typed", page.Draft.Contents);
        Assert.IsFalse(page.ContentsDirty);
    }

    [TestMethod, TestCategory("Unit")]
    public void TypeThenDelete_InAVisit_LeavesNoStep_NoChange_AndSaveDisabled()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed("Pay rent")[0];
        using var page = fixture.NewItemPage(item.Id);
        var editor = new FakeEditor { Xaml = "" };
        page.AttachContentsEditor(editor);

        page.BeginTextEdit(ItemTextField.Contents);
        page.MarkContentsDirty();
        page.SyncContents();
        page.EndTextEdit();

        Assert.IsFalse(page.HasChanges);
        Assert.IsFalse(page.SaveCommand.CanExecute(null));
        Assert.AreEqual(0, page.PageUndoCount, "the visit changed nothing: no step");
    }

    [TestMethod, TestCategory("Unit")]
    public void UndoShortcut_WhileTheEditorHasTheFocus_IsNativeOnly()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed("Pay rent")[0];
        using var page = fixture.NewItemPage(item.Id);
        page.AttachContentsEditor(new FakeEditor { Xaml = "typed" });
        var nativeUndos = 0;
        var nativeRedos = 0;
        page.NativeUndoRequested += (_, _) => nativeUndos++;
        page.NativeRedoRequested += (_, _) => nativeRedos++;

        page.BeginTextEdit(ItemTextField.Contents);
        page.MarkContentsDirty();
        page.UndoFromShortcut();
        page.RedoFromShortcut();

        Assert.AreEqual(1, nativeUndos);
        Assert.AreEqual(1, nativeRedos);
        Assert.AreEqual(0, page.PageUndoCount, "the page history is untouched");
        Assert.AreEqual(0, page.PageRedoCount);
    }

    [TestMethod, TestCategory("Unit")]
    public void Save_WithUnsyncedTyping_SavesWhatWasTyped()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed("Pay rent")[0];
        using var page = fixture.NewItemPage(item.Id);

        // A real stored document: Save checks a changed Contents against the allowlist (D-15, R-4).
        var typed = $"<FlowDocument xmlns=\"{Presentation}\"><Paragraph>typed</Paragraph></FlowDocument>";
        page.AttachContentsEditor(new FakeEditor { Xaml = typed });

        page.BeginTextEdit(ItemTextField.Contents);
        page.MarkContentsDirty();
        Assert.IsTrue(page.TrySave(), "Ctrl+S with the caret still in the editor");

        Assert.AreEqual(typed, fixture.Items.FindById(item.Id)!.Contents);
        Assert.IsFalse(page.HasChanges);
        Assert.AreEqual(0, page.PageUndoCount, "a Save leaves nothing to undo");
    }

    [TestMethod, TestCategory("Unit")]
    public void Close_WithUnsyncedTyping_AsksFirst()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed("Pay rent")[0];
        var closes = 0;
        fixture.Navigator.ItemCloseRequested += (_, _) => closes++;
        using var page = fixture.NewItemPage(item.Id);
        page.AttachContentsEditor(new FakeEditor { Xaml = "typed" });
        page.BeginTextEdit(ItemTextField.Contents);
        page.MarkContentsDirty();

        page.CloseCommand.Execute(null);

        Assert.IsNotNull(fixture.UnsavedChangesDialog, "an unsynced edit counts as an unsaved change");
        Assert.AreEqual(0, closes);
    }

    [TestMethod, TestCategory("Unit")]
    public void Close_AfterTypeThenDelete_ClosesSilently()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed("Pay rent")[0];
        var closes = 0;
        fixture.Navigator.ItemCloseRequested += (_, _) => closes++;
        using var page = fixture.NewItemPage(item.Id);
        page.AttachContentsEditor(new FakeEditor { Xaml = "" });
        page.BeginTextEdit(ItemTextField.Contents);
        page.MarkContentsDirty();

        page.CloseCommand.Execute(null);

        Assert.AreEqual(1, closes, "the sync before the check shows the draft equals the ITEM");
        Assert.IsFalse(fixture.Dialogs.IsOpen);
    }

    // ----- A Contents that cannot be serialized (D-30, Phase 4 review WR-04, T-06-43) -----

    private const string NoticeTitle = "The Contents could not be saved";

    private static void AssertOneSerializationNotice(BacklogFixture fixture)
    {
        Assert.AreEqual(1, fixture.Notifications.Items.Count, "one notice");
        Assert.AreEqual(NoticeTitle, fixture.Notifications.Items[0].Title);
        StringAssert.EndsWith(fixture.Notifications.Items[0].Detail, "Your data is unchanged.");
    }

    // Tracer (D-30, WR-04): Save with a Contents the serializer cannot write: nothing is written, one notice, the draft is kept.
    [TestMethod, TestCategory("Unit")]
    public void Save_WhenTheContentsCannotBeSerialized_WritesNothing_ShowsOneNotice_AndKeepsTheDraft_ThenSavesOnceItCan()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed("Pay rent")[0];
        using var page = fixture.NewItemPage(item.Id);
        var typed = $"<FlowDocument xmlns=\"{Presentation}\"><Paragraph>typed</Paragraph></FlowDocument>";
        var editor = new FakeEditor { Xaml = typed, Failure = new InvalidOperationException("The document could not be written.") };
        page.AttachContentsEditor(editor);
        page.BeginTextEdit(ItemTextField.Contents);
        page.MarkContentsDirty();
        page.Title = "Pay the rent";

        var saved = page.TrySave();

        Assert.IsFalse(saved, "Save refuses while the Contents is unsynchronized");
        AssertOneSerializationNotice(fixture);
        StringAssert.Contains(fixture.Notifications.Items[0].Detail, "The document could not be written.");
        Assert.IsTrue(page.ContentsDirty, "the typing is still the editor's: nothing was lost");
        Assert.IsTrue(page.HasChanges);
        Assert.AreEqual("Pay the rent", page.Title, "the draft is kept as the USER typed it");
        var stored = fixture.Items.FindById(item.Id)!;
        Assert.AreEqual("Pay rent", stored.Title, "nothing was written to the store");
        Assert.AreEqual("", stored.Contents);

        editor.Failure = null;
        Assert.IsTrue(page.TrySave(), "once the editor serializes again, Save succeeds");

        Assert.AreEqual(1, fixture.Notifications.Items.Count, "the notice count does not grow");
        Assert.AreEqual(typed, fixture.Items.FindById(item.Id)!.Contents);
        Assert.IsFalse(page.ContentsDirty);
        Assert.IsFalse(page.HasChanges);
    }

    [TestMethod, TestCategory("Unit")]
    public void Close_WhenTheContentsCannotBeSerialized_ShowsOneNotice_AndStillAsksBeforeLosingTheTyping()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed("Pay rent")[0];
        var closes = 0;
        fixture.Navigator.ItemCloseRequested += (_, _) => closes++;
        using var page = fixture.NewItemPage(item.Id);
        page.AttachContentsEditor(new FakeEditor { Failure = new InvalidOperationException("cannot write") });
        page.BeginTextEdit(ItemTextField.Contents);
        page.MarkContentsDirty();

        page.CloseCommand.Execute(null);

        AssertOneSerializationNotice(fixture);
        Assert.IsNotNull(fixture.UnsavedChangesDialog, "the unsynced typing counts as an unsaved change");
        Assert.AreEqual(0, closes);
        Assert.IsTrue(page.ContentsDirty);
    }

    [TestMethod, TestCategory("Unit")]
    public void Undo_WhenTheContentsCannotBeSerialized_ShowsOneNotice_AndNeitherUndoesNorLosesTheTyping()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed("Pay rent")[0];
        using var page = fixture.NewItemPage(item.Id);
        var editor = new FakeEditor();
        page.AttachContentsEditor(editor);

        page.BeginTextEdit(ItemTextField.Title);
        page.Title = "Pay the rent";
        page.EndTextEdit();
        Assert.AreEqual(1, page.PageUndoCount);

        page.BeginTextEdit(ItemTextField.Contents);
        page.MarkContentsDirty();
        editor.Failure = new InvalidOperationException("cannot write");

        page.History.UndoCommand.Execute(null);

        AssertOneSerializationNotice(fixture);
        Assert.AreEqual("Pay the rent", page.Title, "the Undo did not run over the typing");
        Assert.AreEqual(1, page.PageUndoCount);
        Assert.IsTrue(page.ContentsDirty, "the typing is kept");
    }

    [TestMethod, TestCategory("Unit")]
    public async Task EditLink_WhenTheContentsCannotBeSerialized_ShowsOneNotice_AndPushesNoStep()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed("Pay rent")[0];
        using var page = fixture.NewItemPage(item.Id);
        var editor = new FakeEditor { Failure = new InvalidOperationException("cannot write") };
        page.AttachContentsEditor(editor);

        var running = page.EditLinkCommand.ExecuteAsync(null);
        var dialog = fixture.Dialogs.Current as LinkDialogViewModel
            ?? throw new AssertFailedException("The link dialog is not open.");
        dialog.Caption = "portal";
        dialog.Target = "https://example.com";
        dialog.ConfirmCommand.Execute(null);
        await running;

        AssertOneSerializationNotice(fixture);
        Assert.AreEqual(0, page.PageUndoCount, "no \"Set link\" step");
        Assert.IsTrue(page.ContentsDirty, "the editor holds a link the draft does not hold yet");
        Assert.IsTrue(page.HasChanges);
    }

    [TestMethod, TestCategory("Wpf")]
    public void OneFocusVisit_IsOneStep_AndPageUndoRedoReloadTheEditor_WithNoNativeUndoLeft()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed("Pay rent")[0];

        WpfTestHost.Run(() =>
        {
            using var host = PageHost.Open(fixture, item.Id);
            var title = WpfTestHost.Find<TextBox>(host.View, "ItemPage.Title");
            var undo = WpfTestHost.Find<Button>(host.View, "History.Undo");
            var redo = WpfTestHost.Find<Button>(host.View, "History.Redo");

            host.FocusEditor();
            host.Editor.AppendText("abc");
            host.Editor.AppendText("def");
            host.Editor.SelectAll();
            EditingCommands.ToggleBold.Execute(null, host.Editor);
            Assert.IsTrue(host.Editor.CanUndo, "the typing is a native undo unit (the check is meaningful)");
            title.Focus();
            WpfTestHost.DoIdle();

            Assert.AreEqual(1, host.Page.PageUndoCount, "typing and formatting of one visit are ONE step");
            Assert.AreEqual("Undo: Edit contents", undo.ToolTip);
            Assert.IsFalse(host.Page.ContentsDirty, "leaving the editor forced the sync");
            StringAssert.StartsWith(host.Page.Draft.Contents, "<FlowDocument");
            Assert.IsFalse(host.Editor.CanUndo, "native undo is empty after leaving");

            WpfTestHost.Click(undo);
            WpfTestHost.DoIdle();
            Assert.AreEqual("", host.Page.Draft.Contents);
            Assert.AreEqual("", Describe(host.Editor.Document).Text, "Undo reloaded the editor from the restored draft");
            Assert.IsFalse(host.Page.ContentsDirty, "a restore does not mark the Contents dirty");
            Assert.IsFalse(host.Editor.CanUndo, "native undo is empty after a page Undo");
            Assert.AreEqual("Redo: Edit contents", redo.ToolTip);

            WpfTestHost.Click(redo);
            WpfTestHost.DoIdle();
            var (text, weight) = Describe(host.Editor.Document);
            Assert.AreEqual("abcdef", text, "Redo reloaded the typed document");
            Assert.AreEqual(FontWeights.Bold, weight);
            Assert.IsFalse(host.Page.ContentsDirty);
            Assert.IsFalse(host.Editor.CanUndo, "native undo is empty after a page Redo");
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void UndoShortcut_InTheFocusedEditor_IsTheEditorsOwnUndo_AndSaveEmptiesItsUndo()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed("Pay rent")[0];

        WpfTestHost.Run(() =>
        {
            using var host = PageHost.Open(fixture, item.Id);
            host.FocusEditor();
            host.Editor.AppendText("abc");
            Assert.IsTrue(host.Editor.CanUndo);

            host.Page.UndoFromShortcut();
            WpfTestHost.DoEvents();

            Assert.AreEqual("", Describe(host.Editor.Document).Text, "the editor undid its own typing");
            Assert.AreEqual(0, host.Page.PageUndoCount, "the page history was not touched");
            Assert.IsTrue(host.Editor.CanRedo);

            host.Page.RedoFromShortcut();
            WpfTestHost.DoEvents();
            Assert.AreEqual("abc", Describe(host.Editor.Document).Text, "the editor redid its own typing");
            Assert.AreEqual(0, host.Page.PageRedoCount);

            WpfTestHost.Click(WpfTestHost.Find<Button>(host.View, "ItemPage.Save"));
            WpfTestHost.DoIdle();
            Assert.IsFalse(host.Editor.CanUndo, "native undo is empty after Save");
            Assert.AreEqual(0, host.Page.PageUndoCount, "a Save leaves nothing to undo");
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void TypingMarksDirty_TheDebounceTickSerializesIt_AndTheTimerFiresOnItsOwn()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed("Pay rent")[0];

        WpfTestHost.Run(() =>
        {
            using var host = PageHost.Open(fixture, item.Id);
            var view = FindDescendant<ContentsEditorView>(host.View)!;

            host.FocusEditor();
            host.Editor.AppendText("abc");
            Assert.IsTrue(host.Page.ContentsDirty);
            Assert.IsTrue(host.Page.SaveCommand.CanExecute(null), "Save is enabled before any serialization");
            Assert.AreEqual("", host.Page.Draft.Contents, "nothing was serialized per keystroke");

            view.RunSyncTick();
            Assert.IsFalse(host.Page.ContentsDirty);
            StringAssert.StartsWith(host.Page.Draft.Contents, "<FlowDocument");

            host.Editor.AppendText("def");
            Assert.IsTrue(host.Page.ContentsDirty);
            PumpFor(TimeSpan.FromMilliseconds(1400));
            Assert.IsFalse(host.Page.ContentsDirty, "the debounce timer synced the Contents on its own");
            StringAssert.Contains(host.Page.Draft.Contents, "abcdef");
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void TypeThenDelete_InTheRealEditor_IsNoChangeAndNoStep()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed("Pay rent")[0];

        WpfTestHost.Run(() =>
        {
            using var host = PageHost.Open(fixture, item.Id);
            var title = WpfTestHost.Find<TextBox>(host.View, "ItemPage.Title");

            host.FocusEditor();
            host.Editor.AppendText("x");
            host.Editor.SelectAll();
            host.Editor.Selection.Text = "";
            title.Focus();
            WpfTestHost.DoIdle();

            Assert.IsFalse(host.Page.HasChanges);
            Assert.IsFalse(host.Page.SaveCommand.CanExecute(null));
            Assert.AreEqual(0, host.Page.PageUndoCount, "no step for a visit that changed nothing");
        });
    }

    // Lets the dispatcher run (timers, layout) for the given time.
    private static void PumpFor(TimeSpan time)
    {
        var frame = new System.Windows.Threading.DispatcherFrame();
        var timer = new System.Windows.Threading.DispatcherTimer { Interval = time };
        timer.Tick += (_, _) =>
        {
            timer.Stop();
            frame.Continue = false;
        };
        timer.Start();
        System.Windows.Threading.Dispatcher.PushFrame(frame);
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
