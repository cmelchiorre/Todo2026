using System.Windows;
using System.Windows.Controls;
using Todo2026.App.ViewModels;
using Todo2026.App.ViewModels.Dialogs;
using Todo2026.App.Views;
using Todo2026.Core.Links;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

// The Links control of the ITEM PAGE (Add LINK to ITEM (Manual), Edit LINK, ITEM-11, ITEM-15, D-05, D-08, D-14): LINKs are part of
// the draft, each add or edit is one page step, Save writes them. Behaviour is asserted on the view model; the real view has its
// own cases.
[TestClass]
public sealed class ItemPageLinksTests
{
    private static readonly DateOnly Today = new(2026, 11, 10);
    private static readonly string[] JustDocs = ["Docs"];
    private static readonly string[] DocsWebDocs = ["Docs", "Web", "Docs"];
    private static readonly int[] FirstThree = [0, 1, 2];

    private static LinkDialogViewModel LinkDialog(BacklogFixture fixture) =>
        fixture.Dialogs.Current as LinkDialogViewModel ?? throw new AssertFailedException("The link dialog is not open.");

    // Runs "Add link" and answers the dialog with the caption and target.
    private static void AddLink(BacklogFixture fixture, ItemPageViewModel page, string caption, string target)
    {
        page.AddLinkCommand.Execute(null);
        var dialog = LinkDialog(fixture);
        dialog.Caption = caption;
        dialog.Target = target;
        dialog.ConfirmCommand.Execute(null);
    }

    private static string[] Captions(ItemPageViewModel page) => [.. page.LinkRows.Select(row => row.Caption)];

    // ITEM-11 tracer: "Add link", Caption and Target, confirm: the LINK is at the end of the draft as the step "Add LINK 'Docs'",
    // a row shows its caption, Save stores it and a new page over the stored ITEM shows it again.
    [TestMethod, TestCategory("Unit")]
    public void AddingALinkByHand_AppendsItAsOneStep_ShowsItsRow_AndSaveStoresIt()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed("Pay rent")[0];
        using var page = fixture.NewItemPage(item.Id);

        page.AddLinkCommand.Execute(null);
        var dialog = LinkDialog(fixture);
        Assert.AreEqual("Link", dialog.Heading);
        Assert.AreEqual("Set link", dialog.ConfirmLabel);
        Assert.AreEqual("", dialog.Caption);
        Assert.AreEqual("", dialog.Target);
        Assert.IsFalse(page.AddLinkCommand.CanExecute(null), "off while a dialog is open");

        dialog.Caption = "Docs";
        dialog.Target = @"C:\docs";
        dialog.ConfirmCommand.Execute(null);

        Assert.IsNull(fixture.Dialogs.Current);
        Assert.AreEqual(LinkList.From([new LinkDraft("Docs", @"C:\docs")]), page.Draft.Links);
        Assert.IsTrue(page.HasChanges);
        Assert.AreEqual("Undo: Add LINK 'Docs'", page.History.UndoToolTip);
        Assert.AreEqual(1, page.LinkRows.Count);
        Assert.AreEqual(new LinkRowViewModel(0, "Docs", @"C:\docs"), page.LinkRows[0]);
        Assert.IsTrue(page.AddLinkCommand.CanExecute(null), "on again after the dialog closed");

        Assert.IsTrue(page.TrySave());

        var stored = fixture.Items.FindById(item.Id)!;
        Assert.AreEqual(1, stored.Links.Count);
        Assert.AreEqual("Docs", stored.Links[0].Caption);
        Assert.AreEqual(@"C:\docs", stored.Links[0].Target);

        using var reopened = fixture.NewItemPage(item.Id);
        CollectionAssert.AreEqual(JustDocs, Captions(reopened));
        Assert.IsFalse(reopened.HasChanges);
    }

    // ITEM-11 ordering and adjacency edges: a new LINK always goes to the end, and the same Caption and Target again is a second row.
    [TestMethod, TestCategory("Unit")]
    public void ANewLink_GoesToTheEnd_AndAnIdenticalLinkIsASecondRow()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed("Pay rent")[0];
        using var page = fixture.NewItemPage(item.Id);

        AddLink(fixture, page, "Docs", @"C:\docs");
        AddLink(fixture, page, "Web", "https://example.com");
        AddLink(fixture, page, "Docs", @"C:\docs");

        CollectionAssert.AreEqual(DocsWebDocs, Captions(page));
        CollectionAssert.AreEqual(FirstThree, page.LinkRows.Select(row => row.Index).ToArray());
        Assert.AreEqual(3, page.PageUndoCount);

        Assert.IsTrue(page.TrySave());
        Assert.AreEqual(3, fixture.Items.FindById(item.Id)!.Links.Count, "duplicates are kept");
    }

    // D-08: the step names the caption, cut to 39 characters plus an ellipsis beyond 40; a page Undo takes the LINK back.
    [TestMethod, TestCategory("Unit")]
    public void TheStepName_ShortensALongCaption_AndUndoTakesTheLinkBack()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed("Pay rent")[0];
        using var page = fixture.NewItemPage(item.Id);
        var exact = new string('a', 40);
        var longer = new string('b', 41);

        AddLink(fixture, page, exact, "https://example.com/a");
        Assert.AreEqual($"Undo: Add LINK '{exact}'", page.History.UndoToolTip);

        AddLink(fixture, page, longer, "https://example.com/b");
        Assert.AreEqual($"Undo: Add LINK '{new string('b', 39)}…'", page.History.UndoToolTip);

        page.History.UndoCommand.Execute(null);
        page.History.UndoCommand.Execute(null);

        Assert.AreEqual(0, page.Draft.Links.Count);
        Assert.AreEqual(0, page.LinkRows.Count);
        Assert.IsFalse(page.HasChanges);
    }

    // ITEM-11 3a, 3b, 3c: a blank Caption or Target keeps the dialog open with its hint; Cancel adds nothing and records nothing.
    [TestMethod, TestCategory("Unit")]
    [DataRow("", @"C:\docs")]
    [DataRow("   ", @"C:\docs")]
    [DataRow("Docs", "")]
    [DataRow("Docs", "  ")]
    public void ABlankCaptionOrTarget_KeepsTheDialogOpen_AndCancelAddsNothing(string caption, string target)
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed("Pay rent")[0];
        using var page = fixture.NewItemPage(item.Id);

        page.AddLinkCommand.Execute(null);
        var dialog = LinkDialog(fixture);
        dialog.Caption = caption;
        dialog.Target = target;
        Assert.IsFalse(dialog.ConfirmCommand.CanExecute(null));
        Assert.AreEqual(LinkRules.BothRequired, dialog.Message);
        dialog.ConfirmCommand.Execute(null);
        Assert.AreSame(dialog, fixture.Dialogs.Current, "the dialog stays open");

        dialog.CancelCommand.Execute(null);

        Assert.IsNull(fixture.Dialogs.Current);
        Assert.AreEqual(LinkList.Empty, page.Draft.Links);
        Assert.AreEqual(0, page.PageUndoCount);
        Assert.IsFalse(page.HasChanges);
    }

    // D-05: a page opened for viewing (Phase 6 sets the mode) cannot add LINKs.
    [TestMethod, TestCategory("Unit")]
    public void AReadOnlyPage_CannotAddALink()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed("Pay rent")[0];
        using var page = new ItemPageViewModel(
            fixture.Items.FindById(item.Id)!, fixture.EditService, fixture.Dialogs, fixture.Notifications, fixture.Navigator,
            fixture.TagService, fixture.Opener, fixture.FileStore)
        {
            IsReadOnly = true,
        };

        Assert.IsFalse(page.AddLinkCommand.CanExecute(null));
    }

    private static readonly string[] OneMailThree = ["One", "Mail", "Three"];

    // An ITEM stored with three LINKs, and a page over it.
    private static (BacklogFixture Fixture, ItemPageViewModel Page, Guid Id) OpenWithLinks(params (string Caption, string Target)[] links)
    {
        var fixture = BacklogFixture.Create(Today);
        var item = Todo2026.Core.Domain.Item.Create("Pay rent", "", Today.AddDays(-1));
        item.Links = [.. links.Select(l => new Todo2026.Core.Domain.Link { Caption = l.Caption, Target = l.Target })];
        var id = fixture.Seed(item)[0].Id;
        return (fixture, fixture.NewItemPage(id), id);
    }

    private static readonly (string, string)[] ThreeLinks =
        [("One", @"C:\one.txt"), ("Two", "https://example.com/two"), ("Three", @"C:\three.txt")];

    // ITEM-15: the pencil of the second row opens "Edit link" prefilled with that LINK; a new caption replaces only that row, at the
    // same position, as the step "Edit LINK '<new caption>'".
    [TestMethod, TestCategory("Unit")]
    public void EditingTheSecondRow_PrefillsTheDialog_ReplacesOnlyThatRow_AndNamesTheNewCaption()
    {
        var (fixture, page, id) = OpenWithLinks(ThreeLinks);
        using var _ = fixture;
        using var __ = page;

        page.EditLinkRowCommand.Execute(page.LinkRows[1]);
        var dialog = LinkDialog(fixture);
        Assert.AreEqual("Edit link", dialog.Heading);
        Assert.AreEqual("Set link", dialog.ConfirmLabel);
        Assert.AreEqual("Two", dialog.Caption);
        Assert.AreEqual("https://example.com/two", dialog.Target);
        Assert.IsFalse(page.EditLinkRowCommand.CanExecute(page.LinkRows[1]), "off while a dialog is open");

        dialog.Caption = "Mail";
        dialog.Target = "mailto:someone@example.com";
        dialog.ConfirmCommand.Execute(null);

        CollectionAssert.AreEqual(OneMailThree, Captions(page));
        Assert.AreEqual(new LinkDraft("Mail", "mailto:someone@example.com"), page.Draft.Links.Items[1]);
        Assert.AreEqual("Undo: Edit LINK 'Mail'", page.History.UndoToolTip);
        Assert.IsTrue(page.HasChanges);

        Assert.IsTrue(page.TrySave());
        var stored = fixture.Items.FindById(id)!;
        Assert.AreEqual("Mail", stored.Links[1].Caption);
        Assert.AreEqual(3, stored.Links.Count);
    }

    // Edit LINK 3c: confirming the same values is no change: no step, the draft is not marked.
    [TestMethod, TestCategory("Unit")]
    public void ConfirmingTheSameValues_RecordsNoStep_AndLeavesTheDraftUnchanged()
    {
        var (fixture, page, _) = OpenWithLinks(ThreeLinks);
        using var f = fixture;
        using var p = page;

        page.EditLinkRowCommand.Execute(page.LinkRows[1]);
        LinkDialog(fixture).ConfirmCommand.Execute(null);

        Assert.IsNull(fixture.Dialogs.Current);
        Assert.AreEqual(0, page.PageUndoCount);
        Assert.IsFalse(page.HasChanges);
    }

    // D-23: a managed relative target (a file the application made) is accepted unchanged by Edit LINK.
    [TestMethod, TestCategory("Unit")]
    public void AManagedRelativeTarget_CanBeConfirmedUnchanged_WithANewCaption()
    {
        var (fixture, page, _) = OpenWithLinks(("Note", @"Files\2026\11\note-1.docx"));
        using var f = fixture;
        using var p = page;

        page.EditLinkRowCommand.Execute(page.LinkRows[0]);
        var dialog = LinkDialog(fixture);
        Assert.IsTrue(dialog.ConfirmCommand.CanExecute(null), "the managed target is acceptable as it is");
        dialog.Caption = "Meeting note";
        dialog.ConfirmCommand.Execute(null);

        Assert.AreEqual(new LinkDraft("Meeting note", @"Files\2026\11\note-1.docx"), page.Draft.Links.Items[0]);
        Assert.AreEqual("Undo: Edit LINK 'Meeting note'", page.History.UndoToolTip);
    }

    // Edit LINK, Cancel: nothing changes and nothing is recorded.
    [TestMethod, TestCategory("Unit")]
    public void CancellingTheEditDialog_ChangesNothing()
    {
        var (fixture, page, _) = OpenWithLinks(ThreeLinks);
        using var f = fixture;
        using var p = page;

        page.EditLinkRowCommand.Execute(page.LinkRows[0]);
        var dialog = LinkDialog(fixture);
        dialog.Caption = "Changed";
        dialog.CancelCommand.Execute(null);

        Assert.AreEqual(0, page.PageUndoCount);
        Assert.IsFalse(page.HasChanges);
        Assert.AreEqual("One", page.LinkRows[0].Caption);
    }

    // ui-ux-specs 2.4 EditItem.EditLink: a Ctrl+Click on the row body edits that row; a plain click on the body does nothing.
    [TestMethod, TestCategory("Unit")]
    public void ACtrlClickOnARow_OpensItsEditDialog_AndAPlainClickDoesNothing()
    {
        var (fixture, page, _) = OpenWithLinks(ThreeLinks);
        using var f = fixture;
        using var p = page;

        Assert.IsFalse(LinksView.HandleRowPreviewMouseDown(page, page.LinkRows[2], System.Windows.Input.ModifierKeys.None));
        Assert.IsNull(fixture.Dialogs.Current, "a plain click opens nothing");

        Assert.IsTrue(LinksView.HandleRowPreviewMouseDown(page, page.LinkRows[2], System.Windows.Input.ModifierKeys.Control));
        var dialog = LinkDialog(fixture);
        Assert.AreEqual("Edit link", dialog.Heading);
        Assert.AreEqual("Three", dialog.Caption);
        dialog.CancelCommand.Execute(null);
    }

    // D-05: a page opened for viewing cannot edit a LINK, by the pencil or by Ctrl+Click.
    [TestMethod, TestCategory("Unit")]
    public void AReadOnlyPage_CannotEditALink()
    {
        var (fixture, editable, id) = OpenWithLinks(ThreeLinks);
        using var f = fixture;
        editable.Dispose();
        using var page = new ItemPageViewModel(
            fixture.Items.FindById(id)!, fixture.EditService, fixture.Dialogs, fixture.Notifications, fixture.Navigator,
            fixture.TagService, fixture.Opener, fixture.FileStore)
        {
            IsReadOnly = true,
        };

        Assert.IsFalse(page.EditLinkRowCommand.CanExecute(page.LinkRows[0]));
        LinksView.HandleRowPreviewMouseDown(page, page.LinkRows[0], System.Windows.Input.ModifierKeys.Control);
        Assert.IsNull(fixture.Dialogs.Current);
    }

    [TestMethod, TestCategory("Unit")]
    public void TheEditAutomationName_NamesTheCaption()
    {
        Assert.AreEqual("Edit LINK 'Docs'", new LinkRowViewModel(0, "Docs", @"C:\docs").EditAutomationName);
    }

    // The real view: each row has the circular small pencil, which opens the edit dialog of its row.
    [TestMethod, TestCategory("Wpf")]
    public void EachRow_HasASmallPencil_ThatEditsItsRow()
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
                var pencil = WpfTestHost.Find<Button>(links, "ItemPage.Link.Edit");
                Assert.AreEqual(24, pencil.ActualWidth, 0.5, "Size.IconButtonSmall");
                Assert.AreEqual("Edit LINK 'One'", System.Windows.Automation.AutomationProperties.GetName(pencil));
                Assert.AreEqual("Edit link", pencil.ToolTip);

                pencil.Command.Execute(pencil.CommandParameter);
                Assert.AreEqual("One", LinkDialog(fixture).Caption);
                LinkDialog(fixture).CancelCommand.Execute(null);
                WpfTestHost.DoEvents();
            }
            finally
            {
                window.Close();
            }
        });
    }

    // ITEM-11 tracer, D-06: a LINK to a web address shows the globe-alt icon (Icon.Globe) before its caption in the real view; the
    // key comes from LinkKinds.Of through LinkRowViewModel.IconKey and the IconKeyConverter.
    [TestMethod, TestCategory("Wpf")]
    public void AWebAddressLink_ShowsTheGlobeIcon_BeforeItsCaption()
    {
        var (fixture, page, _) = OpenWithLinks(("Example", "https://example.com"));
        using var f = fixture;
        using var p = page;

        WpfTestHost.Run(() =>
        {
            var view = new ItemPageView { DataContext = page };
            var window = WpfTestHost.Show(view);
            try
            {
                var links = WpfTestHost.Find<LinksView>(view, "ItemPage.Links");
                var icon = WpfTestHost.Find<System.Windows.Shapes.Path>(links, "ItemPage.Link.Icon");
                var caption = WpfTestHost.Find<TextBlock>(links, "ItemPage.Link.Caption");

                Assert.AreSame(Application.Current.FindResource("Icon.Globe"), icon.Data, "the globe-alt geometry");
                Assert.AreSame(Application.Current.FindResource("Style.Icon.Small"), icon.Style);
                Assert.IsFalse(icon.Focusable, "an icon is never a Tab stop");
                Assert.IsTrue(
                    icon.TranslatePoint(new Point(0, 0), links).X < caption.TranslatePoint(new Point(0, 0), links).X,
                    "the icon is before the caption");
            }
            finally
            {
                window.Close();
            }
        });
    }

    // T-5-10, D-05: the caption shows the Target as its tooltip, so the USER sees where a LINK points before opening it.
    [TestMethod, TestCategory("Wpf")]
    public void TheCaptionTooltip_IsTheTargetOfItsRow()
    {
        var (fixture, page, _) = OpenWithLinks(("Looks like a bank", @"C:\one.txt"), ("Two", "https://example.com/two"));
        using var f = fixture;
        using var p = page;

        WpfTestHost.Run(() =>
        {
            var view = new ItemPageView { DataContext = page };
            var window = WpfTestHost.Show(view);
            try
            {
                var links = WpfTestHost.Find<LinksView>(view, "ItemPage.Links");
                // The tooltip sits on the caption button since plan 05-04 (the caption became the open gesture).
                var captions = DescendantsWithId<Button>(links, "ItemPage.Link.Open");

                Assert.AreEqual(2, captions.Count);
                Assert.AreEqual(@"C:\one.txt", captions[0].ToolTip);
                Assert.AreEqual("https://example.com/two", captions[1].ToolTip);
            }
            finally
            {
                window.Close();
            }
        });
    }

    // D-05, D-28: with twelve LINKs the list is at most Size.LinkListMaxHeight (240 DIP) high and scrolls; with two it is as high
    // as its rows. The scroll viewer is never a Tab stop.
    [TestMethod, TestCategory("Wpf")]
    [DataRow(12, true)]
    [DataRow(2, false)]
    public void TheList_ScrollsBeyondTheReservedHeight(int count, bool scrolls)
    {
        var links = Enumerable.Range(1, count).Select(i => ($"Link {i}", $@"C:\docs\{i}.txt")).ToArray();
        var (fixture, page, _) = OpenWithLinks(links);
        using var f = fixture;
        using var p = page;

        WpfTestHost.Run(() =>
        {
            var view = new ItemPageView { DataContext = page };
            var window = WpfTestHost.Show(view, height: 1000);
            try
            {
                var control = WpfTestHost.Find<LinksView>(view, "ItemPage.Links");
                var scroller = WpfTestHost.Find<ScrollViewer>(control, "ItemPage.LinkScroller");
                var maxHeight = (double)Application.Current.FindResource("Size.LinkListMaxHeight");

                Assert.AreEqual(240d, maxHeight);
                Assert.AreEqual(maxHeight, scroller.MaxHeight);
                Assert.AreEqual(ScrollBarVisibility.Auto, scroller.VerticalScrollBarVisibility);
                Assert.IsFalse(scroller.Focusable, "the scroll viewer is not focusable");
                Assert.IsFalse(KeyboardNavigationIsTabStop(scroller), "the scroll viewer is not a Tab stop");
                Assert.AreEqual(count, DescendantsWithId<TextBlock>(control, "ItemPage.Link.Caption").Count);
                Assert.IsTrue(scroller.ActualHeight <= maxHeight + 0.5, $"{scroller.ActualHeight} > {maxHeight}");
                if (scrolls)
                {
                    Assert.IsTrue(scroller.ExtentHeight > scroller.ViewportHeight + 0.5, "twelve rows overflow the list");
                    Assert.AreEqual(maxHeight, scroller.ActualHeight, 0.5, "the list takes the full reserved height");
                }
                else
                {
                    Assert.AreEqual(scroller.ExtentHeight, scroller.ViewportHeight, 0.5, "two rows fit");
                    Assert.IsTrue(scroller.ActualHeight < maxHeight, "the list is as high as its rows");
                }
            }
            finally
            {
                window.Close();
            }
        });
    }

    private static bool KeyboardNavigationIsTabStop(DependencyObject element) =>
        System.Windows.Input.KeyboardNavigation.GetIsTabStop(element);

    private static List<T> DescendantsWithId<T>(DependencyObject root, string automationId) where T : DependencyObject
    {
        var found = new List<T>();
        void Walk(DependencyObject node)
        {
            if (node is T match && System.Windows.Automation.AutomationProperties.GetAutomationId(node) == automationId)
            {
                found.Add(match);
            }

            for (var i = 0; i < System.Windows.Media.VisualTreeHelper.GetChildrenCount(node); i++)
            {
                Walk(System.Windows.Media.VisualTreeHelper.GetChild(node, i));
            }
        }

        if (root is UIElement element)
        {
            element.UpdateLayout();
        }

        Walk(root);
        return found;
    }

    // The real view: the Links control closes the column (after the Contents) and shows the caption of each row; "Add link" is
    // under the list.
    [TestMethod, TestCategory("Wpf")]
    public void TheLinksControl_ClosesTheColumn_AndShowsTheCaptionOfEachRow()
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
                var contents = WpfTestHost.Find<RichTextBox>(view, "ItemPage.Contents");
                var add = WpfTestHost.Find<Button>(links, "ItemPage.AddLink");
                double Top(FrameworkElement element) => element.TranslatePoint(new Point(0, 0), view).Y;
                Assert.IsTrue(Top(contents) < Top(links), "the Links are under the Contents");
                Assert.AreEqual("Add link", System.Windows.Automation.AutomationProperties.GetName(add));

                add.Command.Execute(null);
                var dialog = LinkDialog(fixture);
                dialog.Caption = "Docs";
                dialog.Target = @"C:\docs";
                dialog.ConfirmCommand.Execute(null);
                WpfTestHost.DoEvents();

                var caption = WpfTestHost.Find<TextBlock>(links, "ItemPage.Link.Caption");
                Assert.AreEqual("Docs", caption.Text);
                Assert.IsTrue(Top(caption) < Top(add), "\"Add link\" is under the list");
            }
            finally
            {
                window.Close();
            }
        });
    }
}
