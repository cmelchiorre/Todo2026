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
    private static readonly string[] AllThree = ["one", "Pay rent", "three"];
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

    // ----- every other answer and edge (3a.3a, 3a.4, 3a.5, 3c) -----

    // 3a.4: "Delete ITEM only" deletes the record and leaves every file on disk, unreferenced.
    [TestMethod, TestCategory("Unit")]
    public async Task DeleteItemOnly_DeletesTheRecord_AndLeavesTheFileOnDisk()
    {
        var (fixture, page, id) = BacklogWithLinks(("Mail", MailFile));
        using var f = fixture;
        using var p = page;
        var file = WriteManagedFile(fixture, MailFile);

        var running = ChooseDelete(fixture, page, id);
        FilesDialog(fixture).ItemOnlyCommand.Execute(null);
        await running;

        Assert.IsNull(fixture.Items.FindById(id));
        CollectionAssert.AreEqual(OthersLeft, page.Items.Select(card => card.Title).ToArray());
        Assert.IsTrue(File.Exists(file), "the file stays on disk");
        Assert.AreEqual(0, fixture.History.UndoCount, "Delete empties the session history");
        Assert.AreEqual(0, fixture.Notifications.Items.Count);
    }

    // 3a.5: Cancel (also Esc and every dismissal, which complete with the default Cancel) changes nothing: the ITEM keeps its
    // Status and position, the session history keeps its steps and no file is touched.
    [TestMethod, TestCategory("Unit")]
    public async Task Cancel_ChangesNothing_AndTouchesNoFile()
    {
        var (fixture, page, id) = BacklogWithLinks(("Mail", MailFile));
        using var f = fixture;
        using var p = page;
        var file = WriteManagedFile(fixture, MailFile);
        fixture.Service.ToggleStatus(id);
        page.Refresh();
        var before = fixture.StoreSnapshot();

        var running = ChooseDelete(fixture, page, id);
        FilesDialog(fixture).CancelCommand.Execute(null);
        await running;

        Assert.IsFalse(fixture.Dialogs.IsOpen);
        Assert.AreEqual(before, fixture.StoreSnapshot());
        Assert.AreEqual(ItemStatus.Scheduled, fixture.Items.FindById(id)!.Status);
        CollectionAssert.AreEqual(AllThree, page.Items.Select(card => card.Title).ToArray());
        Assert.AreEqual(1, fixture.History.UndoCount, "the session history keeps its steps");
        Assert.IsTrue(File.Exists(file));
        Assert.AreEqual(0, fixture.Notifications.Items.Count);
    }

    // 3a.3a: a listed file held open by another program is left on disk; the ITEM is deleted anyway, and one notice names the
    // file with its cause and says the ITEM was deleted ("Your data is unchanged." would be false here).
    [TestMethod, TestCategory("Unit")]
    public async Task AFileHeldOpen_IsLeftOnDisk_TheItemIsDeleted_AndOneNoticeNamesIt()
    {
        var (fixture, page, id) = BacklogWithLinks(("Mail", MailFile));
        using var f = fixture;
        using var p = page;
        var file = WriteManagedFile(fixture, MailFile);

        var running = ChooseDelete(fixture, page, id);
        using (new FileStream(file, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            FilesDialog(fixture).ItemAndFilesCommand.Execute(null);
            await running;
        }

        Assert.IsNull(fixture.Items.FindById(id), "the ITEM is deleted anyway");
        CollectionAssert.AreEqual(OthersLeft, page.Items.Select(card => card.Title).ToArray());
        Assert.IsTrue(File.Exists(file));
        var notice = fixture.Notifications.Items.Single();
        Assert.AreEqual("A file was left on disk", notice.Title);
        Assert.AreEqual("email-x.eml: The file is open in another program. The ITEM was deleted.", notice.Detail);
    }

    // 3a.3a and the ordering edge: two files left on disk are named in one notice, in the order of their first LINK; the file
    // between them that could be deleted is deleted.
    [TestMethod, TestCategory("Unit")]
    public async Task TwoFilesLeftOnDisk_AreNamedInOneNotice_InTheOrderOfTheirLinks()
    {
        const string NoteFile = @"Files\2026\11\note-b.docx";
        const string OtherMail = @"Files\2026\10\email-a.eml";
        var (fixture, page, id) = BacklogWithLinks(("Note", NoteFile), ("Old mail", OtherMail), ("Mail", MailFile));
        using var f = fixture;
        using var p = page;
        var note = WriteManagedFile(fixture, NoteFile);
        var other = WriteManagedFile(fixture, OtherMail);
        var mail = WriteManagedFile(fixture, MailFile);

        var running = ChooseDelete(fixture, page, id);
        using (new FileStream(mail, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        using (new FileStream(note, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            FilesDialog(fixture).ItemAndFilesCommand.Execute(null);
            await running;
        }

        Assert.IsNull(fixture.Items.FindById(id));
        Assert.IsFalse(File.Exists(other), "one failure does not stop the others");
        var notice = fixture.Notifications.Items.Single();
        Assert.AreEqual("Files were left on disk", notice.Title);
        Assert.AreEqual(
            "note-b.docx: The file is open in another program. email-x.eml: The file is open in another program. The ITEM was deleted.",
            notice.Detail);
    }

    // 3a.3a and the idempotency edge: a listed file that no longer exists is ignored, with no notice.
    [TestMethod, TestCategory("Unit")]
    public async Task AFileAlreadyGone_IsIgnored_WithNoNotice()
    {
        var (fixture, page, id) = BacklogWithLinks(("Mail", MailFile));
        using var f = fixture;
        using var p = page;

        var running = ChooseDelete(fixture, page, id);
        FilesDialog(fixture).ItemAndFilesCommand.Execute(null);
        await running;

        Assert.IsNull(fixture.Items.FindById(id));
        Assert.AreEqual(0, fixture.Notifications.Items.Count);
    }

    // 3c and the concurrency edge: the ITEM is removed from the store while the managed-files dialog is open; at the moment of the
    // choice the deletion is rejected with the existing notice and no file is deleted.
    [TestMethod, TestCategory("Unit")]
    public async Task TheItemGoneAtTheMomentOfTheChoice_ShowsTheNotice_AndDeletesNoFile()
    {
        var (fixture, page, id) = BacklogWithLinks(("Mail", MailFile));
        using var f = fixture;
        using var p = page;
        var file = WriteManagedFile(fixture, MailFile);

        var running = ChooseDelete(fixture, page, id);
        var dialog = FilesDialog(fixture);
        fixture.Items.Delete(id);
        dialog.ItemAndFilesCommand.Execute(null);
        await running;

        var notice = fixture.Notifications.Items.Single();
        Assert.AreEqual("The ITEM could not be deleted", notice.Title);
        Assert.IsTrue(notice.Detail.EndsWith("Your data is unchanged.", StringComparison.Ordinal), notice.Detail);
        Assert.IsTrue(File.Exists(file), "no file is deleted when the record was not");
    }

    // The adjacency edge: several LINKs to the same managed file (any spelling) list it once with the caption of its first LINK;
    // "Delete ITEM and files" deletes it once and reports nothing.
    [TestMethod, TestCategory("Unit")]
    public async Task SeveralLinksToOneFile_ListItOnce_AndDeleteItOnce()
    {
        var (fixture, page, id) = BacklogWithLinks(("Mail", MailFile), ("Site", "https://e.com"), ("Mail again", "files/2026/11/EMAIL-X.eml"));
        using var f = fixture;
        using var p = page;
        var file = WriteManagedFile(fixture, MailFile);

        var running = ChooseDelete(fixture, page, id);
        var dialog = FilesDialog(fixture);
        CollectionAssert.AreEqual(new[] { new ManagedLinkFile(MailFile, "email-x.eml", "Mail") }, dialog.Files.ToArray());
        dialog.ItemAndFilesCommand.Execute(null);
        await running;

        Assert.IsNull(fixture.Items.FindById(id));
        Assert.IsFalse(File.Exists(file));
        Assert.AreEqual(0, fixture.Notifications.Items.Count);
    }

    // T-5-30: a LINK to the USER's own file (a complete path, even one inside the Data Path) is not a managed file: it is never
    // listed and never deleted, and with no managed file there is no second dialog.
    [TestMethod, TestCategory("Unit")]
    public async Task ALinkToTheUsersOwnFile_IsNeverListedOrDeleted()
    {
        using var fixture = BacklogFixture.Create(Today);
        var own = Path.Combine(fixture.DataPath, "Files", "2026", "11", "mine.docx");
        Directory.CreateDirectory(Path.GetDirectoryName(own)!);
        File.WriteAllText(own, "mine");
        var item = Item.Create("Pay rent", "", Today);
        item.Links = [new Link { Caption = "Mine", Target = own }];
        fixture.Seed(item);
        using var page = fixture.NewPage();

        await ChooseDelete(fixture, page, item.Id);

        Assert.IsFalse(fixture.Dialogs.IsOpen, "no managed file, no second dialog");
        Assert.IsNull(fixture.Items.FindById(item.Id));
        Assert.IsTrue(File.Exists(own), "the USER's own file is never deleted");
    }

    // Code review IN-05: a LINK to a folder under Files\ (Files\2026) is not a managed file. It is never listed, so an ITEM whose
    // only managed target is a folder is deleted through the plain flow, and the folder stays without a word.
    [TestMethod, TestCategory("Unit")]
    public async Task AFolderTarget_IsNotAManagedFile_SoTheItemIsDeletedWithNoSecondDialog()
    {
        var (fixture, page, id) = BacklogWithLinks(("Year", @"Files\2026"));
        using var f = fixture;
        using var p = page;
        var file = WriteManagedFile(fixture, MailFile);

        var running = ChooseDelete(fixture, page, id);

        // Checked before the await: an open managed-files dialog would wait for an answer forever.
        Assert.IsFalse(fixture.Dialogs.IsOpen, "no managed-files dialog for a folder");
        await running;
        Assert.IsNull(fixture.Items.FindById(id));
        Assert.IsTrue(File.Exists(file), "the folder and what it holds stay");
        Assert.AreEqual(0, fixture.Notifications.Items.Count);
    }

    // IN-05: next to a managed file, a folder target is left out of the list and out of the deletion.
    [TestMethod, TestCategory("Unit")]
    public async Task AFolderTarget_IsLeftOutOfTheListedFiles()
    {
        var (fixture, page, id) = BacklogWithLinks(("Year", @"Files\2026\11\"), ("Mail", MailFile));
        using var f = fixture;
        using var p = page;
        var file = WriteManagedFile(fixture, MailFile);

        var running = ChooseDelete(fixture, page, id);
        var dialog = FilesDialog(fixture);
        CollectionAssert.AreEqual(new[] { new ManagedLinkFile(MailFile, "email-x.eml", "Mail") }, dialog.Files.ToArray());
        dialog.ItemAndFilesCommand.Execute(null);
        await running;

        Assert.IsFalse(File.Exists(file), "the managed file is deleted");
        Assert.IsTrue(Directory.Exists(Path.GetDirectoryName(file)), "the folder stays");
        Assert.AreEqual(0, fixture.Notifications.Items.Count);
    }

    // Archiving never touches the managed files and never opens the managed-files dialog (Additional Information).
    [TestMethod, TestCategory("Unit")]
    public async Task Archive_NeverOpensTheFilesDialog_AndTouchesNoFile()
    {
        var (fixture, page, id) = BacklogWithLinks(("Mail", MailFile));
        using var f = fixture;
        using var p = page;
        var file = WriteManagedFile(fixture, MailFile);

        var running = page.ArchiveOrDeleteAsync(id);
        ((ArchiveDeleteDialogViewModel)fixture.Dialogs.Current!).ArchiveCommand.Execute(null);
        await running;

        Assert.IsFalse(fixture.Dialogs.IsOpen);
        Assert.AreEqual(ItemStatus.Archived, fixture.Items.FindById(id)!.Status);
        Assert.IsTrue(File.Exists(file));
        Assert.AreEqual(0, fixture.Notifications.Items.Count);
    }
}
