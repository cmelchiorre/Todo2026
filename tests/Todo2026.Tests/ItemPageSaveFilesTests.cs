using System.IO;
using Todo2026.App.ViewModels;
using Todo2026.App.ViewModels.Dialogs;
using Todo2026.Core.Domain;
using Todo2026.Core.Links;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

// Save ITEM with staged file deletions (ITEM-19, D-13, D-26): Save writes the ITEM first, in one transaction, and only then
// deletes the managed files the USER chose to delete ("Delete file and remove link"). A file that cannot be deleted never fails
// the Save; it is reported as left on disk.
[TestClass]
public sealed class ItemPageSaveFilesTests
{
    private static readonly DateOnly Today = new(2026, 11, 10);
    private const string MailFile = @"Files\2026\11\a.eml";

    // An ITEM stored with the given LINKs, and a page over it.
    private static (BacklogFixture Fixture, ItemPageViewModel Page, Guid Id) OpenWithLinks(params (string Caption, string Target)[] links)
    {
        var fixture = BacklogFixture.Create(Today);
        var item = Item.Create("Pay rent", "", Today.AddDays(-1));
        item.Links = [.. links.Select(l => new Link { Caption = l.Caption, Target = l.Target })];
        var id = fixture.Seed(item)[0].Id;
        return (fixture, fixture.NewItemPage(id), id);
    }

    private static string WriteManagedFile(BacklogFixture fixture, string relative)
    {
        var file = Path.Combine(fixture.DataPath, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, "managed");
        return file;
    }

    // "Delete file and remove link" on the LINK of the given row.
    private static void DeleteFileAndRemoveLink(BacklogFixture fixture, ItemPageViewModel page, int row)
    {
        page.RemoveLinkCommand.Execute(page.LinkRows[row]);
        var dialog = fixture.Dialogs.Current as RemoveLinkDialogViewModel
            ?? throw new AssertFailedException("The three-choice dialog is not open.");
        dialog.DeleteFileCommand.Execute(null);
    }

    // ITEM-19 tracer: after "Delete file and remove link", Save writes the ITEM without the LINK (LastModifiedDate today), then
    // deletes the staged file; the draft is the new baseline with nothing staged, and Save is off again.
    [TestMethod, TestCategory("Unit")]
    public void Tracer_SaveWritesTheItemThenDeletesTheStagedFile()
    {
        var (fixture, page, id) = OpenWithLinks(("Docs", @"C:\docs"), ("Mail", MailFile));
        using var f = fixture;
        using var p = page;
        var file = WriteManagedFile(fixture, MailFile);

        DeleteFileAndRemoveLink(fixture, page, 1);
        Assert.IsTrue(File.Exists(file), "nothing is deleted before Save");

        Assert.IsTrue(page.TrySave());

        var stored = fixture.Items.FindById(id)!;
        Assert.AreEqual(1, stored.Links.Count);
        Assert.AreEqual("Docs", stored.Links[0].Caption);
        Assert.AreEqual(Today, stored.LastModifiedDate);
        Assert.IsFalse(File.Exists(file), "the staged file is deleted after the commit");
        Assert.AreSame(StagedDeletions.Empty, page.Draft.StagedDeletions);
        Assert.IsFalse(page.HasChanges);
        Assert.IsFalse(page.SaveCommand.CanExecute(null));
        Assert.AreEqual(0, fixture.Notifications.Items.Count, "no notice");
    }

    // Save ITEM 2a: a Save that fails (the ITEM no longer exists) deletes no staged file, keeps the draft with its staging and
    // shows the save notice.
    [TestMethod, TestCategory("Unit")]
    public void AFailedSave_DeletesNoStagedFile_AndKeepsTheStaging()
    {
        var (fixture, page, id) = OpenWithLinks(("Docs", @"C:\docs"), ("Mail", MailFile));
        using var f = fixture;
        using var p = page;
        var file = WriteManagedFile(fixture, MailFile);
        DeleteFileAndRemoveLink(fixture, page, 1);
        Assert.IsTrue(fixture.Items.Delete(id), "the ITEM is removed behind the page");

        Assert.IsFalse(page.TrySave());

        Assert.IsTrue(File.Exists(file), "nothing is deleted when nothing was written");
        CollectionAssert.AreEqual(JustMailFile, page.Draft.StagedDeletions.Keys.ToArray(), "the draft keeps its staging");
        Assert.IsTrue(page.HasChanges);
        var notice = fixture.Notifications.Items.Single();
        Assert.AreEqual("The ITEM could not be saved", notice.Title);
        StringAssert.EndsWith(notice.Detail, " Your data is unchanged.");
    }

    // Save ITEM 3a, concurrency edge: a staged file held open by another program does not fail the Save. The notice names the
    // file with its cause and says the ITEM was saved; the staging is gone from the new baseline.
    [TestMethod, TestCategory("Unit")]
    public void AStagedFileHeldOpen_IsLeftOnDisk_TheSaveStands_AndOneNoticeNamesIt()
    {
        var (fixture, page, id) = OpenWithLinks(("Docs", @"C:\docs"), ("Mail", MailFile));
        using var f = fixture;
        using var p = page;
        var file = WriteManagedFile(fixture, MailFile);
        DeleteFileAndRemoveLink(fixture, page, 1);

        bool saved;
        using (new FileStream(file, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            saved = page.TrySave();
        }

        Assert.IsTrue(saved, "a file left on disk never fails the Save");
        Assert.AreEqual(1, fixture.Items.FindById(id)!.Links.Count, "the ITEM was written");
        Assert.IsTrue(File.Exists(file));
        Assert.AreSame(StagedDeletions.Empty, page.Draft.StagedDeletions);
        Assert.IsFalse(page.HasChanges);
        var notice = fixture.Notifications.Items.Single();
        Assert.AreEqual("A file was left on disk", notice.Title);
        Assert.AreEqual("a.eml: The file is open in another program. The ITEM was saved.", notice.Detail);
    }

    // Two files left on disk: one notice names both, in the order they were staged.
    [TestMethod, TestCategory("Unit")]
    public void TwoStagedFilesLeftOnDisk_AreNamedInOneNotice_InTheOrderTheyWereStaged()
    {
        const string NoteFile = @"Files\2026\11\b.docx";
        var (fixture, page, _) = OpenWithLinks(("Mail", MailFile), ("Note", NoteFile));
        using var f = fixture;
        using var p = page;
        var mail = WriteManagedFile(fixture, MailFile);
        var note = WriteManagedFile(fixture, NoteFile);
        new FileInfo(mail).IsReadOnly = true;
        DeleteFileAndRemoveLink(fixture, page, 1);
        DeleteFileAndRemoveLink(fixture, page, 0);

        bool saved;
        using (new FileStream(note, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            saved = page.TrySave();
        }

        Assert.IsTrue(saved);
        var notice = fixture.Notifications.Items.Single();
        Assert.AreEqual("Files were left on disk", notice.Title);
        Assert.AreEqual(
            "b.docx: The file is open in another program. a.eml: The file is read-only. The ITEM was saved.", notice.Detail);
        Assert.IsTrue(new FileInfo(mail).IsReadOnly, "never changed");
    }

    // Idempotency edge: a staged file that was already deleted, or whose month folder is gone, produces no notice.
    [TestMethod, TestCategory("Unit")]
    [DataRow(false, DisplayName = "the file is gone")]
    [DataRow(true, DisplayName = "its month folder is gone")]
    public void AStagedFileThatIsAlreadyGone_ProducesNoNotice(bool removeTheFolder)
    {
        var (fixture, page, _) = OpenWithLinks(("Mail", MailFile));
        using var f = fixture;
        using var p = page;
        var file = WriteManagedFile(fixture, MailFile);
        DeleteFileAndRemoveLink(fixture, page, 0);
        if (removeTheFolder)
        {
            Directory.Delete(Path.GetDirectoryName(file)!, recursive: true);
        }
        else
        {
            File.Delete(file);
        }

        Assert.IsTrue(page.TrySave());

        Assert.AreEqual(0, fixture.Notifications.Items.Count);
        Assert.IsFalse(page.HasChanges);
    }

    // Adjacency edge: when a LINK to the same managed file was added again before Save, the staged file is kept.
    [TestMethod, TestCategory("Unit")]
    [DataRow(MailFile, DisplayName = "the same text")]
    [DataRow(@"files/2026/11/A.EML", DisplayName = "another spelling")]
    public void AStagedFileThatASavedLinkStillReferences_IsKept(string addedBack)
    {
        var (fixture, page, id) = OpenWithLinks(("Docs", @"C:\docs"), ("Mail", MailFile));
        using var f = fixture;
        using var p = page;
        var file = WriteManagedFile(fixture, MailFile);
        DeleteFileAndRemoveLink(fixture, page, 1);

        page.AddLinkCommand.Execute(null);
        var add = fixture.Dialogs.Current as LinkDialogViewModel ?? throw new AssertFailedException("The link dialog is not open.");
        add.Caption = "Copy";
        add.Target = addedBack;
        add.ConfirmCommand.Execute(null);
        Assert.IsNull(fixture.Dialogs.Current);
        Assert.AreEqual(1, page.Draft.StagedDeletions.Keys.Count, "still staged in the draft");

        Assert.IsTrue(page.TrySave());

        Assert.IsTrue(File.Exists(file), "a LINK of the saved ITEM still uses the file");
        Assert.AreEqual(0, fixture.Notifications.Items.Count);
        Assert.AreEqual(2, fixture.Items.FindById(id)!.Links.Count);
        Assert.AreSame(StagedDeletions.Empty, page.Draft.StagedDeletions);
    }

    // A LINK to the USER's own file (an absolute path) is removed without asking about the file, and Save never deletes it.
    [TestMethod, TestCategory("Unit")]
    public void RemovingALinkToTheUsersOwnFile_NeverDeletesIt()
    {
        using var own = new TempFolder();
        var file = own.Combine("report.docx");
        File.WriteAllText(file, "own");
        var (fixture, page, _) = OpenWithLinks(("Report", file));
        using var f = fixture;
        using var p = page;

        page.RemoveLinkCommand.Execute(page.LinkRows[0]);
        (fixture.Dialogs.Current as ConfirmationDialogViewModel ?? throw new AssertFailedException("The confirmation is not open."))
            .ConfirmCommand.Execute(null);
        Assert.IsTrue(page.TrySave());

        Assert.IsTrue(File.Exists(file));
    }

    // Idempotency edge: after a successful Save, Save is off until the next change, and a second Save deletes nothing more.
    [TestMethod, TestCategory("Unit")]
    public void AfterASuccessfulSave_SaveIsOffUntilTheNextChange()
    {
        var (fixture, page, _) = OpenWithLinks(("Docs", @"C:\docs"), ("Mail", MailFile));
        using var f = fixture;
        using var p = page;
        WriteManagedFile(fixture, MailFile);
        DeleteFileAndRemoveLink(fixture, page, 1);
        Assert.IsTrue(page.SaveCommand.CanExecute(null));

        Assert.IsTrue(page.TrySave());
        Assert.IsFalse(page.SaveCommand.CanExecute(null), "nothing left to save");

        page.Title = "Pay rent today";
        Assert.IsTrue(page.SaveCommand.CanExecute(null), "on again after a change");
        Assert.IsTrue(page.TrySave());
        Assert.AreEqual(0, fixture.Notifications.Items.Count);
    }

    private static readonly string[] JustMailFile = [MailFile];
}
