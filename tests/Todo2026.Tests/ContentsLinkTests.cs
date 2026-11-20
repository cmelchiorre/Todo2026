using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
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

// Embedded links of the Contents editor (ITEM-06, Edit ITEM Contents 3, 3a, 3b): Ctrl+K and the toolbar button open the link
// dialog, a confirmed link is a Hyperlink whose target is kept verbatim (NavigateUri.OriginalString), and the link is its own
// page-history step ("Set link" / "Edit link"). Nothing here opens a link: that is Phase 5 (D-OPEN-5).
[TestClass]
public sealed class ContentsLinkTests
{
    private static readonly DateOnly Today = new(2026, 11, 20);

    // A real ITEM PAGE view over a page view model, shown in a plain window. Disposing closes both.
    private sealed class LinkHost : IDisposable
    {
        private LinkHost(BacklogFixture fixture, ItemPageViewModel page, ItemPageView view, Window window)
        {
            Fixture = fixture;
            Page = page;
            View = view;
            Window = window;
            Editor = WpfTestHost.Find<RichTextBox>(view, "ItemPage.Contents");
            ContentsView = FindDescendant<ContentsEditorView>(view)!;
        }

        public BacklogFixture Fixture { get; }

        public ItemPageViewModel Page { get; }

        public ItemPageView View { get; }

        public Window Window { get; }

        public RichTextBox Editor { get; }

        public ContentsEditorView ContentsView { get; }

        public static LinkHost Open(BacklogFixture fixture, Guid id)
        {
            var page = fixture.NewItemPage(id);
            var view = new ItemPageView { DataContext = page };
            var window = WpfTestHost.Show(view);
            var host = new LinkHost(fixture, page, view, window);
            host.Editor.UpdateLayout();
            return host;
        }

        public LinkDialogViewModel Dialog =>
            Fixture.Dialogs.Current as LinkDialogViewModel ?? throw new AssertFailedException("The link dialog is not open.");

        // The way a click or a Tab puts the caret in the editor.
        public void FocusEditor()
        {
            Editor.Focus();
            WpfTestHost.DoEvents();
        }

        // Selects the first occurrence of the text (a plain run of the document).
        public void Select(string text)
        {
            var range = FindText(Editor.Document, text);
            Editor.Selection.Select(range.Start, range.End);
        }

        public void Dispose()
        {
            Window.Close();
            Page.Dispose();
        }
    }

    // The text of a document as the first TextRange that holds it, mapped through the text runs (offsets inside a run are chars).
    private static TextRange FindText(FlowDocument document, string text)
    {
        for (var pointer = document.ContentStart; pointer is not null; pointer = pointer.GetNextContextPosition(LogicalDirection.Forward))
        {
            if (pointer.GetPointerContext(LogicalDirection.Forward) != TextPointerContext.Text)
            {
                continue;
            }

            var inRun = pointer.GetTextInRun(LogicalDirection.Forward);
            var index = inRun.IndexOf(text, StringComparison.Ordinal);
            if (index >= 0)
            {
                return new TextRange(pointer.GetPositionAtOffset(index), pointer.GetPositionAtOffset(index + text.Length));
            }
        }

        throw new AssertFailedException($"The text '{text}' is not in one run of the document.");
    }

    private static string RichContents(string text) =>
        ContentsCodec.Serialize(new FlowDocument(new Paragraph(new Run(text))));

    private static Guid SeedWithContents(BacklogFixture fixture, string text)
    {
        var item = Item.Create("Pay rent", "", Today.AddDays(-1));
        item.Contents = RichContents(text);
        return fixture.Seed(item)[0].Id;
    }

    // Every Hyperlink of a document, in document order.
    private static List<Hyperlink> LinksOf(FlowDocument document)
    {
        var links = new List<Hyperlink>();
        Collect(document, links);
        return links;

        static void Collect(object node, List<Hyperlink> into)
        {
            if (node is Hyperlink link)
            {
                into.Add(link);
            }

            if (node is DependencyObject element)
            {
                foreach (var child in LogicalTreeHelper.GetChildren(element))
                {
                    Collect(child, into);
                }
            }
        }
    }

    private static string CaptionOf(Hyperlink link) => new TextRange(link.ContentStart, link.ContentEnd).Text;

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

    // ITEM-06 tracer: select text, Ctrl+K (the command), enter a target, confirm: an embedded link is in the document and the
    // draft as the page step "Set link", and it survives Save and a reopen of the store with the target verbatim.
    [TestMethod, TestCategory("Wpf")]
    [DataRow(ContentsCorpus.SpacedTarget)]
    [DataRow(ContentsCorpus.RelativeTarget)]
    [DataRow(ContentsCorpus.UncTarget)]
    [DataRow("https://example.com/a?b=1#c")]
    public void SelectingText_AndConfirmingALinkTarget_EmbedsItAsOneStepSetLink_AndItSurvivesSaveAndReopen(string target)
    {
        using var folder = new TempFolder();
        Guid id;
        using (var store = StoreFile.OpenOrCreate(folder.Path, mayCreateFolder: false))
        {
            var fixture = BacklogFixture.Over(store.Database!, Today);
            id = SeedWithContents(fixture, "Pay at rent portal today");

            WpfTestHost.Run(() =>
            {
                using var host = LinkHost.Open(fixture, id);
                host.FocusEditor();
                host.Select("rent portal");
                var contentsBefore = host.Page.Draft.Contents;

                host.Page.EditLinkCommand.Execute(null);

                var dialog = host.Dialog;
                Assert.AreEqual("Link", dialog.Heading);
                Assert.AreEqual("rent portal", dialog.Caption, "the caption is prefilled from the selection");
                Assert.AreEqual("", dialog.Target);

                dialog.Target = target;
                dialog.ConfirmCommand.Execute(null);
                WpfTestHost.DoEvents();

                var link = LinksOf(host.Editor.Document).Single();
                Assert.AreEqual("rent portal", CaptionOf(link));
                Assert.AreEqual(target, link.NavigateUri.OriginalString, "the target is kept verbatim");
                Assert.AreNotEqual(contentsBefore, host.Page.Draft.Contents, "the link is in the draft");
                Assert.AreEqual(1, host.Page.PageUndoCount, "the link is ONE page step");
                Assert.AreEqual("Undo: Set link", host.Page.History.UndoToolTip);
                Assert.IsFalse(host.Page.ContentsDirty, "the draft already holds the link");

                Assert.IsTrue(host.Page.TrySave());
            });

            // A new ITEM PAGE over the same store.
            AssertStoredLink(fixture, id, target);
        }

        // The store reopened from its folder.
        using var reopened = StoreFile.OpenOrCreate(folder.Path, mayCreateFolder: false);
        AssertStoredLink(BacklogFixture.Over(reopened.Database!, Today), id, target);
    }

    private static void AssertStoredLink(BacklogFixture fixture, Guid id, string target)
    {
        var stored = fixture.Items.FindById(id)!.Contents;
        Assert.IsTrue(ContentsXaml.TryValidate(stored, out var reason), "the stored document passes the whitelist: " + reason);
        var plain = ContentsXaml.ToPlainText(stored);
        StringAssert.Contains(plain, "Pay at");
        StringAssert.Contains(plain, "today");
        Assert.IsFalse(plain.Contains("rent portal", StringComparison.Ordinal), "the filter never sees the link caption");
        Assert.IsFalse(plain.Contains(target, StringComparison.Ordinal), "nor its target");

        WpfTestHost.Run(() =>
        {
            using var host = LinkHost.Open(fixture, id);
            var link = LinksOf(host.Editor.Document).Single();
            Assert.AreEqual("rent portal", CaptionOf(link));
            Assert.AreEqual(target, link.NavigateUri.OriginalString);
            Assert.IsFalse(host.Page.HasChanges, "loading the link is not an edit");
        });
    }

    // Ctrl+K is a KeyBinding on the editor view made from the registry row; the toolbar button runs the same command, and the
    // command is off while a dialog is open.
    [TestMethod, TestCategory("Wpf")]
    public void CtrlK_IsBoundOnTheEditorView_TheToolbarButtonRunsTheSameCommand_AndItIsOffWhileADialogIsOpen()
    {
        using var fixture = BacklogFixture.Create(Today);
        var id = SeedWithContents(fixture, "Pay at rent portal today");

        WpfTestHost.Run(() =>
        {
            using var host = LinkHost.Open(fixture, id);

            var binding = host.ContentsView.InputBindings.OfType<KeyBinding>().Single(b => b.Key == Key.K && b.Modifiers == ModifierKeys.Control);
            Assert.AreSame(host.Page.EditLinkCommand, binding.Command, "Ctrl+K runs the page's link command");

            var button = WpfTestHost.Find<Button>(host.View, "ItemPage.Contents.Link");
            Assert.IsFalse(button.Focusable, "the toolbar never takes the focus from the editor");
            Assert.IsTrue(host.Page.EditLinkCommand.CanExecute(null));

            host.FocusEditor();
            host.Select("rent portal");
            WpfTestHost.Click(button);

            Assert.IsInstanceOfType<LinkDialogViewModel>(fixture.Dialogs.Current, "the button opens the same dialog");
            Assert.IsFalse(host.Page.EditLinkCommand.CanExecute(null), "off while a dialog is open");
            host.Dialog.CancelCommand.Execute(null);
            WpfTestHost.DoEvents();
            Assert.IsTrue(host.Page.EditLinkCommand.CanExecute(null), "on again after the dialog closed");
        });
    }
}
