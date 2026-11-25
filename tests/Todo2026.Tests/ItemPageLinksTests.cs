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
            fixture.TagService)
        {
            IsReadOnly = true,
        };

        Assert.IsFalse(page.AddLinkCommand.CanExecute(null));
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
                Assert.AreEqual("Add link", add.Content);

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
