using System.IO;
using System.Windows;
using System.Windows.Controls;
using Todo2026.App.Services.Drops;
using Todo2026.App.ViewModels;
using Todo2026.App.ViewModels.Dialogs;
using Todo2026.App.Views;
using Todo2026.App.Views.Dialogs;
using Todo2026.Core.Links;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

// A drop on the Links control of the ITEM PAGE (Add LINK to ITEM (Drag and Drop); ITEM-12, INTEG-02, D-08, D-09, D-10): one item
// opens the link dialog with a read-only Target; Confirm adds the LINK at the end as the step "Add LINK '<caption>'", Cancel adds
// nothing. Behaviour is asserted on the view model with real WPF DataObjects.
[TestClass]
public sealed class ItemPageDropTests
{
    private static readonly DateOnly Today = new(2026, 11, 26);

    private static LinkDialogViewModel LinkDialog(BacklogFixture fixture) =>
        fixture.Dialogs.Current as LinkDialogViewModel ?? throw new AssertFailedException("The link dialog is not open.");

    private static string NewFile(TempFolder temp, string name)
    {
        Directory.CreateDirectory(temp.Combine("x y"));
        var file = temp.Combine("x y", name);
        File.WriteAllBytes(file, [1]);
        return file;
    }

    // ITEM-12, INTEG-02 tracer: one file dropped opens "Link" with the Target read-only showing the absolute path, the Caption
    // pre-filled with the file name including its extension and the first focus in the Caption; Confirm appends the LINK as the
    // step "Add LINK 'Rechnung März.pdf'".
    [TestMethod, TestCategory("Unit")]
    public async Task OneFileDropped_OpensTheReadOnlyTargetDialog_AndConfirmAppendsTheLink()
    {
        using var temp = new TempFolder();
        var file = NewFile(temp, "Rechnung März.pdf");
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed("Pay rent")[0];
        using var page = fixture.NewItemPage(item.Id);

        var drop = page.DropAsync(DropReaderTests.FileDrop(file));
        var dialog = LinkDialog(fixture);
        Assert.AreEqual("Link", dialog.Heading);
        Assert.IsTrue(dialog.IsTargetReadOnly);
        Assert.AreEqual(file, dialog.Target);
        Assert.AreEqual("Rechnung März.pdf", dialog.Caption);
        Assert.IsFalse(dialog.FocusTargetFirst, "focus starts in the Caption");

        dialog.ConfirmCommand.Execute(null);
        await drop;

        Assert.AreEqual(LinkList.From([new LinkDraft("Rechnung März.pdf", file)]), page.Draft.Links);
        Assert.AreEqual("Undo: Add LINK 'Rechnung März.pdf'", page.History.UndoToolTip);
        Assert.AreEqual(1, page.PageUndoCount);
    }

    // Add LINK (Drag and Drop) 4b: Cancel adds nothing and records no step.
    [TestMethod, TestCategory("Unit")]
    public async Task CancellingTheDropDialog_AddsNothing()
    {
        using var temp = new TempFolder();
        var file = NewFile(temp, "a.txt");
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed("Pay rent")[0];
        using var page = fixture.NewItemPage(item.Id);
        var before = page.Draft;

        var drop = page.DropAsync(DropReaderTests.FileDrop(file));
        LinkDialog(fixture).CancelCommand.Execute(null);
        await drop;

        Assert.AreEqual(before, page.Draft);
        Assert.AreEqual(0, page.PageUndoCount);
        Assert.IsFalse(page.HasChanges);
    }

    [TestMethod, TestCategory("Unit")]
    public void OneFile_IsAnAcceptableDrop()
    {
        using var temp = new TempFolder();
        var file = NewFile(temp, "a.txt");
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed("Pay rent")[0];
        using var page = fixture.NewItemPage(item.Id);

        Assert.AreEqual(DropCheck.Acceptable, page.CheckDrop(DropReaderTests.FileDrop(file)));
    }

    private static ItemPageViewModel NewPage(BacklogFixture fixture) => fixture.NewItemPage(fixture.Seed("Pay rent")[0].Id);

    // Drops and confirms with the pre-filled caption; returns what the dialog showed.
    private static async Task<(string Caption, string Target)> DropAndConfirm(BacklogFixture fixture, ItemPageViewModel page, DataObject data)
    {
        var drop = page.DropAsync(data);
        var dialog = LinkDialog(fixture);
        var shown = (dialog.Caption, dialog.Target);
        Assert.IsTrue(dialog.IsTargetReadOnly);
        dialog.ConfirmCommand.Execute(null);
        await drop;
        return shown;
    }

    // ITEM-12: one folder gives its absolute path as the Target and its name as the Caption.
    [TestMethod, TestCategory("Unit")]
    public async Task OneFolderDropped_HasItsNameAsTheCaption()
    {
        using var temp = new TempFolder();
        var folder = temp.Combine("Steuer 2026");
        Directory.CreateDirectory(folder);
        using var fixture = BacklogFixture.Create(Today);
        using var page = NewPage(fixture);

        var shown = await DropAndConfirm(fixture, page, DropReaderTests.FileDrop(folder));

        Assert.AreEqual(("Steuer 2026", folder), shown);
        Assert.AreEqual(LinkList.From([new LinkDraft("Steuer 2026", folder)]), page.Draft.Links);
        Assert.AreEqual(LinkKind.Folder, LinkKinds.Of(page.Draft.Links.Items[0].Target), "the kind is decided by the text, not the disk");
    }

    // ITEM-12: a drive root has no name, so its path is the Caption.
    [TestMethod, TestCategory("Unit")]
    public async Task ADriveRootDropped_KeepsItsPathAsTheCaption()
    {
        var root = Path.GetPathRoot(Path.GetTempPath())!;
        using var fixture = BacklogFixture.Create(Today);
        using var page = NewPage(fixture);

        var shown = await DropAndConfirm(fixture, page, DropReaderTests.FileDrop(root));

        Assert.AreEqual((root, root), shown);
    }

    // ITEM-12: a URL without a title from the source has the URL as the Caption; with a title the title. The Target is the address
    // as provided.
    [TestMethod, TestCategory("Unit")]
    public async Task AUrlDropped_HasTheTitleOrTheAddressAsTheCaption()
    {
        using var fixture = BacklogFixture.Create(Today);
        using var page = NewPage(fixture);

        var bare = await DropAndConfirm(
            fixture, page, DropReaderTests.Formats((DropReaderTests.UrlW, DropReaderTests.Utf16("https://example.com/a b?x=%20\0"))));
        var titled = await DropAndConfirm(
            fixture, page, DropReaderTests.Formats((DropReaderTests.MozUrl, DropReaderTests.Utf16("https://example.com\nExample Domain"))));

        Assert.AreEqual(("https://example.com/a b?x=%20", "https://example.com/a b?x=%20"), bare);
        Assert.AreEqual(("Example Domain", "https://example.com"), titled);
        Assert.AreEqual(
            LinkList.From([
                new LinkDraft("https://example.com/a b?x=%20", "https://example.com/a b?x=%20"),
                new LinkDraft("Example Domain", "https://example.com"),
            ]),
            page.Draft.Links);
        Assert.AreEqual("Undo: Add LINK 'Example Domain'", page.History.UndoToolTip);
    }

    // D-09, 1b: several items are refused with the notice; nothing is added and no dialog opens.
    [TestMethod, TestCategory("Unit")]
    [DataRow(true)]
    [DataRow(false)]
    public async Task ASeveralOrUnsupportedDrop_ShowsTheNotice_AndAddsNothing(bool several)
    {
        using var fixture = BacklogFixture.Create(Today);
        using var page = NewPage(fixture);
        var before = page.Draft;
        var data = several
            ? DropReaderTests.FileDrop(@"C:\a.txt", @"C:\b.txt")
            : DropReaderTests.Formats((DataFormats.UnicodeText, "javascript:alert(1)"));

        Assert.AreEqual(DropCheck.Rejectable, page.CheckDrop(data));
        await page.DropAsync(data);

        Assert.IsNull(fixture.Dialogs.Current, "no dialog for a refused drop");
        Assert.AreEqual(before, page.Draft);
        Assert.AreEqual(0, page.PageUndoCount);
        Assert.AreEqual(1, fixture.Notifications.Items.Count);
        Assert.AreEqual("That item cannot be added as a LINK", fixture.Notifications.Items[0].Title);
        Assert.AreEqual(
            "Drop one file, folder, web address or email at a time. Your data is unchanged.", fixture.Notifications.Items[0].Detail);
    }

    // ITEM-12 adjacency edge: the same file twice is two LINKs (duplicates allowed).
    [TestMethod, TestCategory("Unit")]
    public async Task TheSameFileDroppedTwice_AddsTwoLinks()
    {
        using var temp = new TempFolder();
        var file = NewFile(temp, "a.txt");
        using var fixture = BacklogFixture.Create(Today);
        using var page = NewPage(fixture);

        await DropAndConfirm(fixture, page, DropReaderTests.FileDrop(file));
        await DropAndConfirm(fixture, page, DropReaderTests.FileDrop(file));

        Assert.AreEqual(LinkList.From([new LinkDraft("a.txt", file), new LinkDraft("a.txt", file)]), page.Draft.Links);
        Assert.AreEqual(2, page.PageUndoCount);
    }

    // ITEM-12 concurrency edge: a drop while a dialog is open opens no second dialog and changes nothing.
    [TestMethod, TestCategory("Unit")]
    public async Task ADropWhileADialogIsOpen_ChangesNothing()
    {
        using var temp = new TempFolder();
        var file = NewFile(temp, "a.txt");
        using var fixture = BacklogFixture.Create(Today);
        using var page = NewPage(fixture);

        var first = page.DropAsync(DropReaderTests.FileDrop(file));
        var dialog = LinkDialog(fixture);

        Assert.AreEqual(DropCheck.Nothing, page.CheckDrop(DropReaderTests.FileDrop(file)));
        var second = page.DropAsync(DropReaderTests.FileDrop(file));
        Assert.IsTrue(second.IsCompleted);
        Assert.AreSame(dialog, fixture.Dialogs.Current);
        Assert.AreEqual(0, fixture.Notifications.Items.Count);

        dialog.CancelCommand.Execute(null);
        await first;
        Assert.AreEqual(0, page.Draft.Links.Count);
    }

    // D-05: a page opened for viewing accepts no drop.
    [TestMethod, TestCategory("Unit")]
    public async Task AReadOnlyPage_AcceptsNoDrop()
    {
        using var temp = new TempFolder();
        var file = NewFile(temp, "a.txt");
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed("Pay rent")[0];
        using var page = new ItemPageViewModel(
            fixture.Items.FindById(item.Id)!, fixture.EditService, fixture.Dialogs, fixture.Notifications, fixture.Navigator,
            fixture.TagService, fixture.Opener, fixture.FileStore)
        {
            IsReadOnly = true,
        };

        Assert.AreEqual(DropCheck.Nothing, page.CheckDrop(DropReaderTests.FileDrop(file)));
        await page.DropAsync(DropReaderTests.FileDrop(file));

        Assert.IsNull(fixture.Dialogs.Current);
        Assert.AreEqual(0, page.Draft.Links.Count);
        Assert.AreEqual(0, fixture.Notifications.Items.Count);
    }

    // D-10, D-18: the highlight (accent 2 DIP border, pale blue fill) is on only between DragEnter and DragLeave or Drop of an
    // acceptable drag; a refusable drag gets Copy without highlight; an unknown one None. The border is reserved so nothing moves.
    [TestMethod, TestCategory("Wpf")]
    public void TheDropHighlight_FollowsAnAcceptableDrag_Only()
    {
        using var temp = new TempFolder();
        var file = NewFile(temp, "a.txt");
        using var fixture = BacklogFixture.Create(Today);
        using var page = NewPage(fixture);

        WpfTestHost.Run(() =>
        {
            var view = new ItemPageView { DataContext = page };
            var window = WpfTestHost.Show(view);
            try
            {
                var links = WpfTestHost.Find<LinksView>(view, "ItemPage.Links");
                var target = (Border)links.Content;
                var size = target.RenderSize;
                Assert.AreEqual((Thickness)Application.Current.FindResource("Border.Focus"), target.BorderThickness, "reserved");
                Assert.IsFalse(links.IsDropHighlighted);

                Assert.AreEqual(DragDropEffects.Copy, links.EnterDrag(DropReaderTests.FileDrop(file)));
                WpfTestHost.DoEvents();
                Assert.IsTrue(links.IsDropHighlighted);
                Assert.AreEqual(DragDropEffects.Copy, links.OverDrag(DropReaderTests.FileDrop(file)));
                Assert.AreSame(Application.Current.FindResource("Brush.Accent"), target.BorderBrush);
                Assert.AreSame(Application.Current.FindResource("Brush.Pastel.Blue"), target.Background);
                Assert.AreEqual(size, target.RenderSize, "nothing moves");

                links.LeaveDrag();
                WpfTestHost.DoEvents();
                Assert.IsFalse(links.IsDropHighlighted);
                Assert.AreNotSame(Application.Current.FindResource("Brush.Accent"), target.BorderBrush);

                Assert.AreEqual(DragDropEffects.Copy, links.EnterDrag(DropReaderTests.FileDrop(file, file)));
                Assert.IsFalse(links.IsDropHighlighted, "a refusable drag is not highlighted");
                links.LeaveDrag();

                Assert.AreEqual(DragDropEffects.None, links.EnterDrag(new DataObject()));
                Assert.IsFalse(links.IsDropHighlighted);
                links.LeaveDrag();

                links.EnterDrag(DropReaderTests.FileDrop(file));
                Assert.IsTrue(links.IsDropHighlighted);
                links.DropData(DropReaderTests.FileDrop(file));
                Assert.IsFalse(links.IsDropHighlighted, "a drop clears the highlight");
                Assert.IsInstanceOfType<LinkDialogViewModel>(fixture.Dialogs.Current);
                LinkDialog(fixture).CancelCommand.Execute(null);
                WpfTestHost.DoEvents();
            }
            finally
            {
                window.Close();
            }
        });
    }

    // D-30, Phase 5 IN-08 (05-SECURITY R-2) tracer: a drop whose work fails after its first await (a dialog host or an edit that
    // throws) is reported with one notice, never lost in an unobserved task; the draft and the page history stay as they were.
    [TestMethod, TestCategory("Unit")]
    public async Task ADropThatFailsAfterItsFirstAwait_ShowsOneNotice_AndChangesNothing()
    {
        using var fixture = BacklogFixture.Create(Today);
        using var page = NewPage(fixture);
        var before = page.Draft;
        var failing = Task.Run(async () =>
        {
            await Task.Yield();
            throw new InvalidOperationException("The dialog host failed.");
        });

        await LinksView.ObserveDropAsync(failing, page);

        Assert.AreEqual(1, fixture.Notifications.Items.Count);
        Assert.AreEqual("The link could not be added", fixture.Notifications.Items[0].Title);
        StringAssert.EndsWith(fixture.Notifications.Items[0].Detail, "The dialog host failed. Your data is unchanged.");
        Assert.AreEqual(before, page.Draft);
        Assert.AreEqual(0, page.PageUndoCount);
        Assert.IsFalse(page.HasChanges);
    }

    // D-30, IN-08: the observer never faults (the discarded task of the view cannot become an unobserved exception) and a drop
    // that works posts no notice and adds its LINK as before.
    [TestMethod, TestCategory("Unit")]
    public async Task ASuccessfulObservedDrop_PostsNoNotice_AndAddsTheLink()
    {
        using var temp = new TempFolder();
        var file = NewFile(temp, "a.txt");
        using var fixture = BacklogFixture.Create(Today);
        using var page = NewPage(fixture);

        var observed = LinksView.ObserveDropAsync(page.DropAsync(DropReaderTests.FileDrop(file)), page);
        LinkDialog(fixture).ConfirmCommand.Execute(null);
        await observed;

        Assert.AreEqual(0, fixture.Notifications.Items.Count);
        Assert.AreEqual(LinkList.From([new LinkDraft("a.txt", file)]), page.Draft.Links);
    }

    // D-30, IN-08: the view hands the started drop to the observer. A dialog host that fails when the dialog opens makes the
    // drop task fail; DropData returns normally and the USER sees the one notice.
    [TestMethod, TestCategory("Wpf")]
    public void ADropThatFails_IsReportedByTheLinksControl()
    {
        using var temp = new TempFolder();
        var file = NewFile(temp, "a.txt");
        using var fixture = BacklogFixture.Create(Today);
        using var page = NewPage(fixture);

        WpfTestHost.Run(() =>
        {
            var view = new ItemPageView { DataContext = page };
            var window = WpfTestHost.Show(view);
            try
            {
                var links = WpfTestHost.Find<LinksView>(view, "ItemPage.Links");
                fixture.Dialogs.PropertyChanged += (_, _) => throw new InvalidOperationException("The dialog host failed.");

                links.DropData(DropReaderTests.FileDrop(file));
                WpfTestHost.DoEvents();

                Assert.AreEqual(1, fixture.Notifications.Items.Count);
                Assert.AreEqual("The link could not be added", fixture.Notifications.Items[0].Title);
                Assert.AreEqual(0, page.Draft.Links.Count);
            }
            finally
            {
                window.Close();
            }
        });
    }

    // D-18: an acceptable or a recognisable-but-refused drag gets the Copy effect (so Drop fires and the notice can be shown); a drag
    // with none of the known formats gets None.
    [TestMethod, TestCategory("Unit")]
    [DataRow(DropCheck.Acceptable, DragDropEffects.Copy)]
    [DataRow(DropCheck.Rejectable, DragDropEffects.Copy)]
    [DataRow(DropCheck.Nothing, DragDropEffects.None)]
    public void TheDragEffect_FollowsTheCheck(DropCheck check, DragDropEffects effect)
    {
        Assert.AreEqual(effect, LinksView.EffectFor(check));
    }

    // D-09, D-10: the Links control is the drop target, and the drop dialog shows the Target as a read-only field.
    [TestMethod, TestCategory("Wpf")]
    public void TheLinksControl_AcceptsDrops_AndTheDropDialogTargetIsReadOnly()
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
                var links = WpfTestHost.Find<LinksView>(view, "ItemPage.Links");
                Assert.IsTrue(((FrameworkElement)links.Content).AllowDrop, "the root of the Links control is the drop target");
            }
            finally
            {
                window.Close();
            }

            var dialogView = new LinkDialogView { DataContext = LinkDialogViewModel.ForDrop("x.pdf", @"C:\x.pdf") };
            var dialogWindow = WpfTestHost.Show(dialogView);
            try
            {
                Assert.IsTrue(WpfTestHost.Find<TextBox>(dialogView, "LinkDialog.Target").IsReadOnly);
                Assert.IsFalse(WpfTestHost.Find<TextBox>(dialogView, "LinkDialog.Caption").IsReadOnly);
            }
            finally
            {
                dialogWindow.Close();
            }
        });
    }
}
