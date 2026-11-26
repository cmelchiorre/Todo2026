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
