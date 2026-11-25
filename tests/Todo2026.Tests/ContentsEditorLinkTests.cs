using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using Todo2026.App.Services;
using Todo2026.App.ViewModels;
using Todo2026.App.Views;
using Todo2026.Core.Contents;
using Todo2026.Core.Domain;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

// Embedded links of the Contents open (EditItem.OpenLink, Open LINK; ITEM-18, D-03, D-25): in the editable editor a Ctrl+Click on
// a link hands its stored target (NavigateUri.OriginalString) to the page's OpenLinkCommand and leaves the caret and the selection
// where they were; a plain click is the editor's own (it places the caret); with the editor read-only a plain click opens. The
// gestures are driven through the view's public methods with constructed points and modifiers, never the real mouse, and the
// launcher is the fixture's fake: nothing is ever launched.
[TestClass]
public sealed class ContentsEditorLinkTests
{
    private static readonly DateOnly Today = new(2026, 11, 25);

    // A real ITEM PAGE view over a page whose Contents hold two embedded links: "file caption" in the middle of the first line, and
    // "last link" at the end of the second one. The first targets an existing file (a space and a '#' in its name) in the fixture's
    // folder, so the opener's checks pass and the fake launcher records it.
    private sealed class EditorHost : IDisposable
    {
        private EditorHost(BacklogFixture fixture, ItemPageViewModel page, ItemPageView view, Window window, string target)
        {
            Fixture = fixture;
            Page = page;
            View = view;
            Window = window;
            Target = target;
            Editor = WpfTestHost.Find<RichTextBox>(view, "ItemPage.Contents");
            ContentsView = FindDescendant<ContentsEditorView>(view)
                ?? throw new AssertFailedException("The ITEM PAGE has no Contents editor view.");
        }

        public BacklogFixture Fixture { get; }

        public ItemPageViewModel Page { get; }

        public ItemPageView View { get; }

        public Window Window { get; }

        public string Target { get; }

        public RichTextBox Editor { get; }

        public ContentsEditorView ContentsView { get; }

        public static EditorHost Open(BacklogFixture fixture)
        {
            var folder = Path.Combine(fixture.DataPath, "My Docs");
            Directory.CreateDirectory(folder);
            var target = Path.Combine(folder, "a b #1.docx");
            File.WriteAllText(target, "not a real document");

            var item = Item.Create("Pay rent", "", Today.AddDays(-1));
            var document = new FlowDocument();
            document.Blocks.Add(new Paragraph(new Run("See the ")) { Inlines = { Link("file caption", target), new Run(" now") } });
            document.Blocks.Add(new Paragraph(new Run("Also ")) { Inlines = { Link("last link", "https://example.com/last") } });
            item.Contents = ContentsCodec.Serialize(document);
            var id = fixture.Seed(item)[0].Id;

            var page = fixture.NewItemPage(id);
            var view = new ItemPageView { DataContext = page };
            var window = WpfTestHost.Show(view);
            var host = new EditorHost(fixture, page, view, window, target);
            host.Editor.UpdateLayout();
            return host;
        }

        public Hyperlink LinkCaptioned(string caption) =>
            LinksOf(Editor.Document).Single(link => ContentsLinks.CaptionOf(link) == caption);

        // A point inside the caption of the link, in the editor's coordinates (the space GetPositionFromPoint reads).
        public Point InsideCaption(string caption)
        {
            var link = LinkCaptioned(caption);
            var rect = link.ContentStart.GetPositionAtOffset(2)!.GetCharacterRect(LogicalDirection.Forward);
            return new Point(rect.X + 1, rect.Y + (rect.Height / 2));
        }

        // A point on the line of the link but in the empty area right of its last character.
        public Point RightOfTheLineOf(string caption)
        {
            var link = LinkCaptioned(caption);
            var end = link.ContentEnd.GetCharacterRect(LogicalDirection.Backward);
            var x = Math.Max(end.X + 60, Editor.ActualWidth - 30);
            return new Point(x, end.Y + (end.Height / 2));
        }

        public int CaretOffset => Editor.CaretPosition.GetOffsetToPosition(Editor.Document.ContentStart);

        // Waits (pumping the dispatcher) until the fake launcher started something or the time is up.
        public void WaitForLaunch(TimeSpan limit)
        {
            var clock = Stopwatch.StartNew();
            while (Fixture.Launcher.Started.Count == 0 && clock.Elapsed < limit)
            {
                WpfTestHost.DoEvents();
            }
        }

        // Lets a launch that should not happen have every chance to happen.
        public void Settle() => WaitForLaunch(TimeSpan.FromMilliseconds(300));

        public void Dispose()
        {
            Window.Close();
            Page.Dispose();
        }
    }

    private static Hyperlink Link(string caption, string target) =>
        new(new Run(caption)) { NavigateUri = new Uri(target, UriKind.RelativeOrAbsolute) };

    // D-03, ITEM-18 tracer: Ctrl+Click on an embedded link opens its stored target through the page's command and the shared
    // opener; the click is consumed, so the caret offset and the (empty) selection stay as they were.
    [TestMethod, TestCategory("Wpf")]
    public void CtrlClickOnAnEmbeddedLink_OpensItsStoredTarget_AndKeepsTheCaret()
    {
        using var fixture = BacklogFixture.Create(Today);
        WpfTestHost.Run(() =>
        {
            using var host = EditorHost.Open(fixture);
            host.Editor.Focus();
            host.Editor.CaretPosition = host.Editor.Document.ContentStart.GetPositionAtOffset(3)!;
            WpfTestHost.DoEvents();
            var caret = host.CaretOffset;

            var opened = host.ContentsView.TryOpenLinkAt(host.InsideCaption("file caption"), ModifierKeys.Control);
            host.WaitForLaunch(TimeSpan.FromSeconds(5));

            Assert.IsTrue(opened, "a Ctrl+Click on a link is an open gesture and is consumed");
            Assert.AreEqual(host.Target, string.Join("|", host.Fixture.Launcher.Started), "the target is started exactly as stored");
            Assert.AreEqual(caret, host.CaretOffset, "the caret does not move");
            Assert.IsTrue(host.Editor.Selection.IsEmpty, "nothing is selected");
            Assert.IsFalse(host.Page.HasChanges, "opening is never an edit");
        });
    }

    // D-03: a plain click on a link in the editable Contents is the editor's own: it is left to the editor and opens nothing.
    [TestMethod, TestCategory("Wpf")]
    public void PlainClickOnAnEmbeddedLink_WhileEditable_OpensNothing()
    {
        using var fixture = BacklogFixture.Create(Today);
        WpfTestHost.Run(() =>
        {
            using var host = EditorHost.Open(fixture);

            var opened = host.ContentsView.TryOpenLinkAt(host.InsideCaption("file caption"), ModifierKeys.None);
            host.Settle();

            Assert.IsFalse(opened, "the click is left to the editor, which places the caret");
            Assert.AreEqual(0, host.Fixture.Launcher.Started.Count);
        });
    }

    // D-25: GetPositionFromPoint(snapToText: false). A Ctrl+Click right of the last character of a line that ends with a link is
    // not on the link (snapping to the text would find it).
    [TestMethod, TestCategory("Wpf")]
    public void CtrlClickRightOfTheEndOfALine_OpensNothing()
    {
        using var fixture = BacklogFixture.Create(Today);
        WpfTestHost.Run(() =>
        {
            using var host = EditorHost.Open(fixture);
            var point = host.RightOfTheLineOf("last link");

            Assert.IsNull(ContentsLinks.LinkAt(host.Editor, point), "no link right of the line");
            var opened = host.ContentsView.TryOpenLinkAt(point, ModifierKeys.Control);
            host.Settle();

            Assert.IsFalse(opened);
            Assert.AreEqual(0, host.Fixture.Launcher.Started.Count);
        });
    }

    // The hit test finds the link under a point inside its caption, and nothing on plain text.
    [TestMethod, TestCategory("Wpf")]
    public void LinkAt_FindsTheLinkUnderAPoint()
    {
        using var fixture = BacklogFixture.Create(Today);
        WpfTestHost.Run(() =>
        {
            using var host = EditorHost.Open(fixture);
            var link = host.LinkCaptioned("file caption");

            Assert.AreSame(link, ContentsLinks.LinkAt(host.Editor, host.InsideCaption("file caption")));
            var plain = host.Editor.Document.ContentStart.GetPositionAtOffset(4)!.GetCharacterRect(LogicalDirection.Forward);
            Assert.IsNull(ContentsLinks.LinkAt(host.Editor, new Point(plain.X + 1, plain.Y + (plain.Height / 2))));
        });
    }

    // D-03: with the editor read-only (the mode Phase 6 wires) a plain click on a link opens it.
    [TestMethod, TestCategory("Wpf")]
    public void PlainClickOnAnEmbeddedLink_WhileReadOnly_OpensIt()
    {
        using var fixture = BacklogFixture.Create(Today);
        WpfTestHost.Run(() =>
        {
            using var host = EditorHost.Open(fixture);
            host.Editor.IsReadOnly = true;

            var opened = host.ContentsView.TryOpenLinkAt(host.InsideCaption("last link"), ModifierKeys.None);
            host.WaitForLaunch(TimeSpan.FromSeconds(5));

            Assert.IsTrue(opened);
            Assert.AreEqual("https://example.com/last", string.Join("|", host.Fixture.Launcher.Started));
        });
    }

    // Nothing opens behind an open dialog.
    [TestMethod, TestCategory("Wpf")]
    public void CtrlClickOnAnEmbeddedLink_WhileADialogIsOpen_OpensNothing()
    {
        using var fixture = BacklogFixture.Create(Today);
        WpfTestHost.Run(() =>
        {
            using var host = EditorHost.Open(fixture);
            host.Page.AddLinkCommand.Execute(null);
            WpfTestHost.DoEvents();
            Assert.IsTrue(host.Fixture.Dialogs.IsOpen, "the link dialog is open");

            var opened = host.ContentsView.TryOpenLinkAt(host.InsideCaption("file caption"), ModifierKeys.Control);
            host.Settle();

            Assert.IsFalse(opened);
            Assert.AreEqual(0, host.Fixture.Launcher.Started.Count);
        });
    }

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

    private static T? FindDescendant<T>(DependencyObject root) where T : DependencyObject
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is T found)
            {
                return found;
            }

            if (FindDescendant<T>(child) is { } deeper)
            {
                return deeper;
            }
        }

        return null;
    }
}
