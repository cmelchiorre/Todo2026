using System.IO;
using Todo2026.App.ViewModels;
using Todo2026.App.ViewModels.Dialogs;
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
}
