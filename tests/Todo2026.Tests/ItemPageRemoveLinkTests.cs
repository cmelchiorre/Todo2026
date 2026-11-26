using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using Todo2026.App.ViewModels;
using Todo2026.App.ViewModels.Dialogs;
using Todo2026.App.Views;
using Todo2026.Core.Domain;
using Todo2026.Core.Links;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

// Remove LINK from ITEM (ITEM-16, D-05, D-08): the circular small "x" of a LINK row asks "Remove link?" (Cancel, "Remove link");
// "Remove link" takes exactly that entry out of the draft as one page step, Save stores the shorter list. Removal is by the row's
// position, never by value, because identical LINKs are allowed (ITEM-11). Plan 05-17 puts the three-choice dialog of a managed
// file in front of the same command.
[TestClass]
public sealed class ItemPageRemoveLinkTests
{
    private static readonly DateOnly Today = new(2026, 11, 10);
    private static readonly string[] JustDocs = ["Docs"];
    private static readonly string[] DocsSiteMail = ["Docs", "Site", "Mail"];
    private static readonly string[] DocsSite = ["Docs", "Site"];
    private static readonly string[] SiteDocs = ["Site", "Docs"];
    private static readonly string[] DocsMail = ["Docs", "Mail"];

    private static readonly (string, string)[] TwinDocs =
        [("Docs", @"C:\docs"), ("Site", "https://example.com"), ("Docs", @"C:\docs")];

    private static readonly (string, string)[] ThreeLinks =
        [("Docs", @"C:\docs"), ("Site", "https://example.com"), ("Mail", "mailto:a@example.com")];

    // An ITEM stored with the given LINKs, and a page over it.
    private static (BacklogFixture Fixture, ItemPageViewModel Page, Guid Id) OpenWithLinks(params (string Caption, string Target)[] links)
    {
        var fixture = BacklogFixture.Create(Today);
        var item = Item.Create("Pay rent", "", Today.AddDays(-1));
        item.Links = [.. links.Select(l => new Link { Caption = l.Caption, Target = l.Target })];
        var id = fixture.Seed(item)[0].Id;
        return (fixture, fixture.NewItemPage(id), id);
    }

    private static ConfirmationDialogViewModel Confirmation(BacklogFixture fixture) =>
        fixture.Dialogs.Current as ConfirmationDialogViewModel ?? throw new AssertFailedException("The confirmation is not open.");

    private static string[] Captions(ItemPageViewModel page) => [.. page.LinkRows.Select(row => row.Caption)];

    // ITEM-16 tracer: the "x" of the row of a web address or an absolute path asks "Remove link?" naming the caption, with Cancel
    // and "Remove link"; "Remove link" removes exactly that LINK as the step "Remove LINK 'Site'", and Save stores the shorter list
    // for the next page over the ITEM.
    [TestMethod, TestCategory("Unit")]
    [DataRow("https://example.com")]
    [DataRow(@"C:\docs\site.txt")]
    public void Tracer_RemovingALink_AsksOnce_RemovesThatRowAsOneStep_AndSaveStoresTheShorterList(string target)
    {
        var (fixture, page, id) = OpenWithLinks(("Docs", @"C:\docs"), ("Site", target));
        using var f = fixture;
        using var p = page;

        page.RemoveLinkCommand.Execute(page.LinkRows[1]);

        var dialog = Confirmation(fixture);
        Assert.AreEqual("Remove link?", dialog.Heading);
        Assert.AreEqual("The link 'Site' will be removed from this ITEM.", dialog.Message);
        Assert.AreEqual("Remove link", dialog.ConfirmLabel);
        Assert.AreEqual(2, page.Draft.Links.Count, "nothing changes before the answer");

        dialog.ConfirmCommand.Execute(null);

        Assert.IsNull(fixture.Dialogs.Current);
        Assert.AreEqual(LinkList.From([new LinkDraft("Docs", @"C:\docs")]), page.Draft.Links);
        CollectionAssert.AreEqual(JustDocs, Captions(page));
        Assert.AreEqual(1, page.PageUndoCount, "one page step");
        Assert.AreEqual("Undo: Remove LINK 'Site'", page.History.UndoToolTip);
        Assert.IsTrue(page.HasChanges);

        Assert.IsTrue(page.TrySave());
        var stored = fixture.Items.FindById(id)!;
        Assert.AreEqual(1, stored.Links.Count);
        Assert.AreEqual("Docs", stored.Links[0].Caption);
        using var reopened = fixture.NewItemPage(id);
        CollectionAssert.AreEqual(JustDocs, Captions(reopened));
    }

    // ITEM-16 4a: Cancel (and Esc, which the confirmation binds to Cancel) changes nothing and records nothing.
    [TestMethod, TestCategory("Unit")]
    public void CancellingTheConfirmation_ChangesNothing_AndRecordsNothing()
    {
        var (fixture, page, _) = OpenWithLinks(("Docs", @"C:\docs"), ("Site", "https://example.com"));
        using var f = fixture;
        using var p = page;

        page.RemoveLinkCommand.Execute(page.LinkRows[1]);
        Confirmation(fixture).CancelCommand.Execute(null);

        Assert.IsNull(fixture.Dialogs.Current);
        Assert.AreEqual(2, page.Draft.Links.Count);
        Assert.AreEqual(2, page.LinkRows.Count);
        Assert.AreEqual(0, page.PageUndoCount);
        Assert.IsFalse(page.HasChanges);
    }

    // A page Undo takes the removed LINK back at its old place.
    [TestMethod, TestCategory("Unit")]
    public void UndoAfterARemoval_PutsTheLinkBackAtItsPlace()
    {
        var (fixture, page, _) = OpenWithLinks(("Docs", @"C:\docs"), ("Site", "https://example.com"), ("Mail", "mailto:a@example.com"));
        using var f = fixture;
        using var p = page;

        page.RemoveLinkCommand.Execute(page.LinkRows[1]);
        Confirmation(fixture).ConfirmCommand.Execute(null);
        page.History.UndoCommand.Execute(null);

        CollectionAssert.AreEqual(DocsSiteMail, Captions(page));
        Assert.IsFalse(page.HasChanges);
    }

    // ITEM-16 (managed target, this plan): a LINK to a file inside Files\ uses the same two-choice confirmation and leaves the
    // file on disk; plan 05-17 puts the three-choice dialog in front of it.
    [TestMethod, TestCategory("Unit")]
    public void RemovingAManagedFileLink_UsesTheSameConfirmation_AndLeavesTheFileOnDisk()
    {
        const string relative = @"Files\2026\11\note-1.docx";
        var (fixture, page, _) = OpenWithLinks(("Note", relative));
        using var f = fixture;
        using var p = page;
        var file = Path.Combine(fixture.DataPath, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, "note");

        page.RemoveLinkCommand.Execute(page.LinkRows[0]);
        var dialog = Confirmation(fixture);
        Assert.AreEqual("The link 'Note' will be removed from this ITEM.", dialog.Message);
        dialog.ConfirmCommand.Execute(null);

        Assert.AreEqual(LinkList.Empty, page.Draft.Links);
        Assert.AreEqual("Undo: Remove LINK 'Note'", page.History.UndoToolTip);
        Assert.IsTrue(page.TrySave());
        Assert.IsTrue(File.Exists(file), "a removal never touches the disk");
    }

    [TestMethod, TestCategory("Unit")]
    public void TheRemoveAutomationName_NamesTheCaption()
    {
        Assert.AreEqual("Remove LINK 'Docs'", new LinkRowViewModel(0, "Docs", @"C:\docs").RemoveAutomationName);
    }

    // ----- The edges of a removal (ITEM-16): identical LINKs, the last LINK, the order of the rest, the step name, disabled states -----

    // Adjacency edge: duplicates are allowed, so removing one of two identical LINKs removes only the row whose "x" was used.
    [TestMethod, TestCategory("Unit")]
    [DataRow(0)]
    [DataRow(2)]
    public void RemovingOneOfTwoIdenticalLinks_RemovesOnlyThatRow(int index)
    {
        var (fixture, page, id) = OpenWithLinks(TwinDocs);
        using var f = fixture;
        using var p = page;

        page.RemoveLinkCommand.Execute(page.LinkRows[index]);
        Confirmation(fixture).ConfirmCommand.Execute(null);

        CollectionAssert.AreEqual(index == 0 ? SiteDocs : DocsSite, Captions(page));
        Assert.AreEqual(1, page.PageUndoCount);
        Assert.IsTrue(page.TrySave());
        Assert.AreEqual(2, fixture.Items.FindById(id)!.Links.Count, "the other identical LINK is kept");
    }

    // Empty edge: removing the last LINK leaves an empty Links list, which is valid for saving.
    [TestMethod, TestCategory("Unit")]
    public void RemovingTheLastLink_LeavesAnEmptyList_ThatSaveStores()
    {
        var (fixture, page, id) = OpenWithLinks(("Docs", @"C:\docs"));
        using var f = fixture;
        using var p = page;

        page.RemoveLinkCommand.Execute(page.LinkRows[0]);
        Confirmation(fixture).ConfirmCommand.Execute(null);

        Assert.AreSame(LinkList.Empty, page.Draft.Links);
        Assert.AreEqual(0, page.LinkRows.Count);
        Assert.IsTrue(page.SaveCommand.CanExecute(null), "an empty Links list is fine to save");
        Assert.IsTrue(page.TrySave());
        Assert.AreEqual(0, fixture.Items.FindById(id)!.Links.Count);
    }

    // Ordering edge: with three LINKs, removing the middle one closes the gap; the first and the third keep their order and the
    // rows are renumbered, so the next removal again takes exactly the chosen row.
    [TestMethod, TestCategory("Unit")]
    public void RemovingTheMiddleLink_KeepsTheFirstAndTheThirdInOrder()
    {
        var (fixture, page, _) = OpenWithLinks(ThreeLinks);
        using var f = fixture;
        using var p = page;

        page.RemoveLinkCommand.Execute(page.LinkRows[1]);
        Confirmation(fixture).ConfirmCommand.Execute(null);

        CollectionAssert.AreEqual(DocsMail, Captions(page));
        Assert.AreEqual(1, page.LinkRows[1].Index, "the rows are renumbered");

        page.RemoveLinkCommand.Execute(page.LinkRows[1]);
        Assert.AreEqual("The link 'Mail' will be removed from this ITEM.", Confirmation(fixture).Message);
        Confirmation(fixture).ConfirmCommand.Execute(null);

        CollectionAssert.AreEqual(JustDocs, Captions(page));
        Assert.AreEqual(2, page.PageUndoCount);
    }

    // D-08: the step name cuts a long caption like a TAG name (39 characters plus an ellipsis beyond 40); the dialog names it whole.
    [TestMethod, TestCategory("Unit")]
    public void TheStepName_CutsACaptionOfSixtyCharacters()
    {
        var caption = new string('c', 60);
        var (fixture, page, _) = OpenWithLinks((caption, "https://example.com"));
        using var f = fixture;
        using var p = page;

        page.RemoveLinkCommand.Execute(page.LinkRows[0]);
        Assert.AreEqual($"The link '{caption}' will be removed from this ITEM.", Confirmation(fixture).Message);
        Confirmation(fixture).ConfirmCommand.Execute(null);

        Assert.AreEqual($"Undo: Remove LINK '{new string('c', 39)}…'", page.History.UndoToolTip);
    }

    // Concurrency edge: the "x" is off while a dialog is open, so a removal never runs behind an open dialog.
    [TestMethod, TestCategory("Unit")]
    public void TheRemoveCommand_IsOffWhileADialogIsOpen()
    {
        var (fixture, page, _) = OpenWithLinks(ThreeLinks);
        using var f = fixture;
        using var p = page;
        Assert.IsTrue(page.RemoveLinkCommand.CanExecute(page.LinkRows[0]));

        page.AddLinkCommand.Execute(null);
        Assert.IsNotNull(fixture.Dialogs.Current);
        Assert.IsFalse(page.RemoveLinkCommand.CanExecute(page.LinkRows[0]), "off while a dialog is open");
        page.RemoveLinkCommand.Execute(page.LinkRows[0]);
        Assert.IsInstanceOfType<LinkDialogViewModel>(fixture.Dialogs.Current, "no confirmation over the open dialog");

        fixture.Dialogs.Current!.CancelCommand.Execute(null);
        Assert.IsTrue(page.RemoveLinkCommand.CanExecute(page.LinkRows[0]), "on again after the dialog closed");
        Assert.AreEqual(3, page.Draft.Links.Count);
    }

    // D-05: a page opened for viewing (IsReadOnly) cannot remove a LINK.
    [TestMethod, TestCategory("Unit")]
    public void AReadOnlyPage_CannotRemoveALink()
    {
        var (fixture, editable, id) = OpenWithLinks(ThreeLinks);
        using var f = fixture;
        editable.Dispose();
        using var page = new ItemPageViewModel(
            fixture.Items.FindById(id)!, fixture.EditService, fixture.Dialogs, fixture.Notifications, fixture.Navigator,
            fixture.TagService, fixture.Opener)
        {
            IsReadOnly = true,
        };

        Assert.IsFalse(page.RemoveLinkCommand.CanExecute(page.LinkRows[0]));
        page.RemoveLinkCommand.Execute(page.LinkRows[0]);
        Assert.IsNull(fixture.Dialogs.Current, "nothing opens");
        Assert.AreEqual(3, page.Draft.Links.Count);
        Assert.IsFalse(page.RemoveLinkCommand.CanExecute(null), "no row, nothing to remove");
    }

    // T-5-43: a row that no longer matches the draft at its position (a stale row) asks nothing and never removes another LINK.
    [TestMethod, TestCategory("Unit")]
    [DataRow(1, "Other", "https://example.com")]
    [DataRow(7, "Docs", @"C:\docs")]
    public void AStaleRow_AsksNothing_AndRemovesNothing(int index, string caption, string target)
    {
        var (fixture, page, _) = OpenWithLinks(ThreeLinks);
        using var f = fixture;
        using var p = page;

        page.RemoveLinkCommand.Execute(new LinkRowViewModel(index, caption, target));

        Assert.IsNull(fixture.Dialogs.Current);
        Assert.AreEqual(3, page.Draft.Links.Count);
        Assert.AreEqual(0, page.PageUndoCount);
    }

    // ----- The "x" in the real view (D-05) -----

    // The "x" is the circular small button after the pencil, named for its LINK; a click opens the confirmation and starts no drag
    // (no adorner, the order unchanged). It is a Tab stop with the focus ring; the row container is not.
    [TestMethod, TestCategory("Wpf")]
    public void TheX_IsASmallCircularButtonAfterThePencil_ItsClickAsks_AndStartsNoDrag()
    {
        var (fixture, page, _) = OpenWithLinks(ThreeLinks);
        using var f = fixture;
        using var p = page;

        WpfTestHost.Run(() =>
        {
            var view = new ItemPageView { DataContext = page };
            var window = WpfTestHost.Show(view);
            try
            {
                var links = WpfTestHost.Find<LinksView>(view, "ItemPage.Links");
                var rows = WpfTestHost.Find<ItemsControl>(links, "ItemPage.LinkRows");
                var scroller = WpfTestHost.Find<ScrollViewer>(links, "ItemPage.LinkScroller");
                var container = (FrameworkElement)rows.ItemContainerGenerator.ContainerFromIndex(1);
                var pencil = WpfTestHost.Find<Button>(container, "ItemPage.Link.Edit");
                var remove = WpfTestHost.Find<Button>(container, "ItemPage.Link.Remove");

                Assert.AreEqual(28, remove.ActualWidth, 0.5, "Size.IconButtonSmall");
                Assert.AreEqual(28, remove.ActualHeight, 0.5, "Size.IconButtonSmall");
                Assert.AreSame(Application.Current.FindResource("Style.IconButton.CircularSmall"), remove.Style, "the circular small look");
                Assert.AreSame(Application.Current.FindResource("Icon.Close"), ((System.Windows.Shapes.Path)remove.Content).Data);
                Assert.AreEqual("Remove LINK 'Site'", AutomationProperties.GetName(remove));
                Assert.AreEqual("Remove link", remove.ToolTip);
                Assert.IsTrue(
                    remove.TranslatePoint(new Point(0, 0), container).X > pencil.TranslatePoint(new Point(0, 0), container).X,
                    "the x is after the pencil");

                Assert.IsTrue(remove.Focusable && KeyboardNavigation.GetIsTabStop(remove), "the x is a Tab stop");
                Assert.IsFalse(container.Focusable, "the row container is not focusable");
                Assert.IsTrue(remove.Focus(), "the x takes the keyboard focus");
                WpfTestHost.DoEvents();
                var ring = (FrameworkElement)remove.Template.FindName("Ring", remove);
                Assert.AreEqual(Visibility.Visible, ring.Visibility, "the focus ring shows");

                remove.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left) { RoutedEvent = UIElement.PreviewMouseLeftButtonDownEvent });
                remove.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left) { RoutedEvent = UIElement.MouseLeftButtonDownEvent });
                ((IInvokeProvider)new ButtonAutomationPeer(remove).GetPattern(PatternInterface.Invoke)).Invoke();
                WpfTestHost.DoEvents();

                Assert.AreEqual("The link 'Site' will be removed from this ITEM.", Confirmation(fixture).Message);
                Assert.IsFalse(links.Reorder!.IsDragging, "the x starts no drag");
                Assert.AreEqual(0, AdornerLayer.GetAdornerLayer(scroller)?.GetAdorners(scroller)?.Length ?? 0, "no ghost or line");
                CollectionAssert.AreEqual(DocsSiteMail, Captions(page), "the order is unchanged");

                Confirmation(fixture).ConfirmCommand.Execute(null);
                WpfTestHost.DoEvents();
                CollectionAssert.AreEqual(DocsMail, Captions(page));
            }
            finally
            {
                window.Close();
            }
        });
    }

    // ui-ux-specs 2.4: a Ctrl+Click on the row body is EditItem.EditLink, but a Ctrl+Click whose source is the "x" keeps the meaning
    // of the "x": the row handler leaves it alone, so no edit dialog opens.
    [TestMethod, TestCategory("Wpf")]
    public void ACtrlClickOnTheX_IsNotTheRowsEditGesture()
    {
        var (fixture, page, _) = OpenWithLinks(ThreeLinks);
        using var f = fixture;
        using var p = page;

        WpfTestHost.Run(() =>
        {
            var view = new ItemPageView { DataContext = page };
            var window = WpfTestHost.Show(view);
            try
            {
                var links = WpfTestHost.Find<LinksView>(view, "ItemPage.Links");
                var rows = WpfTestHost.Find<ItemsControl>(links, "ItemPage.LinkRows");
                var container = (FrameworkElement)rows.ItemContainerGenerator.ContainerFromIndex(0);
                var remove = WpfTestHost.Find<Button>(container, "ItemPage.Link.Remove");
                var icon = (DependencyObject)remove.Content;

                Assert.IsFalse(LinksView.HandleRowPreviewMouseDown(page, page.LinkRows[0], ModifierKeys.Control, remove));
                Assert.IsFalse(
                    LinksView.HandleRowPreviewMouseDown(page, page.LinkRows[0], ModifierKeys.Control, icon), "the icon inside the x too");
                Assert.IsNull(fixture.Dialogs.Current, "no edit dialog");

                var caption = WpfTestHost.Find<TextBlock>(container, "ItemPage.Link.Caption");
                Assert.IsTrue(
                    LinksView.HandleRowPreviewMouseDown(page, page.LinkRows[0], ModifierKeys.Control, caption),
                    "the caption is still the row's Edit gesture");
                Assert.IsInstanceOfType<LinkDialogViewModel>(fixture.Dialogs.Current);
                fixture.Dialogs.Current!.CancelCommand.Execute(null);
                WpfTestHost.DoEvents();
            }
            finally
            {
                window.Close();
            }
        });
    }
}
