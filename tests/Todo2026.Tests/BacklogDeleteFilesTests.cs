using System.IO;
using Todo2026.App.ViewModels;
using Todo2026.App.ViewModels.Dialogs;
using Todo2026.Core.Domain;
using Todo2026.Core.Links;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

// Delete ITEM with managed files (BKLG-08, D-13; Delete or Archive ITEM 3a.1-3a.5, 3a.3a, 3c): after the Delete choice, an ITEM
// with LINKs to files the app manages shows a second dialog that lists them. The record is always deleted first, through the one
// permanent deletion of the page; the files follow, best effort, only for "Delete ITEM and files".
[TestClass]
public sealed class BacklogDeleteFilesTests
{
    private static readonly DateOnly Today = new(2026, 11, 10);
    private const string MailFile = @"Files\2026\11\email-x.eml";
    private static readonly string[] OthersLeft = ["one", "three"];
    private static readonly string[] StoredCaptions = ["Mail", "Site"];

    // A BACKLOG of three ITEMs; the middle one ("Pay rent") carries the given LINKs. Returns the fixture, the page and its id.
    private static (BacklogFixture Fixture, BacklogPageViewModel Page, Guid Id) BacklogWithLinks(params (string Caption, string Target)[] links)
    {
        var fixture = BacklogFixture.Create(Today);
        var item = Item.Create("Pay rent", "", Today);
        item.Links = [.. links.Select(l => new Link { Caption = l.Caption, Target = l.Target })];
        fixture.Seed(Item.Create("one", "", Today), item, Item.Create("three", "", Today));
        return (fixture, fixture.NewPage(), item.Id);
    }

    private static string WriteManagedFile(BacklogFixture fixture, string relative)
    {
        var file = Path.Combine(fixture.DataPath, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, "managed");
        return file;
    }

    // Starts Archive or Delete on the ITEM and answers the first dialog with Delete.
    private static Task ChooseDelete(BacklogFixture fixture, BacklogPageViewModel page, Guid id)
    {
        var running = page.ArchiveOrDeleteAsync(id);
        var first = fixture.Dialogs.Current as ArchiveDeleteDialogViewModel
            ?? throw new AssertFailedException("The Archive/Delete dialog is not open.");
        first.DeleteCommand.Execute(null);
        return running;
    }

    private static DeleteItemFilesDialogViewModel FilesDialog(BacklogFixture fixture) =>
        fixture.Dialogs.Current as DeleteItemFilesDialogViewModel
            ?? throw new AssertFailedException("The managed-files dialog is not open.");

    // ----- the read -----

    [TestMethod, TestCategory("Unit")]
    public void LinksOf_GivesTheStoredLinksInOrder_AsCopies()
    {
        var (fixture, page, id) = BacklogWithLinks(("Mail", MailFile), ("Site", "https://e.com"));
        using var f = fixture;
        using var p = page;

        var links = fixture.Service.LinksOf(id);

        CollectionAssert.AreEqual(StoredCaptions, links.Select(link => link.Caption).ToArray());
        CollectionAssert.AreEqual(new[] { MailFile, "https://e.com" }, links.Select(link => link.Target).ToArray());
        links[0].Caption = "changed";
        Assert.AreEqual("Mail", fixture.Service.LinksOf(id)[0].Caption, "a copy, not the stored LINK");
    }

    [TestMethod, TestCategory("Unit")]
    public void LinksOf_AnUnknownItem_IsEmpty()
    {
        using var fixture = BacklogFixture.Create(Today);

        Assert.AreEqual(0, fixture.Service.LinksOf(Guid.NewGuid()).Count);
    }

    // ----- tracer -----

    // BKLG-08 tracer: Delete on an ITEM with a LINK to a managed file opens the managed-files dialog, which lists the file and its
    // caption; "Delete ITEM and files" deletes the record (the card leaves the BACKLOG, the session history is emptied) and then the
    // file from <DataPath>\Files\.
    [TestMethod, TestCategory("Unit")]
    public async Task Tracer_DeleteItemAndFiles_DeletesTheRecordThenTheFile()
    {
        var (fixture, page, id) = BacklogWithLinks(("Docs", @"C:\docs"), ("Mail", MailFile));
        using var f = fixture;
        using var p = page;
        var file = WriteManagedFile(fixture, MailFile);
        fixture.Service.ToggleStatus(id);
        page.Refresh();
        Assert.AreEqual(1, fixture.History.UndoCount);

        var running = ChooseDelete(fixture, page, id);

        var dialog = FilesDialog(fixture);
        Assert.AreEqual("Delete ITEM and its files?", dialog.Heading);
        Assert.AreEqual("'Pay rent' has files the app manages:", dialog.Message);
        CollectionAssert.AreEqual(new[] { new ManagedLinkFile(MailFile, "email-x.eml", "Mail") }, dialog.Files.ToArray());
        Assert.IsNotNull(fixture.Items.FindById(id), "nothing is deleted while the dialog is open");
        Assert.IsTrue(File.Exists(file));

        dialog.ItemAndFilesCommand.Execute(null);
        await running;

        Assert.IsFalse(fixture.Dialogs.IsOpen);
        Assert.IsNull(fixture.Items.FindById(id));
        CollectionAssert.AreEqual(OthersLeft, page.Items.Select(card => card.Title).ToArray());
        Assert.IsFalse(File.Exists(file), "the file is deleted after the record");
        Assert.AreEqual(0, fixture.History.UndoCount, "Delete empties the session history");
        Assert.AreEqual(0, fixture.Notifications.Items.Count);
    }

    // 3a.1 unchanged: an ITEM whose LINKs reference no managed file is deleted with no second dialog.
    [TestMethod, TestCategory("Unit")]
    public async Task AnItemWithoutManagedFiles_IsDeletedWithNoSecondDialog()
    {
        var (fixture, page, id) = BacklogWithLinks(("Docs", @"C:\docs"), ("Site", "https://e.com"));
        using var f = fixture;
        using var p = page;

        await ChooseDelete(fixture, page, id);

        Assert.IsFalse(fixture.Dialogs.IsOpen, "no further confirmation");
        Assert.IsNull(fixture.Items.FindById(id));
        CollectionAssert.AreEqual(OthersLeft, page.Items.Select(card => card.Title).ToArray());
        Assert.AreEqual(0, fixture.Notifications.Items.Count);
    }

    // BKLG-08 empty edge: an ITEM with no LINK at all behaves as BKLG-07.
    [TestMethod, TestCategory("Unit")]
    public async Task AnItemWithNoLinks_IsDeletedWithNoSecondDialog()
    {
        var (fixture, page, id) = BacklogWithLinks();
        using var f = fixture;
        using var p = page;

        await ChooseDelete(fixture, page, id);

        Assert.IsFalse(fixture.Dialogs.IsOpen, "no further confirmation");
        Assert.IsNull(fixture.Items.FindById(id));
        Assert.AreEqual(2, page.Items.Count);
    }
}
